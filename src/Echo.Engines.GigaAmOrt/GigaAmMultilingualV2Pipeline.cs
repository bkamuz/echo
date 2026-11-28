using Microsoft.Extensions.Logging;
using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.OnnxRuntime.Tensors;

namespace echo.Engines.GigaAmOrt;

/// <summary>
/// CPU ONNX pipeline for GigaAM-Multilingual-v2 (e2e RNN-T head via advance graph).
/// </summary>
public sealed class GigaAmMultilingualV2Pipeline : IDisposable
{
    public const int SampleRate = 16000;
    public const int MinPcmSamples = SampleRate;
    public const int MaxPcmSamples = SampleRate * 20;
    public const int E2eHeadIndex = 0;

    private readonly InferenceSession? _preprocessor;
    private readonly InferenceSession _encoder;
    private readonly InferenceSession _advance;
    private readonly GigaAmE2eVocab _vocab;
    private readonly bool _encoderUsesLanguageVector;
    private readonly string _featuresInputName;
    private readonly string _lengthInputName;

    private GigaAmMultilingualV2Pipeline(
        InferenceSession? preprocessor,
        InferenceSession encoder,
        InferenceSession advance,
        GigaAmE2eVocab vocab,
        bool encoderUsesLanguageVector,
        string featuresInputName,
        string lengthInputName)
    {
        _preprocessor = preprocessor;
        _encoder = encoder;
        _advance = advance;
        _vocab = vocab;
        _encoderUsesLanguageVector = encoderUsesLanguageVector;
        _featuresInputName = featuresInputName;
        _lengthInputName = lengthInputName;
    }

    public static GigaAmMultilingualV2Pipeline Load(string modelDir, ILogger? logger = null)
    {
        var preprocessorPath = Path.Combine(modelDir, GigaAmMultilingualV2Files.Preprocessor);
        InferenceSession? preprocessor = null;
        if (File.Exists(preprocessorPath))
        {
            preprocessor = CreateCpuSession(preprocessorPath);
            logger?.LogInformation("GigaAM v2 preprocessor ONNX loaded");
        }
        else
        {
            logger?.LogInformation(
                "GigaAM v2 preprocessor ONNX missing; using managed log-mel (export package with {File} for best parity)",
                GigaAmMultilingualV2Files.Preprocessor);
        }

        var encoderPath = ResolveEncoderPath(modelDir);
        var advancePath = Path.Combine(modelDir, GigaAmMultilingualV2Files.Advance);
        var vocabPath = Path.Combine(modelDir, GigaAmMultilingualV2Files.E2eVocab);

        var encoder = CreateCpuSession(encoderPath);
        var advance = CreateCpuSession(advancePath);
        var vocab = GigaAmE2eVocab.Load(vocabPath);

        var encoderInputs = encoder.InputMetadata.Keys.ToHashSet(StringComparer.Ordinal);
        var usesLanguage = encoderInputs.Contains("language_vector");
        var featuresName = encoderInputs.Contains("features") ? "features" : "audio_signal";
        var lengthName = encoderInputs.Contains("feature_lengths") ? "feature_lengths" : "length";

        logger?.LogInformation(
            "GigaAM Multilingual-v2 ORT pipeline loaded from {Dir} (encoder={Encoder}, language_vector={Lang})",
            modelDir,
            Path.GetFileName(encoderPath),
            usesLanguage);

        return new GigaAmMultilingualV2Pipeline(
            preprocessor,
            encoder,
            advance,
            vocab,
            usesLanguage,
            featuresName,
            lengthName);
    }

    public string Transcribe(IReadOnlyList<float> samples, int sampleRate, string? languageHint, ILogger? logger = null)
    {
        if (samples.Count == 0)
        {
            return string.Empty;
        }

        var pcm = AudioResampler.To16kMono(samples, sampleRate);
        if (pcm.Length == 0)
        {
            return string.Empty;
        }

        pcm = PadToMinLength(pcm, MinPcmSamples);
        if (pcm.Length > MaxPcmSamples)
        {
            logger?.LogWarning(
                "GigaAM v2 clip length {Seconds:F1}s exceeds {MaxSeconds}s; trimming tail",
                pcm.Length / (double)SampleRate,
                MaxPcmSamples / (double)SampleRate);
            pcm = pcm.AsSpan(0, MaxPcmSamples).ToArray();
        }

        var (features, frameCount) = ComputeFeatures(pcm);
        if (frameCount == 0)
        {
            return string.Empty;
        }

        var languageVector = GigaAmLanguageVector.ForHint(languageHint);
        using var encOut = RunEncoder(features, frameCount, languageVector);

        var encodedLen = ReadEncodedLen(encOut);
        var headOutputs = encOut.First(r => r.Name == "head_outputs").AsTensor<float>();

        var projected = headOutputs.ToArray();
        using var advanceOut = _advance.Run([
            NamedOnnxValue.CreateFromTensor(
                "projected",
                new DenseTensor<float>(projected, headOutputs.Dimensions.ToArray())),
            NamedOnnxValue.CreateFromTensor(
                "lengths",
                new DenseTensor<long>(new[] { encodedLen }, [1])),
        ]);

        var tokensTensor = advanceOut.First(r => r.Name == "tokens").AsTensor<int>();
        return DetokenizeE2e(tokensTensor, encodedLen);
    }

