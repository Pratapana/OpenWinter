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

/// <summary>Invisible Blade: dagger sneak attack, unfettered defense, bleeding wound and the feint (fork_blade.2da names the dagger-type weapons).</summary>
public class InvisibleBladeTests
{
    const int Dagger = 22, Kukri = 42, Longsword = 1;

    static (ModuleTransitionTests.Fixture F, Creature Pc, World W, CreatureCombatRules Rules) Setup()
    {
        var f = new ModuleTransitionTests.Fixture();
        var (session, _) = f.Join("Blade");
        var w = f.Server.World;
        var source = new MemorySource("fork blade");
        source.Set(ResKey.Of("fork_blade", ResType.TwoDA), System.Text.Encoding.ASCII.GetBytes("2DA V2.0\r\n\r\n   BaseItem\r\n0  22\r\n1  42\r\n2  121\r\n"));
        w.Resources.AddFirst(source);
        var rules = (CreatureCombatRules)typeof(CombatSystem).GetProperty("Creature", BindingFlags.NonPublic | BindingFlags.Instance)!
            .GetValue(w.System<CombatSystem>())!;
        return (f, session.Creature!, w, rules);
    }

    static Item Weapon(World w, int baseItem)
    {
        var item = w.Items.FromTemplate(new GffStruct().SetInt("BaseItem", baseItem));
        w.Register(item);
        return item;
    }

    sealed class Mid : IDice { public int Roll(int sides) => (sides + 1) / 2; }

    [DataFact]
    public void DaggerSneakAttackAddsDiceOnlyWithADaggerTypeWeapon()
    {
        var (f, pc, w, rules) = Setup(); using var _ = f;
        var dagger = Weapon(w, Dagger); var sword = Weapon(w, Longsword);
        int basis = rules.SneakDice(pc, dagger).Sneak;
        pc.Feats.Add(ForkClassRules.FeatDaggerSneak1);
        Assert.Equal(basis + 1, rules.SneakDice(pc, dagger).Sneak);
        Assert.Equal(basis, rules.SneakDice(pc, sword).Sneak);          // not a dagger-type weapon
        pc.Feats.Add(ForkClassRules.FeatDaggerSneak2); pc.Feats.Add(ForkClassRules.FeatDaggerSneak3);
        Assert.Equal(basis + 3, rules.SneakDice(pc, dagger).Sneak);      // the highest rank counts, not all of them
    }

    [DataFact]
    public void UnfetteredDefenseAddsTheIntelligenceBonusOnlyUnarmouredWithDaggersInHand()
    {
        var (f, pc, w, _) = Setup(); using var _ = f;
        pc.Abilities[NwRules.AbilityInt] = 18;
        int plain = CreatureRules.ArmorClass(w, pc).Dex;
        pc.Feats.Add(ForkClassRules.FeatUnfettered);
        Assert.Equal(plain, CreatureRules.ArmorClass(w, pc).Dex);        // nothing in hand yet
        pc.Equipment[EquipSlot.RightHand] = Weapon(w, Dagger);
        int bonus = CreatureRules.AbilityModifier(w, pc, NwRules.AbilityInt);
        Assert.True(bonus > 0);
        Assert.Equal(plain + bonus, CreatureRules.ArmorClass(w, pc).Dex);
        pc.Equipment[EquipSlot.LeftHand] = Weapon(w, Kukri);             // two daggers still count
        Assert.Equal(plain + bonus, CreatureRules.ArmorClass(w, pc).Dex);
        pc.Equipment[EquipSlot.LeftHand] = Weapon(w, Longsword);         // another weapon: no
        Assert.Equal(plain, CreatureRules.ArmorClass(w, pc).Dex);
    }

