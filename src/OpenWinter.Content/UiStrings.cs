namespace OpenWinter.Content;

/// <summary>
/// The table behind the translation of OpenWinter's own interface text (text the game's dialog.tlk does not cover):
/// <c>localization/&lt;language&gt;.tsv</c>, one "English&lt;TAB&gt;translation" per line, '#' comments, "\n" for a line break.
/// </summary>
public static class UiStrings
{
    /// <summary>
    /// Pairs to register. Each entry also answers for its upper-case form, because several headings upper-case their
    /// text before it is shown; an explicit entry wins over a derived one. Lines without a translation are skipped.
    /// </summary>
    public static Dictionary<string, string> Parse(IEnumerable<string> lines)
    {
        var table = new Dictionary<string, string>(StringComparer.Ordinal);
        var upper = new List<(string, string)>();
        foreach (var line in lines)
        {
            if (line.Length == 0 || line[0] == '#') continue;
            var parts = line.Split('\t');
            if (parts.Length < 2 || parts[0].Length == 0 || parts[1].Length == 0) continue;
            string source = parts[0].Replace("\\n", "\n"), text = parts[1].Replace("\\n", "\n");
            table[source] = text;
            upper.Add((source.ToUpperInvariant(), text));
        }
        foreach (var (source, text) in upper) table.TryAdd(source, text);
        return table;
    }
}
