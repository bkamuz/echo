namespace echo.Abstractions.Core;

public static class ModelRegistry
{
    public const string GigaAmRepo = "Smirnov75/GigaAM-v3-sherpa-onnx";
    public const string GigaAmE2ePrefix = "gigaam_v3_e2e_rnnt";
    public const string GigaAmRnntPrefix = "gigaam_v3_rnnt";
    public const string GigaAmE2eCtcPrefix = "gigaam_v3_e2e_ctc";

    /// <summary>Maintainer GitHub repo hosting the sherpa-ready Multilingual CTC assets.</summary>
    public const string GigaAmMultilingualRepo = "bkamuz/echo";
    public const string GigaAmMultilingualReleaseTag = "gigaam-multilingual-ctc";
    public const string GigaAmMultilingualPrefix = "gigaam_multilingual_ctc";

    /// <summary>Sherpa-ready Multilingual Large CTC (~600M int8) on Hugging Face.</summary>
    public const string GigaAmMultilingualLargeRepo = "fussraider/GigaAM-Multilingual-sherpa-onnx-ctc";
    public const string GigaAmMultilingualLargePrefix = "gigaam_multilingual_large_ctc";

    /// <summary>Published ORT bundle for GigaAM-Multilingual-v2 (e2e RNN-T). See release <c>gigaam-multilingual-v2-ort</c>.</summary>
    public const string GigaAmMultilingualV2Repo = "bkamuz/echo";
    public const string GigaAmMultilingualV2ReleaseTag = "gigaam-multilingual-v2-ort";
    public const string GigaAmMultilingualV2Prefix = "multilingual_v2_rnnt";

    public static IReadOnlyList<string> WhisperSizes { get; } =
        ["tiny", "base", "small", "medium", "large-v3", "large-v3-turbo"];

    public static IReadOnlyList<string> GigaAmE2eAllowPatterns { get; } =
    [
        $"{GigaAmE2ePrefix}_encoder_int8.onnx",
        $"{GigaAmE2ePrefix}_encoder.onnx",
        $"{GigaAmE2ePrefix}_decoder.onnx",
        $"{GigaAmE2ePrefix}_joint.onnx",
        $"{GigaAmE2ePrefix}_tokens.txt",
        "config.json",
    ];

    public static IReadOnlyList<string> GigaAmRnntAllowPatterns { get; } =
    [
        $"{GigaAmRnntPrefix}_encoder_int8.onnx",
        $"{GigaAmRnntPrefix}_encoder.onnx",
        $"{GigaAmRnntPrefix}_decoder.onnx",
        $"{GigaAmRnntPrefix}_joint.onnx",
        $"{GigaAmRnntPrefix}_tokens.txt",
        "config.json",
    ];

    public static IReadOnlyList<string> GigaAmE2eCtcAllowPatterns { get; } =
    [
        $"{GigaAmE2eCtcPrefix}_int8.onnx",
        $"{GigaAmE2eCtcPrefix}.onnx",
        $"{GigaAmE2eCtcPrefix}_tokens.txt",
        "config.json",
    ];

    public static IReadOnlyList<string> GigaAmMultilingualAllowPatterns { get; } =
    [
        $"{GigaAmMultilingualPrefix}_int8.onnx",
        $"{GigaAmMultilingualPrefix}.onnx",
        $"{GigaAmMultilingualPrefix}_tokens.txt",
    ];

    public static IReadOnlyList<string> GigaAmMultilingualLargeAllowPatterns { get; } =
    [
        "large/model.int8.onnx",
        "large/model.onnx",
        "large/tokens.txt",
        $"{GigaAmMultilingualLargePrefix}_int8.onnx",
        $"{GigaAmMultilingualLargePrefix}.onnx",
        $"{GigaAmMultilingualLargePrefix}_tokens.txt",
    ];

    public static IReadOnlyList<string> GigaAmMultilingualV2AllowPatterns { get; } =
    [
        $"{GigaAmMultilingualV2Prefix}_encoder.int8.onnx",
        $"{GigaAmMultilingualV2Prefix}_encoder.onnx",
        $"{GigaAmMultilingualV2Prefix}_advance.onnx",
        $"{GigaAmMultilingualV2Prefix}_e2e_vocab.txt",
        $"{GigaAmMultilingualV2Prefix}_preprocessor.onnx",
        $"{GigaAmMultilingualV2Prefix}_preprocessor.onnx.data",
    ];

    /// <summary>sherpa-onnx file prefix inside csukuangfj/sherpa-onnx-whisper-{prefix}.</summary>
    public static string WhisperRepoPrefix(string size) => size == "large-v3-turbo" ? "turbo" : size;

