namespace OpenWinter.Client.Gameplay;

/// <summary>
/// The filter behind the class list's search box (long class tables: PRC and translations with hundreds of rows).
/// Every word of the query must appear in one of the keys (the shown name, the 2DA label), ignoring case, spaces,
/// underscores, hyphens and the middle dot, so "true necro", "TrueNecro" and "死灵" all find True Necromancer / 真死灵师.
/// The pinyin initials of a Chinese name work too ("zsls").
/// </summary>
public static class ListSearch
{
    public static bool Matches(string? query, params string?[] keys)
    {
        if (string.IsNullOrWhiteSpace(query)) return true;
        var hay = keys.Where(k => !string.IsNullOrEmpty(k)).Select(k => Fold(k!)).ToList();
        hay.AddRange(hay.Select(Initials).Where(i => i.Length > 0).ToList());
        foreach (var word in query.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            var w = Fold(word);
            if (w.Length > 0 && !hay.Any(h => h.Contains(w, StringComparison.Ordinal))) return false;
        }
        return true;
    }

    // The first character in pinyin order for each initial (no word starts with i, u or v).
    const string Boundaries = "阿八嚓哒妸发旮哈击喀垃妈拿哦啪七然仨他挖西压匝";
    const string Letters = "abcdefghjklmnopqrstwxyz";
    static readonly System.Globalization.CompareInfo Pinyin = System.Globalization.CultureInfo.GetCultureInfo("zh-CN").CompareInfo;

    /// <summary>
    /// The pinyin initial of each Chinese character, from the system's Chinese (pinyin) collation, so no table is
    /// shipped; a character with several readings gets the one it sorts by. Empty when there is no Chinese.
    /// </summary>
    static string Initials(string s)
    {
        var sb = new System.Text.StringBuilder(s.Length);
        foreach (var c in s)
        {
            if (c is < '一' or > '鿿') continue;
            int i = Boundaries.Length - 1;
            while (i >= 0 && Pinyin.Compare(c.ToString(), Boundaries[i].ToString()) < 0) i--;
            if (i >= 0) sb.Append(Letters[i]);
        }
        return sb.ToString();
    }

    static string Fold(string s)
    {
        var sb = new System.Text.StringBuilder(s.Length);
        foreach (var c in s)
            if (c is not (' ' or '_' or '-' or '·' or '・' or '　')) sb.Append(char.ToLowerInvariant(c));
        return sb.ToString();
    }
}
