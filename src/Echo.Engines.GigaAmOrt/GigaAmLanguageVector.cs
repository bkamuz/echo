namespace echo.Engines.GigaAmOrt;

/// <summary>
/// Language-conditioning vector for GigaAM-Multilingual-v2 ONNX encoder (32 slots).
/// Slot 0 = auto-detect; slot <c>i + 1</c> selects language at index <c>i</c>.
/// </summary>
public static class GigaAmLanguageVector
{
    public const int Dim = 32;

    public static readonly IReadOnlyList<string> LanguageOrder =
    [
        "ru", "en", "kk", "ky", "uz", "be", "fr", "es", "ba", "ka", "hy", "ro", "tk", "az", "tg",
        "de", "it", "nl", "pl", "pt", "tt",
    ];

    public static float[] ForHint(string? languageHint)
    {
        var vector = new float[Dim];
        if (string.IsNullOrWhiteSpace(languageHint)
            || languageHint is "auto" or "system"
            || languageHint.Equals("ru-en", StringComparison.OrdinalIgnoreCase))
        {
            vector[0] = 1f;
            return vector;
        }

        var tag = languageHint.Trim().ToLowerInvariant();
        var index = -1;
        for (var i = 0; i < LanguageOrder.Count; i++)
        {
            if (LanguageOrder[i] == tag)
            {
                index = i;
                break;
            }
        }

        if (index < 0)
        {
            vector[0] = 1f;
            return vector;
        }

        vector[index + 1] = 1f;
        return vector;
    }
}