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

    /// <summary>
    /// Heighten Spell raises a spell by a number of levels the caster picks (1–9), so its metamagic value carries that number above bit 10:
    /// <see cref="HeightenMeta"/>(3) is Heighten Spell +3. Everything that works out a slot level from the metamagic then needs no special case.
    /// </summary>
    public const int HeightenShift = 10;

    /// <summary>
    /// Complete Arcane metamagic (bits above the 3.5 core ones). Chain: the spell arcs to more targets. Twin: it takes effect twice. Repeat: it goes off
    /// again next round. Split Ray: a ray spell fires one more ray. Delay: it takes effect 1–5 rounds later (the number sits above bit 18, see
    /// <see cref="DelayBy"/>). EnergySub: a damage spell deals another kind of energy (acid, cold, electricity, fire or sonic: the type sits above bit 22,
    /// see <see cref="EnergyOf"/>).
    /// </summary>
    public const int Chain = 1 << 14, Twin = 1 << 15, Repeat = 1 << 16, SplitRay = 1 << 17, Delay = 1 << 18, EnergySub = 1 << 22;
    public const int DelayShift = 19, EnergyShift = 23;
    /// <summary>The bits that carry a number or a choice instead of saying which metamagic it is.</summary>
    const int ArgMask = (0xF << HeightenShift) | (7 << DelayShift) | (7 << EnergyShift);

    public static int Base(int meta) => meta & ~ArgMask;
    public static int DelayMeta(int rounds) => Delay | (rounds << DelayShift);
    public static int DelayBy(int meta) => Base(meta) == Delay ? (meta >> DelayShift) & 7 : 0;
    public static int EnergyMeta(int type) => EnergySub | (type << EnergyShift);
    /// <summary>1 acid, 2 cold, 3 electricity, 4 fire, 5 sonic (0 when it isn't Energy Substitution).</summary>
    public static int EnergyOf(int meta) => Base(meta) == EnergySub ? (meta >> EnergyShift) & 7 : 0;
    static readonly int[] EnergyDamage = { 0, 32, 64, 128, 256, 512 };   // DAMAGE_TYPE_ACID, COLD, ELECTRICAL, FIRE, SONIC
    public static int EnergyDamageType(int energy) => EnergyDamage[energy];
    public static bool IsEnergyDamage(int damageType) => Array.IndexOf(EnergyDamage, damageType, 1) >= 1;
    /// <summary>The metamagic that changes what a cast does beyond a slot level (the engine runs the impact in its own way).</summary>
    public static bool IsStaged(int meta) => Base(meta) is Chain or Twin or Repeat or SplitRay or Delay or EnergySub;
    public static bool IsHeighten(int meta) => Base(meta) == Heighten;
    public static int HeightenBy(int meta) => IsHeighten(meta) ? (meta >> HeightenShift) & 15 : 0;
    public static int HeightenMeta(int levels) => Heighten | (levels << HeightenShift);

    /// <summary>The size of a visual effect put on the ground while a Widen Spell's impact script runs: twice as big (0 stands for the default size).</summary>
    public static float VisualScale(World w, float scale) =>
        w.System<Spells.SpellSystem>().ImpactMeta == Widen ? (scale > 0 ? scale : 1f) * 2f : scale;

    /// <summary>The module local OW_RULES_CLASSIC (1): the original game's metamagic only.</summary>
    public static bool Classic(World w) => w.Module.Locals.Ints.GetValueOrDefault(Skills.SkillSystem.ClassicRulesVariable) != 0;

    public static IEnumerable<(int Meta, int Feat, int Cost, string Name)> Extra(World w)
    {
        if (Classic(w)) yield break;
        var t = w.Resources.TwoDA("fork_metamagic");
        for (int r = 0; r < t.RowCount; r++)
            if (t.GetInt(r, "Meta", 0) is > 32 and var meta && t.GetInt(r, "Feat", -1) is >= 0 and var feat)
                yield return (meta, feat, t.GetInt(r, "Cost", 1), t.Get(r, "Name"));
    }

    public static int Feat(World w, int meta) =>
        (Extra(w).FirstOrDefault(m => m.Meta == meta) is { Meta: > 0 } x ? x : Extra(w).FirstOrDefault(m => m.Meta == Base(meta))) is { Meta: > 0 } e ? e.Feat : -1;

    public static int Cost(World w, int meta) => IsHeighten(meta) ? (Classic(w) ? 0 : HeightenBy(meta))
        : (Extra(w).FirstOrDefault(m => m.Meta == meta) is { Meta: > 0 } x ? x : Extra(w).FirstOrDefault(m => m.Meta == Base(meta))) is { Meta: > 0 } e ? e.Cost : 0;

    /// <summary>The metamagic a feat lets a caster prepare, as the spellbook lists it (Heighten Spell once for each number of levels, Delay Spell for each number of rounds); the name is what follows the feat's own name.</summary>
    public static IEnumerable<(int Meta, int Feat, string Name)> Listed(World w)
    {
        foreach (var m in Extra(w))
            if (m.Meta == Heighten)
                for (int n = 1; n <= 9; n++) yield return (HeightenMeta(n), m.Feat, $" +{n}");
            else if (m.Meta == Delay)
                for (int n = 1; n <= 5; n++) yield return (DelayMeta(n), m.Feat, $" {n}轮");
            else yield return (m.Meta, m.Feat, "");
    }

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

    /// <summary>The creature local the Sudden Empower and Sudden Maximize abilities set: the metamagic the next spell cast from a slot gets for free.</summary>
    public const string SuddenLocal = "OW_SUDDEN_META";

    /// <summary>
    /// Takes the pending Sudden metamagic (Empower or Maximize) for this cast: only when the slot's spell has no metamagic of its own and the spell
    /// can take it. The pending choice is used up either way.
    /// </summary>
    public static int TakeSudden(World w, Creature c, int spell, int slotMeta)
    {
        if (!c.Locals.Ints.TryGetValue(SuddenLocal, out int meta) || meta == 0) return 0;
        c.Locals.Ints.Remove(SuddenLocal);
        if (Classic(w) || slotMeta != 0 || (Spells.SpellTable.MetaMagicMask(w, spell) & meta) != meta) return 0;
        return meta;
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
