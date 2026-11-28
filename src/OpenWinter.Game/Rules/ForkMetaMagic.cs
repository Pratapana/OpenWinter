using OpenWinter.Game.Objects;

namespace OpenWinter.Game.Rules;

/// <summary>
/// Metamagic the original game has no room for (a fork addition). The six original ones are METAMAGIC bits 1–32; a module adds
/// more with fork_metamagic.2da (Meta: the bit, 64 and up; Feat: the feat that lets a caster prepare it; Cost: how many spell
/// levels higher the slot is; Name) and cheaper slots for some casters with fork_metacut.2da (Feat, Meta, Cut: the
/// levels the feat takes off that metamagic's cost; a slot never costs less than one level more). The module local
/// OW_RULES_CLASSIC switches the cuts off. What a metamagic does when cast is the caster's business: the engine itself makes
/// <see cref="Persistent"/> spells last a day (see SpellSystem.PersistEffects); the others are read by spell scripts through
/// GetMetaMagicFeat.
/// </summary>
public static class ForkMetaMagic
{
    /// <summary>METAMAGIC_PERSISTENT: the spell lasts 24 hours. The slot is six levels higher.</summary>
    public const int Persistent = 64;
    public const float PersistentSeconds = 24 * 3600f;

    /// <summary>
    /// 3.5 rules metamagic. Enlarge: range doubled. Widen: area doubled. Heighten: the spell counts as a higher level (its slot level, up to 9),
    /// so its save DC is higher; its slot cost isn't fixed. These bits don't fit the byte a creature file stores a prepared spell's metamagic in,
    /// so the file keeps them as a word.
    /// </summary>
    public const int Enlarge = 128, Widen = 256, Heighten = 512;

    /// <summary>Metamagic whose slot level the caster picks (Heighten).</summary>
    public static bool Variable(int meta) => meta == Heighten;

    public static IEnumerable<(int Meta, int Feat, int Cost, string Name)> Extra(World w)
    {
        var t = w.Resources.TwoDA("fork_metamagic");
        for (int r = 0; r < t.RowCount; r++)
            if (t.GetInt(r, "Meta", 0) is > 32 and var meta && t.GetInt(r, "Feat", -1) is >= 0 and var feat)
                yield return (meta, feat, t.GetInt(r, "Cost", 1), t.Get(r, "Name"));
    }

    public static int Feat(World w, int meta) => Extra(w).FirstOrDefault(m => m.Meta == meta) is { Meta: > 0 } e ? e.Feat : -1;

    public static int Cost(World w, int meta) => Extra(w).FirstOrDefault(m => m.Meta == meta) is { Meta: > 0 } e ? e.Cost : 0;

    /// <summary>
    /// The metamagic a spell of this level gets for free (the Automatic Quicken, Silent and Still Spell feats): fork_autometa.2da
    /// (Feat, Meta, MaxLevel: spells up to this level get it without a higher slot; a better feat of the same metamagic replaces a lesser one).
    /// Off with OW_RULES_CLASSIC. Returns METAMAGIC bits.
    /// </summary>
    public static int AutoMeta(World w, Creature c, int spellLevel)
    {
        if (w.Module.Locals.Ints.GetValueOrDefault(Skills.SkillSystem.ClassicRulesVariable) != 0) return 0;
        var t = w.Resources.TwoDA("fork_autometa");
        int bits = 0;
        for (int r = 0; r < t.RowCount; r++)
            if (t.GetInt(r, "MaxLevel", -1) >= spellLevel && t.GetInt(r, "Feat", -1) is >= 0 and var feat && CreatureRules.HasFeat(w, c, feat, ignoreUses: true))
                bits |= t.GetInt(r, "Meta", 0);
        return bits;
    }

    /// <summary>Spell levels the creature's feats take off a metamagic's cost.</summary>
    public static int Cut(World w, Creature c, int meta)
    {
        if (meta == 0 || w.Module.Locals.Ints.GetValueOrDefault(Skills.SkillSystem.ClassicRulesVariable) != 0) return 0;
        var t = w.Resources.TwoDA("fork_metacut");
        int best = 0;
        for (int r = 0; r < t.RowCount; r++)
            if (t.GetInt(r, "Meta", 0) == meta && t.GetInt(r, "Feat", -1) is >= 0 and var feat && CreatureRules.HasFeat(w, c, feat, ignoreUses: true))
                best = Math.Max(best, t.GetInt(r, "Cut", 0));   // improved versions replace the lesser ones
        return best;
    }
}
