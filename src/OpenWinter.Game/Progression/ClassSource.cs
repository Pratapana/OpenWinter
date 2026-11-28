using OpenWinter.Aurora.Resources;

namespace OpenWinter.Game.Progression;

/// <summary>Where a class row comes from, for the tag on the class cards.</summary>
public static partial class ProgressionRules
{
    /// <summary>Tag of the classes this fork adds (a working codename). Only this engine can have rows past 255.</summary>
    public const string ForkClassTag = "ZH";
    public const string PrcClassTag = "PRC8";
    /// <summary>classes.2da / racialtypes.2da column naming the source book (several: "a|b"). Empty or absent: no book tag.</summary>
    public const string BookColumn = "ForkBook";
    /// <summary>Tag of the old PRC 3.5 classes that PRC8 dropped and this fork brings back: rows from <see cref="ClassicFirstRow"/> on.</summary>
    public const string ClassicClassTag = "PRC Classic";
    public const int ClassicFirstRow = 517;
    /// <summary>Tag of the creature-type classes: monster hit dice, which PRC lets players take as racial levels.</summary>
    public const string MonsterClassTag = "怪物等级";
    const int PrcPlantRow = 164;

    /// <summary>
    /// Race card tag: the racialtypes.2da ForkSource column ("ZH" for the races this fork adds, which sit in blank rows
    /// and past 255), else "" for the original's seven player races, else "PRC8" in a module that carries PRC8.
    /// </summary>
    public static string RaceSource(World w, int race)
    {
        var own = w.Resources.TwoDA("racialtypes").Get(race, "ForkSource");
        if (own.Length > 0) return own;
        if (race is >= 0 and <= 6 || !w.Resources.Contains("prc_onenter", ResType.Ncs)) return "";
        return PrcClassTag;
    }

    // The original's creature-type rows (aberration to vermin; 20 is the commoner, an NPC class).
    static bool IsMonsterRow(int cls) => cls is >= 11 and <= 19 or >= 21 and <= 26;

    // The original game's own classes: the eleven base classes, the commoner, the prestige rows 27-37 and the Purple Dragon Knight.
    public static bool IsStockClassRow(int cls) => cls is >= 0 and <= 10 or 20 or >= 27 and <= 37 or 41;

    /// <summary>
    /// "PRC Classic" from row 517, "ZH" for rows 256-516; 怪物等级 for a creature-type class (PRC adds Plant); "PRC8" for another class the original
    /// doesn't have in a module that carries PRC8; else "".
    /// </summary>
    public static string ClassSource(World w, int cls)
    {
        if (cls >= ClassicFirstRow) return ClassicClassTag;
        if (cls >= 256) return ForkClassTag;
        if (IsMonsterRow(cls)) return MonsterClassTag;
        // prc_onenter is PRC8's own enter script: a module without it has no PRC classes, whatever else it adds.
        if (IsStockClassRow(cls) || !w.Resources.Contains("prc_onenter", ResType.Ncs)) return "";
        return cls == PrcPlantRow ? MonsterClassTag : PrcClassTag;
    }
}
