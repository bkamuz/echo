namespace echo.Engines.GigaAmOrt;

/// <summary>SentencePiece id → text table from GigaAM e2e vocab export.</summary>
public sealed class GigaAmE2eVocab
{
    private const char WordBoundaryMarker = '\u2581';
    private readonly Dictionary<int, string> _table;

    public int BlankId { get; }

    private GigaAmE2eVocab(Dictionary<int, string> table, int blankId)
    {
        _table = table;
        BlankId = blankId;
    }

    public static GigaAmE2eVocab Load(string path)
    {
        var table = new Dictionary<int, string>();
        var blankId = -1;

        foreach (var rawLine in File.ReadAllLines(path))
        {
            var line = rawLine.TrimEnd('\r');
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            var splitIndex = line.LastIndexOf(' ');
            if (splitIndex <= 0 || splitIndex >= line.Length - 1)
            {
                continue;
            }

            var token = line[..splitIndex];
            if (!int.TryParse(line[(splitIndex + 1)..], out var id))
            {
                throw new InvalidOperationException($"Vocab id parse failed: {line}");
            }

            if (token == "<blk>")
            {
                blankId = id;
            }

            table[id] = token.Replace(WordBoundaryMarker, ' ');
        }

        if (blankId < 0)
        {
            throw new InvalidOperationException("Vocab is missing <blk> token.");
        }

        return new GigaAmE2eVocab(table, blankId);
    }

    public string DetokenizeTokenIds(IReadOnlyList<int> tokenIds)
    {
        var builder = new System.Text.StringBuilder(tokenIds.Count * 4);
        foreach (var id in tokenIds)
        {
            if (id < 0)
            {
                continue;
            }

            if (_table.TryGetValue(id, out var piece))
            {
                builder.Append(piece);
            }
        }

        return builder.ToString().TrimStart();
    }

    public string DetokenizeAdvanceOutput(ReadOnlySpan<int> flatTokens, int e2eHeadIndex)
    {
        var ids = new List<int>();
        for (var i = 0; i < flatTokens.Length; i++)
        {
            var value = flatTokens[i];
            if (value < 0)
            {
                continue;
            }

            ids.Add(value);
        }

        _ = e2eHeadIndex;
        return DetokenizeTokenIds(ids);
    }
}