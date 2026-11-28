using OpenWinter.Aurora.Formats;
using OpenWinter.Game.Objects;
using OpenWinter.Game.Rules;
using OpenWinter.Game.Scripting;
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

    // ------------------------------------------------------------------ Exotic Weapon Master
    // The stunts are feats a module adds (fixed numbers below). fork_exotic.2da says which base items are exotic weapons:
    // BaseItem, Light (1 = a light weapon), Double (1 = double weapon), Reach (1 = a long weapon).

    public const int FeatCloseQuarters = 27013, FeatDoubleWeaponDefense = 27014, FeatFlurryOfStrikes = 27017,
        FeatStunningBlow = 27020, FeatTwinExotic = 27022, FeatUncannyBlow = 27024, FeatExoticRangedDisarm = 27018, FeatExoticTrip = 27023;

    static int ExoticRow(World w, Item? item)
    {
        if (item == null) return -1;
        var t = w.Resources.TwoDA("fork_exotic");
        for (int i = 0; i < t.RowCount; i++)
            if (t.GetInt(i, "BaseItem", -1) == item.BaseItem) return i;
        return -1;
    }

    public static bool IsExotic(World w, Item? item) => ExoticRow(w, item) >= 0;

    static bool Flag(World w, Item? item, string column) => ExoticRow(w, item) is int i and >= 0 && w.Resources.TwoDA("fork_exotic").GetInt(i, column, 0) == 1;

    static bool Owns(World w, Creature c, int feat) => CreatureRules.HasFeat(w, c, feat, ignoreUses: true);

    /// <summary>Twin Exotic Weapon Fighting: the same light exotic weapon in each hand.</summary>
    public static bool TwinExotic(World w, Creature c, Item? main, Item? off) =>
        main != null && off != null && main.BaseItem == off.BaseItem && Flag(w, main, "Light") && Owns(w, c, FeatTwinExotic);

    /// <summary>Flurry of Strikes: a double exotic weapon (or a long one, the spiked chain) opens the flurry mode.</summary>
    public static bool StrikesFlurry(World w, Creature c, Item? main) =>
        main != null && (Flag(w, main, "Double") || Flag(w, main, "Reach")) && Owns(w, c, FeatFlurryOfStrikes);

    /// <summary>Uncanny Blow: a one-handed exotic melee weapon with the other hand empty is swung in both hands, for double the Strength bonus.</summary>
    public static bool UncannyBlow(World w, Creature c, Item? main, Item? off) =>
        main != null && off == null && IsExotic(w, main) && !Flag(w, main, "Double") && Owns(w, c, FeatUncannyBlow);

    /// <summary>Double Weapon Defense: +1 shield bonus to AC while a double exotic weapon is in hand.</summary>
    public static int DoubleWeaponDefense(World w, Creature c)
    {
        if (!c.Equipment.TryGetValue(EquipSlot.RightHand, out var main) || !Flag(w, main, "Double") || !Owns(w, c, FeatDoubleWeaponDefense)) return 0;
        return 1;
    }

    /// <summary>Trip Attack: knock a foe down with a melee exotic weapon; +2 on the attempt when the weapon is one that trips (the whip).</summary>
    public static bool CanTripWith(World w, Item? weapon) => weapon != null && IsExotic(w, weapon);

    public static int TripWeaponBonus(World w, Item? weapon) => Flag(w, weapon, "Trip") ? 2 : 0;

    /// <summary>Ranged Disarm: a ranged exotic weapon can disarm, and counts as a light weapon for the attempt.</summary>
    public static bool CanDisarmFrom(World w, Item? weapon) => weapon != null && IsExotic(w, weapon);

    // ------------------------------------------------------------------ Invisible Blade
    // fork_blade.2da (BaseItem): the dagger-type weapons the class's sneak attack, defense and feints work with.
    public const int FeatDaggerSneak1 = 27035, FeatDaggerSneak2 = 27036, FeatDaggerSneak3 = 27037, FeatUnfettered = 27038,
        FeatBleeding = 27039, FeatFeintMastery = 27041;
    public const string BleedModeLocal = "OW_BLEED", FeintByLocal = "OW_FEINT_BY", BleedTag = "ZH_Bleed";

    public static bool IsBlade(World w, Item? item)
    {
        if (item == null) return false;
        var t = w.Resources.TwoDA("fork_blade");
        for (int i = 0; i < t.RowCount; i++)
            if (t.GetInt(i, "BaseItem", -1) == item.BaseItem) return true;
        return false;
    }

    /// <summary>Dagger Sneak Attack: 1d6 / 2d6 / 3d6 more sneak damage, only with a dagger-type weapon; it adds to other sneak attack dice.</summary>
    public static int DaggerSneakDice(World w, Creature c, Item? weapon)
    {
        if (!IsBlade(w, weapon)) return 0;
        if (Owns(w, c, FeatDaggerSneak3)) return 3;
        if (Owns(w, c, FeatDaggerSneak2)) return 2;
        return Owns(w, c, FeatDaggerSneak1) ? 1 : 0;
    }

    /// <summary>Unfettered Defense: the Intelligence bonus (if any) as a bonus to AC, with no armour, no shield and only dagger-type weapons in hand.</summary>
    public static int UnfetteredDefense(World w, Creature c)
    {
        if (!Owns(w, c, FeatUnfettered) || CreatureRules.ArmourBaseAC(w, c) != 0) return 0;
        c.Equipment.TryGetValue(EquipSlot.RightHand, out var main);
        c.Equipment.TryGetValue(EquipSlot.LeftHand, out var off);
        if (!IsBlade(w, main) || off != null && !IsBlade(w, off)) return 0;
        return Math.Max(0, CreatureRules.AbilityModifier(w, c, NwRules.AbilityInt));
    }

    /// <summary>Bleeding Wound: the attacker has chosen to trade 1d6 sneak damage for a bleeding wound, and strikes with a dagger-type weapon.</summary>
    public static bool BleedingChosen(World w, Creature c, Item? weapon) =>
        c.Locals.Ints.GetValueOrDefault(BleedModeLocal) == 1 && Owns(w, c, FeatBleeding) && IsBlade(w, weapon);

    /// <summary>The wound itself: an effect that runs zh_cl_il_bleed every round (1 damage); several wounds add up.</summary>
    public static void StartBleeding(World w, Creature attacker, Creature target)
    {
        var k = EffectConstants.Of(w);
        var e = new Effect { Type = k.RunScript, SubType = k.Extraordinary, Creator = attacker.Id, Tag = BleedTag };
        e.Strings[3] = "zh_cl_il_bleed";
        e.Floats[0] = 6f;
        w.System<EffectSystem>().Apply(e, k.Permanent, target, 0);
    }

    /// <summary>Uncanny Feint: the target is denied its Dexterity bonus against this attacker's next attack.</summary>
    public static bool Feinted(Creature attacker, Creature target) => target.Locals.Objects.GetValueOrDefault(FeintByLocal) == attacker.Id;

    // ------------------------------------------------------------------ Elocater
    public const int FeatOpportunistic2 = 27029, FeatOpportunistic4 = 27030, FeatOpportunistic6 = 27031;

    /// <summary>
    /// Opportunistic Strike: +2 (+4, +6) insight to the first attack roll and its damage against a target another creature
    /// has hurt in melee since the start of the attacker's previous round.
    /// </summary>
    public static int OpportunisticBonus(World w, Creature c, Creature target, double since)
    {
        if (target.LastMeleeHitBy == c.Id || target.LastMeleeHitAt < since) return 0;
        if (Owns(w, c, FeatOpportunistic6)) return 6;
        if (Owns(w, c, FeatOpportunistic4)) return 4;
        return Owns(w, c, FeatOpportunistic2) ? 2 : 0;
    }

    // ------------------------------------------------------------------ Bear Warrior
    public const int FeatRagePlus = 27028, FeatScent = 4795, FeatBarbarianRage = 293;
    const float ScentFeet = 30f;

    /// <summary>Rage +1/Day: one more use of the barbarian rage (the rage feat and its ranks 326-331).</summary>
    public static int RageUsesBonus(World w, Creature c) => Owns(w, c, FeatRagePlus) ? 1 : 0;

    /// <summary>Scent: a creature with the ability notices any creature within 30 feet, hidden or not (PnP rules).</summary>
    public static bool ScentDetects(World w, Creature observer, float distanceMetres) =>
        distanceMetres <= ScentFeet * MetresPerFoot && Pnp(w) && Owns(w, observer, FeatScent);

    /// <summary>
    /// Stunning Fist is for bare hands in the tabletop rules; Stunning Blow lets a melee exotic weapon use it too. (The original
    /// lets any attack carry it, so the restriction is a tabletop-rules change that the classic switch turns off.)
    /// </summary>
    public static bool StunningFistAllowed(World w, Creature c, Item? weapon) =>
        !Pnp(w) || weapon == null || (IsExotic(w, weapon) && Owns(w, c, FeatStunningBlow));

    /// <summary>Close-Quarters Combat: shooting an exotic ranged weapon provokes no attack of opportunity.</summary>
    public static bool NoShotProvocation(World w, Creature shooter, Item? weapon) =>
        weapon != null && IsExotic(w, weapon) && Owns(w, shooter, FeatCloseQuarters);
}