    public static string WhisperRepo(string size) => $"csukuangfj/sherpa-onnx-whisper-{WhisperRepoPrefix(size)}";

    public static IReadOnlyList<string> WhisperAllowPatterns(string size)
    {
        var p = WhisperRepoPrefix(size);
        return [$"{p}-encoder.int8.onnx", $"{p}-decoder.int8.onnx", $"{p}-tokens.txt"];
    }

    public static WhisperModelFiles WhisperFiles(string size)
    {
        var dir = AppPaths.WhisperDir(size);
        var p = WhisperRepoPrefix(size);
        return new WhisperModelFiles(
            Path.Combine(dir, $"{p}-encoder.int8.onnx"),
            Path.Combine(dir, $"{p}-decoder.int8.onnx"),
            Path.Combine(dir, $"{p}-tokens.txt"));
    }

    public static bool IsWhisperDownloaded(string size)
    {
        var f = WhisperFiles(size);
        return File.Exists(f.Encoder) && File.Exists(f.Decoder) && File.Exists(f.Tokens);
    }

    /// <summary>Whisper language code; empty = auto-detect.</summary>
    public static string WhisperLanguageFor(string? language) =>
        string.IsNullOrWhiteSpace(language) || language is "auto" or "system" ? string.Empty : language.Trim().ToLowerInvariant();

    public static string WhisperSizeFromSpecId(string specId) =>
        specId.StartsWith("whisper-", StringComparison.Ordinal) ? specId["whisper-".Length..] : specId;

    public static ModelSpec WhisperSpec(string size) => new(
        Id: $"whisper-{size}",
        Title: $"Whisper {size}",
        Engine: "whisper",
        RepoId: WhisperRepo(size),
        LocalDir: AppPaths.WhisperDir(size),
        AllowPatterns: WhisperAllowPatterns(size));

    public const string OmnilingualRepo = "csukuangfj2/sherpa-onnx-omnilingual-asr-1600-languages-300M-ctc-int8-2025-11-12";

    public static IReadOnlyList<string> OmnilingualAllowPatterns { get; } =
    [
        "model.int8.onnx",
        "tokens.txt",
    ];

    public static ModelSpec OmnilingualSpec() => new(
        Id: "omnilingual-300m",
        Title: "Omnilingual ASR 300M",
        Engine: "omnilingual",
        RepoId: OmnilingualRepo,
        LocalDir: AppPaths.OmnilingualDir,
        AllowPatterns: OmnilingualAllowPatterns);

    public static IReadOnlyList<string> GigaAmSizes { get; } =
        ["e2e", "e2e-ctc", "rnnt", "multilingual", "multilingual-large"];

    public static bool IsGigaAmCtcVariant(string variant) =>
        variant is "e2e-ctc" or "multilingual" or "multilingual-large";

    public static string GigaAmLocalDirFor(string variant) => variant switch
    {
        "multilingual" => AppPaths.GigaAmMultilingualDir,
        "multilingual-large" => AppPaths.GigaAmMultilingualLargeDir,
        _ => AppPaths.GigaAmDir,
    };

    public static ModelSpec? GigaAmSpecFor(string variant) => variant switch
    {
        "e2e" => new ModelSpec(
            Id: "gigaam-v3-e2e",
            Title: "GigaAM v3 e2e",
            Engine: "gigaam",
            RepoId: GigaAmRepo,
            LocalDir: AppPaths.GigaAmDir,
            AllowPatterns: GigaAmE2eAllowPatterns),
        "e2e-ctc" => new ModelSpec(
            Id: "gigaam-v3-e2e-ctc",
            Title: "GigaAM v3 e2e-ctc",
            Engine: "gigaam",
            RepoId: GigaAmRepo,
            LocalDir: AppPaths.GigaAmDir,
            AllowPatterns: GigaAmE2eCtcAllowPatterns),
        "rnnt" => new ModelSpec(
            Id: "gigaam-v3-rnnt",
            Title: "GigaAM v3 rnnt",
            Engine: "gigaam",
            RepoId: GigaAmRepo,
            LocalDir: AppPaths.GigaAmDir,
            AllowPatterns: GigaAmRnntAllowPatterns),
        "multilingual" => new ModelSpec(
            Id: "gigaam-multilingual-ctc",
            Title: "GigaAM Multilingual CTC",
            Engine: "gigaam",
            RepoId: GigaAmMultilingualRepo,
            LocalDir: AppPaths.GigaAmMultilingualDir,
            AllowPatterns: GigaAmMultilingualAllowPatterns,
            GitHubReleaseTag: GigaAmMultilingualReleaseTag),
        "multilingual-large" => new ModelSpec(
            Id: "gigaam-multilingual-large-ctc",
            Title: "GigaAM Multilingual Large CTC",
            Engine: "gigaam",
            RepoId: GigaAmMultilingualLargeRepo,
            LocalDir: AppPaths.GigaAmMultilingualLargeDir,
            AllowPatterns: GigaAmMultilingualLargeAllowPatterns),
        _ => null,
    };

