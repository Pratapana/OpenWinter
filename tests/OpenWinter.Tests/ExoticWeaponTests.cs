using System.Reflection;
using OpenWinter.Aurora.Formats;
using OpenWinter.Aurora.Resources;
using OpenWinter.Game;
using OpenWinter.Game.Combat;
using OpenWinter.Game.Objects;
using OpenWinter.Game.Persistence;
using OpenWinter.Game.Rules;
using Xunit;

namespace OpenWinter.Tests;

/// <summary>Exotic Weapon Master stunts that change the combat rules (feats a module adds; fork_exotic.2da names the exotic weapons).</summary>
public class ExoticWeaponTests
{
    const int Kukri = 42, Katana = 41, TwoBladed = 12, Longsword = 1, Shuriken = 59, Whip = 111;
    const int Twin = 27022, Uncanny = 27024, DoubleDefense = 27014, Strikes = 27017, CloseQuarters = 27013;

    static (ModuleTransitionTests.Fixture F, Creature Pc, World W, CreatureCombatRules Rules) Setup()
    {
        var f = new ModuleTransitionTests.Fixture();
        var (session, _) = f.Join("Master");
        var w = f.Server.World;
        var source = new MemorySource("fork exotic");
        source.Set(ResKey.Of("fork_exotic", ResType.TwoDA), System.Text.Encoding.ASCII.GetBytes(
            "2DA V2.0\r\n\r\n   BaseItem Light Double Reach Trip\r\n0  42 1 0 0 0\r\n1  41 0 0 0 0\r\n2  12 0 1 0 0\r\n3  59 0 0 0 0\r\n4  111 0 0 0 1\r\n"));
        w.Resources.AddFirst(source);
        var rules = (CreatureCombatRules)typeof(CombatSystem).GetProperty("Creature", BindingFlags.NonPublic | BindingFlags.Instance)!
            .GetValue(w.System<CombatSystem>())!;
        return (f, session.Creature!, w, rules);
    }

    sealed class Mid : IDice { public int Roll(int sides) => (sides + 1) / 2; }

    static AttackContext Ctx(World w, Creature pc, Item? weapon, bool off) =>
        new() { World = w, Attacker = pc, Target = pc, Dice = new Mid(), Weapon = weapon, OffHand = off };

    static Item Weapon(World w, int baseItem)
    {
        var item = w.Items.FromTemplate(new GffStruct().SetInt("BaseItem", baseItem));
        w.Register(item);
        return item;
    }

    [DataFact]
    public void TwinExoticFightingCountsAsTwoWeaponFightingAndSetsBothHandsToMinusOne()
    {
        var (f, pc, w, rules) = Setup(); using var _ = f;
        pc.Equipment[EquipSlot.RightHand] = Weapon(w, Kukri);
        pc.Equipment[EquipSlot.LeftHand] = Weapon(w, Kukri);
        int Mod(bool off) => rules.TwoWeaponModifier(Ctx(w, pc, null, off));
        int plainMain = Mod(false), plainOff = Mod(true);
        pc.Feats.Add(Twin);
        Assert.Equal(plainMain + 2, Mod(false));                         // it counts as Two-Weapon Fighting
        Assert.Equal(plainOff + 2, Mod(true));
        pc.Feats.Add(CombatK.FeatTwoWeaponFighting);                     // already has it: both hands at -1
        Assert.Equal(-1, Mod(false));
        Assert.Equal(-1, Mod(true));
        pc.Equipment[EquipSlot.LeftHand] = Weapon(w, Katana);            // different weapons: no longer twin
        Assert.NotEqual(-1, Mod(true));
    }

    [DataFact]
    public void UncannyBlowDoublesTheStrengthBonusOfAOneHandedExoticWeaponHeldInBothHands()
    {
        var (f, pc, w, rules) = Setup(); using var _ = f;
        pc.Abilities[NwRules.AbilityStr] = 18;                           // +4
        var katana = Weapon(w, Katana);
        pc.Equipment[EquipSlot.RightHand] = katana;
        int Str() => rules.StrengthDamage(Ctx(w, pc, katana, false), rules.Stats(katana));
        Assert.Equal(4, Str());
        pc.Feats.Add(Uncanny);
        Assert.Equal(8, Str());
        pc.Equipment[EquipSlot.LeftHand] = Weapon(w, Kukri);             // the other hand is busy
        Assert.Equal(4, Str());
        pc.Equipment.Remove(EquipSlot.LeftHand);
        var longsword = Weapon(w, Longsword);                            // not an exotic weapon
        pc.Equipment[EquipSlot.RightHand] = longsword;
        Assert.Equal(4, rules.StrengthDamage(Ctx(w, pc, longsword, false), rules.Stats(longsword)));
    }