    private string DetokenizeE2e(Tensor<int> tokens, long encodedLen)
    {
        _ = encodedLen;
        var dims = tokens.Dimensions.ToArray();
        if (dims.Length != 3)
        {
            throw new InvalidOperationException($"Unexpected advance tokens rank: {dims.Length}");
        }

        var steps = dims[0];
        var heads = dims[1];
        var batch = dims[2];
        if (batch != 1 || heads < 1)
        {
            throw new InvalidOperationException($"Unexpected advance token shape: [{string.Join(',', dims)}]");
        }

        var flat = tokens.ToArray();
        var ids = new List<int>(steps);
        for (var step = 0; step < steps; step++)
        {
            var index = (step * heads * batch) + (E2eHeadIndex * batch);
            var token = flat[index];
            if (token >= 0)
            {
                ids.Add(token);
            }
        }

        return _vocab.DetokenizeTokenIds(ids);
    }

    private (float[] Features, int FrameCount) ComputeFeatures(float[] pcm)
    {
        if (_preprocessor is not null)
        {
            var waveforms = new DenseTensor<float>(pcm, [1, pcm.Length]);
            var waveformsLens = new DenseTensor<long>(new[] { (long)pcm.Length }, [1]);
            using var preOut = _preprocessor.Run([
                NamedOnnxValue.CreateFromTensor("waveforms", waveforms),
                NamedOnnxValue.CreateFromTensor("waveforms_lens", waveformsLens),
            ]);

            var featureName = preOut.Any(r => r.Name == "features")
                ? "features"
                : preOut.First().Name;
            var lenName = preOut.Any(r => r.Name == "features_lens")
                ? "features_lens"
                : "feature_lengths";

            var features = preOut.First(r => r.Name == featureName).AsTensor<float>().ToArray();
            var lens = preOut.First(r => r.Name == lenName).AsEnumerable<long>().FirstOrDefault();
            var frames = (int)Math.Clamp(lens, 0, int.MaxValue);
            if (frames == 0)
            {
                var dims = preOut.First(r => r.Name == featureName).AsTensor<float>().Dimensions;
                frames = dims.Length > 2 ? dims[2] : 0;
            }

            return (features, frames);
        }

        return GigaAmLogMel.Compute(pcm);
    }

    private IDisposableReadOnlyCollection<DisposableNamedOnnxValue> RunEncoder(
        float[] features,
        int frameCount,
        float[] languageVector)
    {
        var featureTensor = new DenseTensor<float>(features, [1, 64, frameCount]);
        var lengthTensor = new DenseTensor<long>(new[] { (long)frameCount }, [1]);

        var inputs = new List<NamedOnnxValue>
        {
            NamedOnnxValue.CreateFromTensor(_featuresInputName, featureTensor),
            NamedOnnxValue.CreateFromTensor(_lengthInputName, lengthTensor),
        };

        if (_encoderUsesLanguageVector)
        {
            inputs.Add(NamedOnnxValue.CreateFromTensor(
                "language_vector",
                new DenseTensor<float>(languageVector, [1, GigaAmLanguageVector.Dim])));
        }

        return _encoder.Run(inputs);
    }

    private static long ReadEncodedLen(IDisposableReadOnlyCollection<DisposableNamedOnnxValue> encOut)
    {
        var lenOutput = encOut.FirstOrDefault(r => r.Name is "encoded_len" or "encoded_lengths");
        if (lenOutput is null)
        {
            throw new InvalidOperationException("Encoder output is missing encoded length.");
        }

        if (lenOutput.Value is Tensor<long> longTensor)
        {
            return longTensor.ToArray().FirstOrDefault();
        }

        return encOut.First(r => r.Name is "encoded_len" or "encoded_lengths").AsEnumerable<long>().FirstOrDefault();
    }

    private static string ResolveEncoderPath(string modelDir)
    {
        var int8 = Path.Combine(modelDir, GigaAmMultilingualV2Files.EncoderInt8);
        if (File.Exists(int8))
        {
            return int8;
        }

        var fp32 = Path.Combine(modelDir, GigaAmMultilingualV2Files.EncoderFp32);
        if (File.Exists(fp32))
        {
            return fp32;
        }

        throw new FileNotFoundException(
            $"GigaAM Multilingual-v2 encoder ONNX not found in {modelDir}.");
    }

    private static float[] PadToMinLength(float[] pcm, int minSamples)
    {
        if (pcm.Length >= minSamples)
        {
            return pcm;
        }

        var padded = new float[minSamples];
        Array.Copy(pcm, padded, pcm.Length);
        return padded;
    }

    private static InferenceSession CreateCpuSession(string path)
    {
        var options = new SessionOptions
        {
            GraphOptimizationLevel = GraphOptimizationLevel.ORT_ENABLE_ALL,
            IntraOpNumThreads = Math.Min(Math.Max(Environment.ProcessorCount, 1), 8),
        };
        options.AppendExecutionProvider_CPU();
        return new InferenceSession(path, options);
    }

    public void Dispose()
    {
        _preprocessor?.Dispose();
        _encoder.Dispose();
        _advance.Dispose();
    }
}

public static class GigaAmMultilingualV2Files
{
    public const string Prefix = "multilingual_v2_rnnt";
    public const string EncoderInt8 = $"{Prefix}_encoder.int8.onnx";
    public const string EncoderFp32 = $"{Prefix}_encoder.onnx";
    public const string Advance = $"{Prefix}_advance.onnx";
    public const string E2eVocab = $"{Prefix}_e2e_vocab.txt";
    public const string Preprocessor = $"{Prefix}_preprocessor.onnx";
}