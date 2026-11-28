using System.Diagnostics;
using echo.Engines.GigaAmOrt;
using Microsoft.ML.OnnxRuntime;

if (args.Length < 3)
{
    Console.Error.WriteLine("Usage: GigaAmV2OrtCheck <wav16k-or-any> <lang:auto|ru|en> <model-dir>");
    return 2;
}

var wavPath = args[0];
var lang = args[1];
var modelDir = args[2];

var pcm = WavReader.ReadMonoFloat(wavPath, out var sampleRate);
if (pcm.Length == 0)
{
    Console.Error.WriteLine("Empty or unreadable WAV");
    return 1;
}

if (!echo.Abstractions.Core.ModelRegistry.IsGigaAmMultilingualV2Downloaded(modelDir))
{
    Console.Error.WriteLine($"Model missing under {modelDir}");
    return 1;
}

using var pipeline = GigaAmMultilingualV2Pipeline.Load(modelDir, null);
var sw = Stopwatch.StartNew();
var text = pipeline.Transcribe(pcm, sampleRate, lang, null);
sw.Stop();
Console.Error.WriteLine($"elapsed_ms={sw.ElapsedMilliseconds}");
Console.Write(text);
return 0;

internal static class WavReader
{
    public static float[] ReadMonoFloat(string path, out int sampleRate)
    {
        sampleRate = 16000;
        using var fs = File.OpenRead(path);
        using var br = new BinaryReader(fs);
        if (br.ReadUInt32() != 0x46464952)
        {
            throw new InvalidDataException("Not RIFF");
        }

        _ = br.ReadUInt32();
        if (br.ReadUInt32() != 0x45564157)
        {
            throw new InvalidDataException("Not WAVE");
        }

        ushort audioFormat = 0;
        ushort channels = 1;
        uint dataSize = 0;
        var dataOffset = 0L;
        sampleRate = 16000;

        while (fs.Position < fs.Length - 8)
        {
            var chunkId = br.ReadUInt32();
            var chunkSize = br.ReadUInt32();
            if (chunkId == 0x20746D66)
            {
                audioFormat = br.ReadUInt16();
                channels = br.ReadUInt16();
                sampleRate = br.ReadInt32();
                br.ReadUInt32();
                br.ReadUInt16();
                br.ReadUInt16();
                var remaining = chunkSize - 16;
                if (remaining > 0)
                {
                    fs.Position += remaining;
                }
            }
            else if (chunkId == 0x61746164)
            {
                dataOffset = fs.Position;
                dataSize = chunkSize;
                break;
            }
            else
            {
                fs.Position += chunkSize;
            }
        }

        if (dataSize == 0)
        {
            return [];
        }

        fs.Position = dataOffset;
        var samples = new float[dataSize / (audioFormat == 3 ? 4 : 2)];
        for (var i = 0; i < samples.Length; i++)
        {
            samples[i] = audioFormat switch
            {
                3 => br.ReadSingle(),
                1 => br.ReadInt16() / 32768f,
                _ => throw new NotSupportedException($"WAV format {audioFormat}"),
            };
        }

        if (channels > 1)
        {
            var mono = new float[samples.Length / channels];
            for (var i = 0; i < mono.Length; i++)
            {
                var sum = 0f;
                for (var c = 0; c < channels; c++)
                {
                    sum += samples[(i * channels) + c];
                }

                mono[i] = sum / channels;
            }

            return mono;
        }

        return samples;
    }
}