using echo.Abstractions.Engines;
using Microsoft.Extensions.Logging;

namespace echo.Engines.GigaAmOrt;

public sealed class GigaAmMultilingualV2Engine : ITranscriptionEngine, IDisposable
{
    private readonly ILogger<GigaAmMultilingualV2Engine> _logger;
    private GigaAmMultilingualV2Pipeline? _pipeline;
    private string _languageHint = "auto";

    public GigaAmMultilingualV2Engine(ILogger<GigaAmMultilingualV2Engine> logger)
    {
        _logger = logger;
    }

    public string EngineId => "gigaam_multilingual_v2";

    public string DisplayName => "GigaAM Multilingual v2 e2e (CPU)";

    public void Configure(EngineOptions options)
    {
        _languageHint = string.IsNullOrWhiteSpace(options.Language) ? "auto" : options.Language.Trim();
    }

    public Task EnsureLoadedAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (_pipeline is not null)
        {
            return Task.CompletedTask;
        }

        var modelDir = echo.Abstractions.Core.AppPaths.GigaAmMultilingualV2Dir;
        if (!IsModelPresent(modelDir))
        {
            throw new InvalidOperationException(
                "GigaAM Multilingual-v2 ONNX package is not installed. Download it from Settings.");
        }

        _logger.LogInformation("Loading GigaAM Multilingual-v2 ONNX pipeline from {Dir}", modelDir);
        _pipeline = GigaAmMultilingualV2Pipeline.Load(modelDir, _logger);
        _logger.LogInformation("GigaAM Multilingual-v2 ready (ORT CPU, e2e head)");
        return Task.CompletedTask;
    }

    public Task<string> TranscribeAsync(
        float[] samples,
        int sampleRate,
        CancellationToken cancellationToken = default)
    {
        if (_pipeline is null)
        {
            throw new InvalidOperationException("GigaAM Multilingual-v2 model is not loaded.");
        }

        cancellationToken.ThrowIfCancellationRequested();
        var text = _pipeline.Transcribe(samples, sampleRate, _languageHint, _logger);
        _logger.LogInformation("GigaAM Multilingual-v2 transcribe complete chars={Chars}", text.Length);
        return Task.FromResult(text);
    }

    public void Unload()
    {
        _pipeline?.Dispose();
        _pipeline = null;
    }

    public void Dispose() => Unload();

    internal static bool IsModelPresent(string modelDir)
    {
        if (!Directory.Exists(modelDir))
        {
            return false;
        }

        var vocab = Path.Combine(modelDir, GigaAmMultilingualV2Files.E2eVocab);
        var advance = Path.Combine(modelDir, GigaAmMultilingualV2Files.Advance);
        if (!File.Exists(vocab) || !File.Exists(advance))
        {
            return false;
        }

        var int8 = Path.Combine(modelDir, GigaAmMultilingualV2Files.EncoderInt8);
        var fp32 = Path.Combine(modelDir, GigaAmMultilingualV2Files.EncoderFp32);
        return File.Exists(int8) || File.Exists(fp32);
    }
}