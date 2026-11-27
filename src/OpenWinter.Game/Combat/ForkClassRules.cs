using OpenWinter.Aurora.Formats;
using OpenWinter.Game.Objects;
using OpenWinter.Game.Rules;
using OpenWinter.Game.Skills;

namespace OpenWinter.Game.Combat;

/// <summary>
/// Tabletop class abilities the original rules can't express (a fork addition for restored prestige classes). All of
/// it is driven by data or feats a module adds, and the changes to original behaviour are off with
/// <see cref="SkillSystem.ClassicRulesVariable"/>.
/// </summary>
public static class ForkClassRules
{
    const float MetresPerFoot = 0.3048f;

    /// <summary>
    /// fork_foe.2da: Feat, Group, Race, Bonus, Skills (skills.2da labels, comma separated), Damage (1 = also weapon
    /// damage), RangedFeet (ranged damage only this close). Within a group only the best row counts (a feat series
    /// such as +2/+4/+6); different groups add up.
    /// </summary>
    static int FoeTotal(World w, Creature c, GameObject? target, Func<TwoDA, int, bool> wanted)
    {
        if (target is not Creature t) return 0;
        var table = w.Resources.TwoDA("fork_foe");
        if (table.RowCount == 0) return 0;
        Dictionary<string, int>? best = null;
        for (int i = 0; i < table.RowCount; i++)
        {
            int feat = table.GetInt(i, "Feat", -1), bonus = table.GetInt(i, "Bonus", 0);
            if (feat < 0 || bonus == 0 || !wanted(table, i) || !t.IsRace(table.GetInt(i, "Race", -1))
                || !CreatureRules.HasFeat(w, c, feat, ignoreUses: true)) continue;
            best ??= new();
            var group = table.Get(i, "Group");
            best[group] = Math.Max(bonus, best.GetValueOrDefault(group));
        }
        return best?.Values.Sum() ?? 0;
    }

    /// <summary>The bonus on a skill check made about or against this creature.</summary>
    public static int FoeSkillBonus(World w, Creature c, GameObject? target, int skill)
    {
        if (target is not Creature || skill < 0) return 0;
        string label = w.Resources.TwoDA("skills").Get(skill, "Label");
        return FoeTotal(w, c, target, (t, i) => t.Get(i, "Skills").Split(',').Contains(label, StringComparer.OrdinalIgnoreCase));
    }

    /// <summary>The weapon damage bonus against this creature; the caller has ruled out targets immune to criticals.</summary>
    public static int FoeDamageBonus(World w, Creature c, GameObject target, bool ranged, float distance) =>
        FoeTotal(w, c, target, (t, i) => t.GetInt(i, "Damage", 0) == 1
            && (!ranged || distance <= t.GetInt(i, "RangedFeet", 30) * MetresPerFoot));

    /// <summary>
    /// The classes whose class feat table has given this creature Uncanny Dodge by its level in them: how many, and
    /// their levels added up.
    /// </summary>
    public static (int Classes, int Levels) UncannyDodgeSources(World w, Creature c)
    {
        int count = 0, levels = 0;
        foreach (var cls in c.Classes.Select(x => x.Class).Distinct())
        {
            int level = CreatureRules.ClassLevel(c, cls);
            var t = CreatureRules.ClassTable(w, cls, "FeatsTable");
            for (int i = 0; i < t.RowCount; i++)
            {
                int feat = t.GetInt(i, "FeatIndex", -1), at = t.GetInt(i, "GrantedOnLevel", -1);
                if (at < 1 || at > level || !(feat == CombatK.FeatUncannyDodge1 || feat is >= CombatK.FeatUncannyDodge2 and <= CombatK.FeatUncannyDodge6)) continue;
                count++;
                levels += level;
                break;
            }
        }
        return (count, levels);
    }

    public static bool Pnp(World w) => w.System<SkillSystem>().PnpRules;
}