    public static string GigaAmVariantFromSpecId(string specId) => specId switch
    {
        "gigaam-v3-rnnt" => "rnnt",
        "gigaam-v3-e2e-ctc" => "e2e-ctc",
        "gigaam-multilingual-ctc" => "multilingual",
        "gigaam-multilingual-large-ctc" => "multilingual-large",
        _ => "e2e",
    };

    public static GigaAmBundlePaths? ResolveGigaAmBundle(string dir, string variant)
    {
        if (!Directory.Exists(dir) || IsGigaAmCtcVariant(variant))
        {
            return null;
        }

        var prefix = variant switch
        {
            "rnnt" => GigaAmRnntPrefix,
            "e2e" => GigaAmE2ePrefix,
            _ => null,
        };
        if (prefix is null)
        {
            return null;
        }

        var int8 = GigaAmBundlePaths.ForInt8(dir, prefix);
        if (IsCompleteBundle(int8))
        {
            return int8;
        }

        var fp32 = GigaAmBundlePaths.ForPrefix(dir, prefix);
        return IsCompleteBundle(fp32) ? fp32 : null;
    }

    public static GigaAmCtcPaths? ResolveGigaAmCtc(string dir, string variant)
    {
        if (!Directory.Exists(dir) || !IsGigaAmCtcVariant(variant))
        {
            return null;
        }

        if (variant == "multilingual-large")
        {
            return ResolveGigaAmMultilingualLargeCtc(dir);
        }

        var prefix = variant switch
        {
            "e2e-ctc" => GigaAmE2eCtcPrefix,
            "multilingual" => GigaAmMultilingualPrefix,
            _ => null,
        };
        if (prefix is null)
        {
            return null;
        }

        return ResolveGigaAmCtcByPrefix(dir, prefix);
    }

    private static GigaAmCtcPaths? ResolveGigaAmMultilingualLargeCtc(string dir)
    {
        var flat = ResolveGigaAmCtcByPrefix(dir, GigaAmMultilingualLargePrefix);
        if (flat is not null)
        {
            return flat;
        }

        var hfTokens = Path.Combine(dir, "large", "tokens.txt");
        if (!File.Exists(hfTokens))
        {
            return null;
        }

        var hfInt8 = Path.Combine(dir, "large", "model.int8.onnx");
        if (File.Exists(hfInt8))
        {
            return new GigaAmCtcPaths(hfInt8, hfTokens);
        }

        var hfFp32 = Path.Combine(dir, "large", "model.onnx");
        return File.Exists(hfFp32) ? new GigaAmCtcPaths(hfFp32, hfTokens) : null;
    }

    private static GigaAmCtcPaths? ResolveGigaAmCtcByPrefix(string dir, string prefix)
    {
        var tokens = Path.Combine(dir, $"{prefix}_tokens.txt");
        if (!File.Exists(tokens))
        {
            return null;
        }

        var int8 = Path.Combine(dir, $"{prefix}_int8.onnx");
        if (File.Exists(int8))
        {
            return new GigaAmCtcPaths(int8, tokens);
        }

        var fp32 = Path.Combine(dir, $"{prefix}.onnx");
        return File.Exists(fp32) ? new GigaAmCtcPaths(fp32, tokens) : null;
    }

    public static bool IsGigaAmVariantDownloaded(string dir, string variant) =>
        IsGigaAmCtcVariant(variant)
            ? ResolveGigaAmCtc(dir, variant) is not null
            : ResolveGigaAmBundle(dir, variant) is not null;

    public static ModelSpec GigaAmMultilingualV2Spec() => new(
        Id: "gigaam-multilingual-v2-ort",
        Title: "GigaAM Multilingual v2 e2e",
        Engine: "gigaam_multilingual_v2",
        RepoId: GigaAmMultilingualV2Repo,
        LocalDir: AppPaths.GigaAmMultilingualV2Dir,
        AllowPatterns: GigaAmMultilingualV2AllowPatterns,
        GitHubReleaseTag: GigaAmMultilingualV2ReleaseTag);

