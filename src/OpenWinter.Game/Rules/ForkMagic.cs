using System.Globalization;
using OpenWinter.Game.Objects;

namespace OpenWinter.Game.Rules;

/// <summary>
/// Caster level and saving throw modifiers by spell descriptor, subschool or school (a fork addition), from the
/// module's fork_magic.2da; descriptors and subschools are the ones the module lists in prc_spells.2da (PRC8).
/// A module without the table is unaffected, and the module local <c>OW_RULES_CLASSIC</c> switches it off.
///
/// Columns: Race (RACIAL_TYPE_*), Feat, Local (a creature local that must be set), Kind (CL or SAVE),
/// Descriptor and Subschool (hex bit masks), School (spells.2da letter), Bonus. **** means "any"; a row must name who
/// it is for (Race, Feat or Local) and may narrow the spells (School, else Descriptor, else Subschool). Matching rows
/// add up.
/// </summary>
public static partial class CreatureRules
{
    /// <summary>The local PRC8's PRCGetCasterLevel adds to every caster level it works out.</summary>
    public const string CasterLevelAdjustment = "PRC_CASTERLEVEL_ADJUSTMENT";

    public const string MagicCasterLevel = "CL", MagicSave = "SAVE";

    public static int ForkMagicBonus(World w, Creature c, string kind, int spell)
    {
        if (spell < 0 || w.Module.Locals.Ints.GetValueOrDefault(Skills.SkillSystem.ClassicRulesVariable) != 0) return 0;
        var t = w.Resources.TwoDA("fork_magic");
        int total = 0;
        for (int r = 0; r < t.RowCount; r++)
        {
            if (!t.Get(r, "Kind").Equals(kind, StringComparison.OrdinalIgnoreCase)) continue;
            int race = t.GetInt(r, "Race", -1), feat = t.GetInt(r, "Feat", -1);
            string local = t.Get(r, "Local");
            if (race < 0 && feat < 0 && local.Length == 0) continue;
            if (race >= 0 && c.Race != race) continue;
            if (feat >= 0 && !HasFeat(w, c, feat, ignoreUses: true)) continue;
            if (local.Length > 0 && c.Locals.Ints.GetValueOrDefault(local) == 0) continue;
            if (SpellMatches(w, kind == MagicCasterLevel ? c : null, t, r, spell)) total += t.GetInt(r, "Bonus", 0);
        }
        return total;
    }

    static bool SpellMatches(World w, Creature? caster, Aurora.Formats.TwoDA t, int row, int spell)
    {
        string school = t.Get(row, "School");
        if (school.Length > 0) return w.Resources.TwoDA("spells").Get(spell, "School").Equals(school, StringComparison.OrdinalIgnoreCase);
        var spells = w.Resources.TwoDA("prc_spells");
        int descriptor = Hex(t.Get(row, "Descriptor"));
        if (descriptor != 0)
        {
            // A script may name the descriptors of what it is casting itself (PRC8's SetDescriptor).
            int has = caster?.Locals.Ints.GetValueOrDefault("PRC_Descriptor") ?? 0;
            if (has == 0 && spell < spells.RowCount) has = Hex(spells.Get(spell, "Descriptor"));
            return (has & descriptor) != 0;
        }
        int subschool = Hex(t.Get(row, "Subschool"));
        if (subschool != 0) return spell < spells.RowCount && (Hex(spells.Get(spell, "Subschool")) & subschool) != 0;
        return true; // no spell column filled in: every spell
    }

    static int Hex(string value)
    {
        var s = value.AsSpan().Trim();
        if (s.StartsWith("0x", StringComparison.OrdinalIgnoreCase)) s = s[2..];
        return int.TryParse(s, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int n) ? n : 0;
    }
}
