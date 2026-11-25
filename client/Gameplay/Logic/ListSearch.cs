namespace OpenWinter.Client.Gameplay;

/// <summary>
/// The filter behind the class list's search box (long class tables: PRC and translations with hundreds of rows).
/// Every word of the query must appear in one of the keys (the shown name, the 2DA label), ignoring case, spaces,
/// underscores, hyphens and the middle dot, so "true necro", "TrueNecro" and "死灵" all find True Necromancer / 真死灵师.
/// </summary>
public static class ListSearch
{
    public static bool Matches(string? query, params string?[] keys)
    {
        if (string.IsNullOrWhiteSpace(query)) return true;
        var hay = keys.Where(k => !string.IsNullOrEmpty(k)).Select(k => Fold(k!)).ToArray();
        foreach (var word in query.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            var w = Fold(word);
            if (w.Length > 0 && !hay.Any(h => h.Contains(w, StringComparison.Ordinal))) return false;
        }
        return true;
    }

    static string Fold(string s)
    {
        var sb = new System.Text.StringBuilder(s.Length);
        foreach (var c in s)
            if (c is not (' ' or '_' or '-' or '·' or '・' or '　')) sb.Append(char.ToLowerInvariant(c));
        return sb.ToString();
    }
}