    public static bool IsGigaAmMultilingualV2Downloaded(string dir)
    {
        if (!Directory.Exists(dir))
        {
            return false;
        }

        var vocab = Path.Combine(dir, $"{GigaAmMultilingualV2Prefix}_e2e_vocab.txt");
        var advance = Path.Combine(dir, $"{GigaAmMultilingualV2Prefix}_advance.onnx");
        var preprocessor = Path.Combine(dir, $"{GigaAmMultilingualV2Prefix}_preprocessor.onnx");
        var preprocessorData = Path.Combine(dir, $"{GigaAmMultilingualV2Prefix}_preprocessor.onnx.data");
        var int8 = Path.Combine(dir, $"{GigaAmMultilingualV2Prefix}_encoder.int8.onnx");
        var fp32 = Path.Combine(dir, $"{GigaAmMultilingualV2Prefix}_encoder.onnx");
        return File.Exists(vocab)
            && File.Exists(advance)
            && File.Exists(preprocessor)
            && File.Exists(preprocessorData)
            && (File.Exists(int8) || File.Exists(fp32));
    }

    public static ModelSpec ParakeetNpuSpec() => new(
        Id: "parakeet-npu-htp",
        Title: "Parakeet TDT 0.6B (HTP)",
        Engine: "parakeet_npu",
        RepoId: "trsdn/parakeet-tdt-0.6b-v3-htp-int8-8s",
        LocalDir: AppPaths.ParakeetNpuDir);

    /// <summary>Files the Whisper Turbo NPU engine needs (Qualcomm AI Hub precompiled QNN ONNX + OpenAI vocab).</summary>
    public static IReadOnlyList<string> WhisperNpuRequiredFiles { get; } =
    [
        "encoder.onnx",
        "encoder.bin",
        "decoder.onnx",
        "decoder.bin",
        "metadata.json",
        "vocab.json",
        "added_tokens.json",
    ];

    public static ModelSpec WhisperNpuSpec() => new(
        Id: "whisper-large-v3-turbo-npu",
        Title: "Whisper Large-V3-Turbo (NPU)",
        Engine: "whisper_npu",
        RepoId: "qualcomm/Whisper-Large-V3-Turbo",
        LocalDir: AppPaths.WhisperNpuDir);

    public static bool IsWhisperNpuDownloaded(string dir) =>
        WhisperNpuRequiredFiles.All(f =>
        {
            var p = Path.Combine(dir, f);
            return File.Exists(p) && new FileInfo(p).Length > 0;
        });

    public static ModelSpec? SpecForEngine(string engine, string whisperModelSize, string gigaAmModelSize) =>
        engine switch
        {
            "gigaam" => GigaAmSpecFor(gigaAmModelSize),
            "whisper" => WhisperSpec(whisperModelSize),
            "omnilingual" => OmnilingualSpec(),
            "parakeet_npu" => ParakeetNpuSpec(),
            "whisper_npu" => WhisperNpuSpec(),
            "gigaam_multilingual_v2" => GigaAmMultilingualV2Spec(),
            _ => null,
        };

    public static bool IsEngineModelDownloaded(string engine, string whisperModelSize, string gigaAmModelSize) =>
        SpecForEngine(engine, whisperModelSize, gigaAmModelSize)?.IsDownloaded() ?? false;

    private static bool IsCompleteBundle(GigaAmBundlePaths paths) =>
        File.Exists(paths.Encoder)
        && File.Exists(paths.Decoder)
        && File.Exists(paths.Joiner)
        && File.Exists(paths.Tokens);
}

public sealed record GigaAmBundlePaths(string Encoder, string Decoder, string Joiner, string Tokens)
{
    public static GigaAmBundlePaths ForPrefix(string dir, string prefix) => new(
        Path.Combine(dir, $"{prefix}_encoder.onnx"),
        Path.Combine(dir, $"{prefix}_decoder.onnx"),
        Path.Combine(dir, $"{prefix}_joint.onnx"),
        Path.Combine(dir, $"{prefix}_tokens.txt"));

    public static GigaAmBundlePaths ForInt8(string dir, string prefix) => new(
        Path.Combine(dir, $"{prefix}_encoder_int8.onnx"),
        Path.Combine(dir, $"{prefix}_decoder.onnx"),
        Path.Combine(dir, $"{prefix}_joint.onnx"),
        Path.Combine(dir, $"{prefix}_tokens.txt"));
}

public sealed record GigaAmCtcPaths(string Model, string Tokens);

public sealed record WhisperModelFiles(string Encoder, string Decoder, string Tokens);
