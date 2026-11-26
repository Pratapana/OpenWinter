namespace OpenWinter.Client.Gameplay;

/// <summary>
/// The filter chips over the class list. A chip is on or off; chips of one group (where the class comes from, base or
/// prestige) add up, the groups and the spellcasting switch narrow down.
/// </summary>
public static class ClassFilter
{
    public const string Original = "Original", Monster = "Monster", Base = "Base", Prestige = "Prestige";

    /// <summary>The origin chip a class falls under: the source tag, "Original" for the game's own classes.</summary>
    public static string Origin(bool stock, string source, string monsterTag) =>
        stock ? Original : source == monsterTag ? Monster : source;

    public static bool Matches(ISet<string> origins, ISet<string> kinds, bool casterOnly, string origin, bool prestige, bool caster) =>
        (origins.Count == 0 || origins.Contains(origin))
        && (kinds.Count == 0 || kinds.Contains(prestige ? Prestige : Base))
        && (!casterOnly || caster);
}
