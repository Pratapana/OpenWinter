using OpenWinter.Aurora.Resources;

namespace OpenWinter.Game.Progression;

/// <summary>Where a class row comes from, for the tag on the class cards.</summary>
public static partial class ProgressionRules
{
    /// <summary>Tag of the classes this fork adds (a working codename). Only this engine can have rows past 255.</summary>
    public const string ForkClassTag = "ZH";
    public const string PrcClassTag = "PRC8";

    // The original game's own player classes: the eleven base classes, the prestige rows 27-37 and the Purple Dragon Knight.
    static bool IsStockClassRow(int cls) => cls is >= 0 and <= 10 or >= 27 and <= 37 or 41;

    /// <summary>"ZH" past row 255; "PRC8" for a class the original doesn't have in a module that carries PRC8; else "".</summary>
    public static string ClassSource(World w, int cls)
    {
        if (cls >= 256) return ForkClassTag;
        // prc_onenter is PRC8's own enter script: a module without it has no PRC classes, whatever else it adds.
        return !IsStockClassRow(cls) && w.Resources.Contains("prc_onenter", ResType.Ncs) ? PrcClassTag : "";
    }
}
