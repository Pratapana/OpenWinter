namespace OpenWinter.Client.Gameplay;

/// <summary>
/// The filter chips over the class and race lists. A chip is on or off; chips of one group (where the row comes from,
/// the source book, base or prestige) add up, the groups and the spellcasting switch narrow down.
/// </summary>
public static class ClassFilter
{
    public const string Original = "Original", Monster = "Monster", Base = "Base", Prestige = "Prestige";

    /// <summary>The origin chip a class falls under: the source tag, "Original" for the game's own classes.</summary>
    public static string Origin(bool stock, string source, string monsterTag) =>
        stock ? Original : source == monsterTag ? Monster : source;

    /// <summary>The books of a 2DA ForkBook cell; several are separated by "|".</summary>
    public static string[] Books(string cell) => cell.Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    /// <summary>A book chip: a picked one stays in sight; the others only while the list is open and they still lead to a card.</summary>
    public static bool BookChipShown(bool open, bool picked, bool reachable) => picked || (open && reachable);

    public static bool Matches(ISet<string> origins, ISet<string> kinds, bool casterOnly, string origin, bool prestige, bool caster,
        ISet<string>? books = null, string[]? itemBooks = null) =>
        (origins.Count == 0 || origins.Contains(origin))
        && (books == null || books.Count == 0 || (itemBooks != null && books.Overlaps(itemBooks)))
        && (kinds.Count == 0 || kinds.Contains(prestige ? Prestige : Base))
        && (!casterOnly || caster);
}
