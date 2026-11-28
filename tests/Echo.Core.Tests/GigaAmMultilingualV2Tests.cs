using echo.Abstractions.Core;
using echo.Abstractions.Engines;
using echo.Core;
using echo.Engines.GigaAmOrt;

namespace echo.Core.Tests;

public sealed class GigaAmMultilingualV2Tests
{
    [Theory]
    [InlineData("auto", 0)]
    [InlineData("ru", 1)]
    [InlineData("en", 2)]
    [InlineData("de", 16)]
    [InlineData("unknown", 0)]
    public void LanguageVector_SelectsExpectedSlot(string hint, int expectedIndex)
    {
        var vector = GigaAmLanguageVector.ForHint(hint);
        Assert.Equal(1f, vector[expectedIndex]);
        Assert.Equal(1, vector.Count(v => v > 0f));
    }

    [Fact]
    public void SpecForEngine_ResolvesGigaAmMultilingualV2()
    {
        var spec = ModelRegistry.SpecForEngine("gigaam_multilingual_v2", "small", "e2e");
        Assert.NotNull(spec);
        Assert.Equal("gigaam-multilingual-v2-ort", spec!.Id);
        Assert.Equal(ModelRegistry.GigaAmMultilingualV2Repo, spec.RepoId);
        Assert.Equal(ModelRegistry.GigaAmMultilingualV2ReleaseTag, spec.GitHubReleaseTag);
    }

    [Fact]
    public void IsDownloaded_RequiresEncoderAdvanceAndVocab()
    {
        var dir = GigaAmTestFixtures.CreateTempDir();
        try
        {
            Assert.False(ModelRegistry.IsGigaAmMultilingualV2Downloaded(dir));
            File.WriteAllText(Path.Combine(dir, "multilingual_v2_rnnt_e2e_vocab.txt"), "a");
            File.WriteAllText(Path.Combine(dir, "multilingual_v2_rnnt_advance.onnx"), "a");
            File.WriteAllText(Path.Combine(dir, "multilingual_v2_rnnt_encoder.int8.onnx"), "a");
            File.WriteAllText(Path.Combine(dir, "multilingual_v2_rnnt_preprocessor.onnx"), "a");
            File.WriteAllText(Path.Combine(dir, "multilingual_v2_rnnt_preprocessor.onnx.data"), "a");
            Assert.True(ModelRegistry.IsGigaAmMultilingualV2Downloaded(dir));
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    [Fact]
    public void EngineDisplayNames_IncludesMultilingualV2()
    {
        var options = new echo.Abstractions.Engines.EngineOptions
        {
            Engine = "gigaam_multilingual_v2",
            Device = ExecutionProviderResolver.CpuDevice,
        };
        Assert.Equal(
            "GigaAM Multilingual v2 e2e (CPU)",
            EngineDisplayNames.ForOptions("gigaam_multilingual_v2", options));
    }

    [Fact]
    public void Vocab_DetokenizesSentencePieceBoundary()
    {
        var dir = GigaAmTestFixtures.CreateTempDir();
        try
        {
            var path = Path.Combine(dir, "vocab.txt");
            File.WriteAllText(path, "▁hello 10\n<blk> 11\n");
            var vocab = GigaAmE2eVocab.Load(path);
            Assert.Equal("hello", vocab.DetokenizeTokenIds([10]));
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }
}