using OpenWinter.Game.Objects;
using OpenWinter.Game.Spells;

namespace OpenWinter.Game.Rules;

/// <summary>
/// Schools of magic a prestige class prohibits (a fork addition), from fork_banschool.2da: Feat, School
/// (SPELL_SCHOOL_*), NoCast. A creature with the feat can learn no new arcane spells of that school. What it already
/// knows it can still prepare and cast, unless the class's own rules forbid that too (NoCast = 1). Under the classic
/// switch such a school can't be cast either. The wizard specialist's opposed school, chosen with the first wizard
/// level, is separate: its spells are never learned at all.
/// </summary>
public static class ForkSchools
{
    static bool Banned(World w, Creature c, int cls, int spell, bool casting)
    {
        var table = w.Resources.TwoDA("fork_banschool");
        if (table.RowCount == 0 || cls < 0 || w.Resources.TwoDA("classes").GetInt(cls, "Arcane") == 0) return false;
        int school = SpellTable.School(w, spell);
        if (school <= 0) return false;
        for (int i = 0; i < table.RowCount; i++)
        {
            if (table.GetInt(i, "School", -1) != school) continue;
            if (casting && table.GetInt(i, "NoCast", 0) != 1 && Combat.ForkClassRules.Pnp(w)) continue;
            if (table.GetInt(i, "Feat", -1) is >= 0 and var feat && CreatureRules.HasFeat(w, c, feat, ignoreUses: true)) return true;
        }
        return false;
    }

    /// <summary>Whether the creature may add the spell to what its arcane class knows.</summary>
    public static bool MayLearn(World w, Creature c, int cls, int spell) => !Banned(w, c, cls, spell, casting: false);

    /// <summary>Whether the creature may cast a spell it already knows from that class.</summary>
    public static bool MayCast(World w, Creature c, int cls, int spell) => !Banned(w, c, cls, spell, casting: true);
}