    [DataFact]
    public void DoubleWeaponDefenseGivesAShieldBonusOnlyWithADoubleExoticWeapon()
    {
        var (f, pc, w, _) = Setup(); using var _ = f;
        pc.Equipment[EquipSlot.RightHand] = Weapon(w, TwoBladed);
        Assert.Equal(0, CreatureRules.ArmorClass(w, pc).Shield);
        pc.Feats.Add(DoubleDefense);
        Assert.Equal(1, CreatureRules.ArmorClass(w, pc).Shield);
        pc.Equipment[EquipSlot.RightHand] = Weapon(w, Katana);
        Assert.Equal(0, CreatureRules.ArmorClass(w, pc).Shield);
    }

    [DataFact]
    public void FlurryOfStrikesOpensTheFlurryModeForADoubleExoticWeapon()
    {
        var (f, pc, w, rules) = Setup(); using var _ = f;
        var staff = Weapon(w, TwoBladed);
        pc.ActionModes.Add(CombatK.ModeFlurry);
        Assert.False(rules.FlurryActive(pc, staff));
        pc.Feats.Add(Strikes);
        Assert.True(rules.FlurryActive(pc, staff));
        Assert.False(rules.FlurryActive(pc, Weapon(w, Katana)));         // not a double weapon
    }

    [DataFact]
    public void CloseQuartersCombatLetsAnExoticRangedWeaponShootWithoutProvoking()
    {
        var (f, pc, w, _) = Setup(); using var _ = f;
        var shuriken = Weapon(w, Shuriken);
        Assert.False(ForkClassRules.NoShotProvocation(w, pc, shuriken));
        pc.Feats.Add(CloseQuarters);
        Assert.True(ForkClassRules.NoShotProvocation(w, pc, shuriken));
        Assert.False(ForkClassRules.NoShotProvocation(w, pc, Weapon(w, Longsword)));
    }

    [DataFact]
    public void TripAttackNeedsAMeleeExoticWeaponAndTheWhipAddsTwo()
    {
        var (f, pc, w, rules) = Setup(); using var _ = f;
        Assert.True(ForkClassRules.CanTripWith(w, Weapon(w, Katana)));
        Assert.False(ForkClassRules.CanTripWith(w, Weapon(w, Longsword)));
        var whip = Weapon(w, Whip);
        int Mod(Item weapon, int feat) => rules.SpecialAttackModifier(new AttackContext
            { World = w, Attacker = pc, Target = pc, Dice = new Mid(), Weapon = weapon, SpecialAttack = CombatK.SpecialKnockdown, SpecialFeat = feat });
        int plain = Mod(Weapon(w, Katana), ForkClassRules.FeatExoticTrip);
        Assert.Equal(plain + 2, Mod(whip, ForkClassRules.FeatExoticTrip));
        Assert.Equal(plain, Mod(whip, CombatK.FeatKnockdown));           // the +2 belongs to the stunt, not to Knockdown
    }

    [DataFact]
    public void RangedDisarmNeedsAnExoticWeaponAndCountsItAsLight()
    {
        var (f, pc, w, rules) = Setup(); using var _ = f;
        Assert.True(ForkClassRules.CanDisarmFrom(w, Weapon(w, Shuriken)));
        Assert.False(ForkClassRules.CanDisarmFrom(w, Weapon(w, Longsword)));
        var victim = w.Creatures.FromBlueprint("nw_goblina")!;
        victim.Equipment[EquipSlot.RightHand] = Weapon(w, Longsword);
        int Mod(Item weapon, int feat) => rules.SpecialAttackModifier(new AttackContext
            { World = w, Attacker = pc, Target = victim, Dice = new Mid(), Weapon = weapon, SpecialAttack = CombatK.SpecialDisarm, SpecialFeat = feat });
        var shuriken = Weapon(w, Shuriken);
        Assert.True(Mod(shuriken, ForkClassRules.FeatExoticRangedDisarm) <= Mod(shuriken, CombatK.FeatDisarm));
    }