    [DataFact]
    public void ABleedingWoundIsAnEffectThatRunsTheBleedScript()
    {
        var (f, pc, w, _) = Setup(); using var _ = f;
        var target = w.Creatures.FromBlueprint("nw_goblina")!;
        var dagger = Weapon(w, Dagger);
        Assert.False(ForkClassRules.BleedingChosen(w, pc, dagger));
        pc.Feats.Add(ForkClassRules.FeatBleeding);
        pc.Locals.Ints[ForkClassRules.BleedModeLocal] = 1;
        Assert.True(ForkClassRules.BleedingChosen(w, pc, dagger));
        Assert.False(ForkClassRules.BleedingChosen(w, pc, Weapon(w, Longsword)));
        ForkClassRules.StartBleeding(w, pc, target);
        ForkClassRules.StartBleeding(w, pc, target);                    // wounds add up
        Assert.Equal(2, target.Effects.Count(e => e.Tag == ForkClassRules.BleedTag));
        Assert.All(target.Effects.Where(e => e.Tag == ForkClassRules.BleedTag), e => Assert.Equal("zh_cl_il_bleed", e.Strings[3]));
    }

    [DataFact]
    public void AFeintDeniesTheTargetsDexterityBonusAgainstTheFeinterOnly()
    {
        var (f, pc, w, rules) = Setup(); using var _ = f;
        var target = w.Creatures.FromBlueprint("nw_goblina")!;
        var other = w.Creatures.FromBlueprint("nw_goblina")!;
        Assert.False(ForkClassRules.Feinted(pc, target));
        target.Locals.Objects[ForkClassRules.FeintByLocal] = pc.Id;
        Assert.True(ForkClassRules.Feinted(pc, target));
        Assert.False(ForkClassRules.Feinted(other, target));
    }

    [DataFact]
    public void AHealCheckOfFifteenStopsBleedingUnderTheTabletopRules()
    {
        var (f, pc, w, _) = Setup(); using var _ = f;
        var skills = w.System<OpenWinter.Game.Skills.SkillSystem>();
        pc.Skills[OpenWinter.Game.Skills.SkillIds.Heal] = 100;           // no check can fail
        var patient = w.Creatures.FromBlueprint("nw_goblina")!;
        patient.CurrentHitPoints = 1;
        ForkClassRules.StartBleeding(w, pc, patient);
        ForkClassRules.StartBleeding(w, pc, patient);
        Assert.Equal(2, patient.Effects.Count(e => e.Tag == ForkClassRules.BleedTag));
        w.Module.Locals.Ints["OW_RULES_CLASSIC"] = 1;                    // the original's Heal knows nothing of wounds
        skills.Heal(pc, patient, null);
        Assert.Equal(2, patient.Effects.Count(e => e.Tag == ForkClassRules.BleedTag));
        w.Module.Locals.Ints.Remove("OW_RULES_CLASSIC");
        patient.CurrentHitPoints = 1;
        skills.Heal(pc, patient, null);
        Assert.Empty(patient.Effects.Where(e => e.Tag == ForkClassRules.BleedTag));
    }

    sealed class Rolls(params int[] values) : IDice
    {
        int _i;
        public int Roll(int sides) => values[_i++ % values.Length];
    }

    [DataFact]
    public void ABearsGrabHoldsASmallerCreatureOnceAndNeedsTheGrabFormToBeOn()
    {
        var (f, pc, w, _) = Setup(); using var _ = f;
        var victim = w.Creatures.FromBlueprint("nw_goblina")!;
        pc.Size = 4; victim.Size = 2;
        w.AddToArea(victim, pc.Area!, pc.Position + new System.Numerics.Vector3(1, 0, 0), 0);
        Assert.False(ForkClassRules.TryGrab(w, pc, victim, new Rolls(20, 1)));    // not in a form that grabs
        pc.Locals.Ints[ForkClassRules.GrabLocal] = 1;
        Assert.False(ForkClassRules.TryGrab(w, pc, victim, new Rolls(1, 20)));    // the victim wins the opposed checks
        Assert.True(ForkClassRules.TryGrab(w, pc, victim, new Rolls(20, 1)));
        Assert.Same(pc, w.System<OpenWinter.Game.Rules.GrappleSystem>().HolderOf(victim));   // held in the shared grapple system
        Assert.False(ForkClassRules.TryGrab(w, pc, victim, new Rolls(20, 1)));   // already held
        var big = w.Creatures.FromBlueprint("nw_goblina")!; big.Size = 5;
        w.AddToArea(big, pc.Area!, pc.Position + new System.Numerics.Vector3(-1, 0, 0), 0);
        Assert.False(ForkClassRules.TryGrab(w, pc, big, new Rolls(20, 1)));       // not a smaller creature
    }
}
