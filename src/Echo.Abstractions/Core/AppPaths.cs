namespace echo.Abstractions.Core;

public static class AppPaths
{
    public static string BaseDir
    {
        get
        {
            if (OperatingSystem.IsWindows())
            {
                var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
                return Path.Combine(appData, "Echo");
            }

            if (OperatingSystem.IsMacOS())
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                    "Library",
                    "Application Support",
                    "Echo");
            }

            var xdg = Environment.GetEnvironmentVariable("XDG_CONFIG_HOME");
            var configRoot = string.IsNullOrWhiteSpace(xdg)
                ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".config")
                : xdg;
            return Path.Combine(configRoot, "echo");
        }
    }

    public static string ModelsDir => Path.Combine(BaseDir, "models");
    public static string ConfigPath => Path.Combine(BaseDir, "config.json");
    public static string HistoryPath => Path.Combine(BaseDir, "history.jsonl");
    public static string DictionaryPath => Path.Combine(BaseDir, "dictionary.json");
    public static string LogPath => Path.Combine(BaseDir, "echo.log");
    public static string UpdateLogPath => Path.Combine(BaseDir, "echo-update.log");
    public static string CrashDir => Path.Combine(BaseDir, "crashes");
    public static string SherpaWorkerLogPath => Path.Combine(BaseDir, "echo-sherpa-worker.log");
    public static string ParakeetQnnWorkerLogPath => Path.Combine(BaseDir, "echo-parakeet-qnn-worker.log");

    public static string WhisperDir(string modelSize) => Path.Combine(ModelsDir, "whisper", modelSize);
    public static string GigaAmDir => Path.Combine(ModelsDir, "gigaam-v3");
    public static string GigaAmMultilingualDir => Path.Combine(ModelsDir, "gigaam-multilingual");
    public static string GigaAmMultilingualLargeDir => Path.Combine(ModelsDir, "gigaam-multilingual-large");
    public static string GigaAmMultilingualV2Dir => Path.Combine(ModelsDir, "gigaam-multilingual-v2-ort");
    public static string OmnilingualDir => Path.Combine(ModelsDir, "omnilingual-300m");
    public static string DirectMlDir => Path.Combine(BaseDir, "directml");
    public static string NpuDir => Path.Combine(BaseDir, "qnn");
    public static string ParakeetNpuDir => Path.Combine(ModelsDir, "parakeet-npu");
    /// <summary>Separate ORT 1.30 + QAIRT 2.50 runtime for Whisper NPU (Parakeet keeps qnn\ on ORT 1.24).</summary>
    public static string NpuWhisperRuntimeDir => Path.Combine(BaseDir, "qnn-whisper");
    public static string WhisperNpuDir => Path.Combine(ModelsDir, "whisper-turbo-npu");

    public static void EnsureDirectories()
    {
        Directory.CreateDirectory(BaseDir);
        Directory.CreateDirectory(ModelsDir);
    }
}