    [DataFact]
    public void StunningFistIsForBareHandsInTheTabletopRulesAndStunningBlowAddsExoticMeleeWeapons()
    {
        var (f, pc, w, _) = Setup(); using var _ = f;
        var apply = typeof(CombatSystem).GetMethod("ApplyPendingFeat", BindingFlags.NonPublic | BindingFlags.Instance)!;
        var combat = w.System<CombatSystem>();
        int Used(Item? weapon)
        {
            var a = Ctx(w, pc, weapon, false);
            apply.Invoke(combat, new object[] { a, CombatK.FeatStunningFist, 0 });
            return a.SpecialFeat;
        }
        var sword = Weapon(w, Longsword); var katana = Weapon(w, Katana);
        Assert.Equal(CombatK.FeatStunningFist, Used(null));              // bare hands
        Assert.Equal(-1, Used(sword));                                   // not with a sword
        Assert.Equal(-1, Used(katana));                                  // nor with an exotic weapon, without the stunt
        pc.Feats.Add(ForkClassRules.FeatStunningBlow);
        Assert.Equal(CombatK.FeatStunningFist, Used(katana));            // Stunning Blow
        Assert.Equal(-1, Used(sword));                                   // still not an ordinary weapon
        w.Module.Locals.Ints["OW_RULES_CLASSIC"] = 1;                    // the original lets any attack carry it
        Assert.Equal(CombatK.FeatStunningFist, Used(sword));
    }

    sealed class Fixed(params int[] values) : IDice
    {
        int _i;
        public int Roll(int sides) => values[_i++ % values.Length];
    }

    [DataFact]
    public void AFailedTripCanBeTurnedOnTheTripperUnderTheTabletopRulesOnly()
    {
        var (f, pc, w, _) = Setup(); using var _ = f;
        var target = w.Creatures.FromBlueprint("nw_goblina")!;
        pc.Size = 3; target.Size = 3;
        Assert.True(ForkClassRules.CounterTrips(w, pc, target, new Fixed(20, 1)));    // the target rolls 20, the tripper 1
        Assert.False(ForkClassRules.CounterTrips(w, pc, target, new Fixed(1, 20)));
        pc.Size = 5; target.Size = 3;
        Assert.False(ForkClassRules.CounterTrips(w, pc, target, new Fixed(20, 1)));   // not against a much larger tripper
        pc.Size = 3;
        w.Module.Locals.Ints["OW_RULES_CLASSIC"] = 1;
        Assert.False(ForkClassRules.CounterTrips(w, pc, target, new Fixed(20, 1)));   // classic: no counter-trip
    }

    [DataFact]
    public void CommonFeatsAreAddedToCreaturesWithClassLevelsAndShakenCostsTwoOnOpposedChecks()
    {
        var (f, pc, w, _) = Setup(); using var _ = f;
        var source = new MemorySource("fork commonfeat");
        source.Set(ResKey.Of("fork_commonfeat", ResType.TwoDA), System.Text.Encoding.ASCII.GetBytes("2DA V2.0\r\n\r\n   Feat\r\n0  27074\r\n"));
        w.Resources.AddFirst(source);
        var made = w.Creatures.FromTemplate(new GffStruct().SetString("Tag", "m").SetList("ClassList", [new GffStruct().SetInt("Class", 4).SetShort("ClassLevel", 1)]));
        Assert.Contains(27074, made.Feats);
        var plain = w.Creatures.FromTemplate(new GffStruct().SetString("Tag", "p"));
        Assert.DoesNotContain(27074, plain.Feats);                          // no class levels, no feat
        Assert.Equal(0, ForkClassRules.AbilityCheckPenalty(pc));
        var shaken = new OpenWinter.Game.Scripting.Effect { Type = 1, Tag = ForkClassRules.ShakenTag };
        pc.Effects.Add(shaken);
        Assert.Equal(-2, ForkClassRules.AbilityCheckPenalty(pc));
        Assert.False(ForkClassRules.DropsWeaponToAvoidFall(pc));            // nothing to drop and no choice made
        pc.Locals.Ints[ForkClassRules.TripDropLocal] = 1;
        Assert.False(ForkClassRules.DropsWeaponToAvoidFall(pc));            // chosen, but empty-handed
        var sword = new Item { BaseItem = 1, StackSize = 1, ResRef = "t", Tag = "t" };
        w.Register(sword); pc.Equipment[EquipSlot.RightHand] = sword; sword.Possessor = pc.Id;
        Assert.True(ForkClassRules.DropsWeaponToAvoidFall(pc));
    }

    [DataFact]
    public void ADoubleWeaponsOtherEndHasItsOwnEnhancement()
    {
        var (f, pc, w, _) = Setup(); using var _ = f;
        var staff = Weapon(w, TwoBladed);
        Assert.Null(ForkClassRules.OtherEndEnhancement(w, pc, staff, true, false));          // no OW_END2: both ends alike, as in the original
        staff.Locals.Ints[ForkClassRules.SecondEndLocal] = 3;                                  // the other end is +2
        Assert.Equal(2, ForkClassRules.OtherEndEnhancement(w, pc, staff, true, false));      // the off-hand attack strikes with it
        Assert.Null(ForkClassRules.OtherEndEnhancement(w, pc, staff, false, false));         // the main attack uses the first end
        Assert.Null(ForkClassRules.OtherEndEnhancement(w, pc, staff, false, true));          // an extra attack too, until the choice is made
        pc.Locals.Ints[ForkClassRules.EndLocal] = 1;
        Assert.Equal(2, ForkClassRules.OtherEndEnhancement(w, pc, staff, false, true));      // chosen: the extra attack uses the other end
        var sword = Weapon(w, Longsword);
        sword.Locals.Ints[ForkClassRules.SecondEndLocal] = 3;
        Assert.Null(ForkClassRules.OtherEndEnhancement(w, pc, sword, true, false));          // not a double weapon
        w.Module.Locals.Ints["OW_RULES_CLASSIC"] = 1;
        Assert.Null(ForkClassRules.OtherEndEnhancement(w, pc, staff, true, false));          // classic: one enhancement for the item
    }

    [DataFact]
    public void ADoubleWeaponsOtherEndHasItsOwnAttackAndDamageBonuses()
    {
        var (fx, pc, w, rules) = Setup(); using var _ = fx;
        const int Fire = 10, Acid = 6, OneD6 = 7, Two = 2;                                  // IP_CONST_DAMAGETYPE_* / DAMAGEBONUS_*
        var staff = Weapon(w, TwoBladed);
        staff.Properties.Clear();
        staff.Properties.Add(new OpenWinter.Game.Scripting.ItemProperty { Type = CombatK.IpEnhancement, CostTableValue = 4 });
        staff.Properties.Add(new OpenWinter.Game.Scripting.ItemProperty { Type = CombatK.IpDamageBonus, SubType = Acid, CostTable = 4, CostTableValue = Two });
        pc.Equipment[EquipSlot.RightHand] = staff;
        var main = Ctx(w, pc, staff, false);
        var off = Ctx(w, pc, staff, true);
        int acid = Assert.Single(rules.ItemDamageBonuses(staff, main, 1)).Key;
        Assert.Equal(4, rules.WeaponAttackBonus(off));                                      // no OW_END2: both ends alike
        Assert.Equal(acid, Assert.Single(rules.ItemDamageBonuses(staff, off, 1)).Key);

        staff.Locals.Ints[ForkClassRules.SecondEndLocal] = 2;                               // the other end is +1, nothing else
        Assert.Equal(4, rules.WeaponAttackBonus(main));
        Assert.Equal(1, rules.WeaponAttackBonus(off));                                      // the attack roll uses that end too
        Assert.Equal(1, rules.Enhancement(off));
        Assert.Empty(rules.ItemDamageBonuses(staff, off, 1));                               // the first end's acid stays there
        Assert.Equal(2, Assert.Single(rules.ItemDamageBonuses(staff, main, 1)).Value);

        staff.Locals.Strings[ForkClassRules.SecondEndBonusLocal] = $"{Fire}:{OneD6}, junk, 5:";
        staff.Locals.Ints[ForkClassRules.SecondEndAttackLocal] = 3;
        var fire = Assert.Single(rules.ItemDamageBonuses(staff, off, 1));
        Assert.NotEqual(acid, fire.Key);
        Assert.Equal(3, fire.Value);                                                        // 1d6 on the middle die
        Assert.Equal(3, rules.WeaponAttackBonus(off));                                      // the better of +1 and attack +3
        Assert.Equal(1, rules.Enhancement(off));                                            // an attack bonus is not enhancement

        w.Module.Locals.Ints["OW_RULES_CLASSIC"] = 1;
        Assert.Equal(4, rules.WeaponAttackBonus(off));
        Assert.Equal(acid, Assert.Single(rules.ItemDamageBonuses(staff, off, 1)).Key);
    }
}
