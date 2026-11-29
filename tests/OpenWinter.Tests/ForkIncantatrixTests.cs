using System.Numerics;
using System.Reflection;
using System.Text;
using OpenWinter.Aurora.Resources;
using OpenWinter.Game;
using OpenWinter.Game.Objects;
using OpenWinter.Game.Persistence;
using OpenWinter.Game.Rules;
using OpenWinter.Game.Spells;
using Xunit;

namespace OpenWinter.Tests;

/// <summary>The incantatrix: metamagic used on the fly, and the school she gives up.</summary>
public class ForkIncantatrixTests
{
    const int EmpowerFeat = 11, ExtendFeat = 12, MaximizeFeat = 25, QuickenFeat = 29, StillFeat = 37, CraftWand = 946;
    const int Empower = 1, Extend = 2, Maximize = 4, Quicken = 8, Still = 32;
    const int Fireball = 58, MageArmor = 102, Wizard = 10, Abjuration = 1, Conjuration = 2, FocusFeat = 27620;

    static (ModuleTransitionTests.Fixture F, Creature Pc, World W) Setup(params int[] feats)
    {
        var f = new ModuleTransitionTests.Fixture();
        var (session, _) = f.Join("Incant");
        var w = f.Server.World;
        var source = new MemorySource("incantatrix");
        void Table(string name, string text) => source.Set(ResKey.Of(name, ResType.TwoDA), Encoding.ASCII.GetBytes("2DA V2.0\n\n" + text));
        Table("fork_abiluses", "   Feat Base Ability\n0  27610 3 3\n");
        Table("fork_pickone", "   Class Level Feat School\n0  200 1 27620 2\n1  200 1 27621 4\n");
        Table("fork_banschool", "   Feat School NoCast\n0  27620 2 0\n");
        w.Resources.AddFirst(source);
        var pc = session.Creature!;
        pc.Feats.AddRange(feats);
        return (f, pc, w);
    }

    [DataFact]
    public void EachAbilityOffersTheMetamagicTheBookAllows()
    {
        var (fx, pc, w) = Setup(EmpowerFeat, ExtendFeat, QuickenFeat, StillFeat); using var _ = fx;
        int[] Of(int ability) => ForkIncantatrix.Choices(w, pc, ability).Select(m => m.Meta).ToArray();
        Assert.Equal([Empower, Extend, Quicken, Still], Of(ForkIncantatrix.FeatInstant1));
        Assert.Equal([Empower, Extend], Of(ForkIncantatrix.FeatCooperative));                // no Quicken or Still
        Assert.Equal([Empower, Extend, Quicken], Of(ForkIncantatrix.FeatSpellTrigger));      // no Still
        Assert.Equal([Extend], Of(ForkIncantatrix.FeatMetamagicEffect));                     // only what a spell in effect can take
        Assert.Equal(33, ForkIncantatrix.Dc(5));                                             // 18 + 3 x level, the page's wall of fire
        Assert.Equal(45, ForkIncantatrix.Dc(9));
    }

    [DataFact]
    public void ImprovedMetamagicTakesALevelOffEachButNeverTheLast()
    {
        var (fx, pc, w) = Setup(ForkIncantatrix.FeatImprovedMetamagic); using var _ = fx;
        Assert.Equal(2, ForkMetaMagic.TotalCost(w, pc, Maximize));
        Assert.Equal(1, ForkMetaMagic.TotalCost(w, pc, Extend));
        Assert.Equal(3, ForkMetaMagic.TotalCost(w, pc, Maximize | Empower));                 // each of them: 2 + 1
        Assert.Equal(3, ForkMetaMagic.TotalCost(w, null, Maximize));
        w.Module.Locals.Ints["OW_RULES_CLASSIC"] = 1;
        Assert.Equal(3, ForkMetaMagic.TotalCost(w, pc, Maximize));
    }

    [DataFact]
    public void UsesPerDayFollowIntelligence()
    {
        var (fx, pc, w) = Setup(); using var _ = fx;
        pc.Abilities[NwRules.AbilityInt] = 16;
        int mod = CreatureRules.AbilityModifier(w, pc, NwRules.AbilityInt);
        Assert.Equal(3 + mod, ForkIncantatrix.AbilityUses(w, pc, 27610, 3));
        Assert.Equal(7, ForkIncantatrix.AbilityUses(w, pc, 1234, 7));                         // a feat not in the table
    }

    [DataFact]
    public void InstantMetamagicWaitsUntilASpellCanTakeItWithinTheHighestSlot()
    {
        var (fx, pc, w) = Setup(MaximizeFeat); using var _ = fx;
        pc.Classes.Clear();
        pc.Classes.Add(new CreatureClass { Class = Wizard, Level = 7 });                     // slots up to level 4
        pc.Abilities[NwRules.AbilityInt] = 18;
        Assert.Equal(4, ForkIncantatrix.HighestSlotLevel(w, pc, Wizard));
        pc.Locals.Ints[ForkIncantatrix.InstantLocal] = Maximize;
        Assert.Equal(0, ForkIncantatrix.TakeInstant(w, pc, Fireball, Wizard, 3, 0));          // 3 + 3 is above 4: it waits
        Assert.Equal(Maximize, pc.Locals.Ints[ForkIncantatrix.InstantLocal]);
        Assert.Equal(0, ForkIncantatrix.TakeInstant(w, pc, Fireball, Wizard, 1, Maximize));   // already on the slot
        Assert.Equal(Maximize, ForkIncantatrix.TakeInstant(w, pc, Fireball, Wizard, 1, 0));
        Assert.False(pc.Locals.Ints.ContainsKey(ForkIncantatrix.InstantLocal));
    }

    [DataFact]
    public void SuddenMetamagicIsKeptWhenItCannotApplyAndAddsToTheSlotsOwn()
    {
        var (fx, pc, w) = Setup(); using var _ = fx;
        pc.Locals.Ints[ForkMetaMagic.SuddenLocal] = Maximize;
        Assert.Equal(0, ForkMetaMagic.TakeSudden(w, pc, MageArmor, 0));                       // nothing to maximize
        Assert.Equal(Maximize, pc.Locals.Ints[ForkMetaMagic.SuddenLocal]);
        Assert.Equal(Maximize, ForkMetaMagic.TakeSudden(w, pc, Fireball, Empower));           // on top of the slot's Empower
        Assert.False(pc.Locals.Ints.ContainsKey(ForkMetaMagic.SuddenLocal));
    }

    [DataFact]
    public void AWandTakesTheArmedMetamagicForExtraCharges()
    {
        var (fx, pc, w) = Setup(MaximizeFeat); using var _ = fx;
        var wand = new Item { BaseItem = 46, StackSize = 1, ResRef = "t", Tag = "t", Charges = 10 };
        pc.Locals.Ints[ForkIncantatrix.TriggerLocal] = Maximize;
        Assert.Equal((0, 0), ForkIncantatrix.TakeTrigger(w, pc, wand, Fireball, 1));          // can't make wands
        pc.Feats.Add(CraftWand);
        wand.Charges = 3;
        Assert.Equal((0, 0), ForkIncantatrix.TakeTrigger(w, pc, wand, Fireball, 1));          // 1 + 3 charges needed
        wand.Charges = 10;
        Assert.Equal((Maximize, 3), ForkIncantatrix.TakeTrigger(w, pc, wand, Fireball, 1));
        Assert.False(pc.Locals.Ints.ContainsKey(ForkIncantatrix.TriggerLocal));
    }

    [DataFact]
    public void TheSchoolToGiveUpIsOneOfTheGroupAndNotOneAlreadyGone()
    {
        var (fx, pc, w) = Setup(); using var _ = fx;
        pc.Classes.Clear();
        var wizard = new CreatureClass { Class = Wizard, Level = 5, School = 5 };
        pc.Classes.Add(wizard);
        Assert.Equal([27620, 27621], ForkIncantatrix.PickOne(w, 200, 1));
        Assert.Empty(ForkIncantatrix.PickOne(w, 200, 4));
        Assert.True(ForkIncantatrix.PickAllowed(w, pc, 200, 1, 27620));
        Assert.False(ForkIncantatrix.PickAllowed(w, pc, 200, 4, 27620));                      // only at its level
        Assert.True(ForkIncantatrix.PickAllowed(w, pc, 200, 4, EmpowerFeat));                 // other feats aren't touched
        wizard.Barred.Add(Conjuration);
        Assert.False(ForkIncantatrix.PickAllowed(w, pc, 200, 1, 27620));                      // already given up
        Assert.True(ForkIncantatrix.GaveUp(w, pc, Conjuration));
        Assert.False(ForkIncantatrix.GaveUp(w, pc, Abjuration));
        wizard.Barred.Clear(); wizard.School = 2;                                             // conjuration's fixed opposite is transmutation
        Assert.True(ForkIncantatrix.GaveUp(w, pc, 8));
        pc.Feats.Add(FocusFeat);
        Assert.True(ForkIncantatrix.GaveUp(w, pc, Conjuration));                              // by a class feat
    }

    [DataFact]
    public void MetamagicEffectExtendsASpellAlreadyRunning()
    {
        var (fx, pc, w) = Setup(ExtendFeat, ForkIncantatrix.FeatMetamagicEffect); using var _ = fx;
        var k = OpenWinter.Game.Scripting.EffectConstants.Of(w);
        pc.Skills = new int[64];
        pc.Skills[OpenWinter.Game.Skills.SkillIds.Spellcraft] = 90;
        var effect = new OpenWinter.Game.Scripting.Effect { Type = k["EFFECT_TYPE_AC_INCREASE"], SpellId = MageArmor, Creator = pc.Id };
        effect.Ints[0] = 0; effect.Ints[1] = 1;
        w.System<EffectSystem>().Apply(effect, k.Temporary, pc, 100f);
        var running = pc.Effects.Last(e => e.SpellId == MageArmor);
        float before = (float)(running.ExpiresAt - w.Time);
        Assert.True(ForkIncantatrix.Use(w, pc, ForkIncantatrix.FeatMetamagicEffect, ForkIncantatrix.SubMeta | Extend, pc.Id, pc.Location));
        var after = pc.Effects.Last(e => e.SpellId == MageArmor);
        Assert.True(after.ExpiresAt - w.Time > before * 1.9f, $"{before} -> {after.ExpiresAt - w.Time}");
    }

    [DataFact]
    public void SnatchSpellTakesOverAnothersSummonedCreature()
    {
        var (fx, pc, w) = Setup(ForkIncantatrix.FeatSnatchSpell); using var _ = fx;
        pc.Classes.Clear();
        pc.Classes.Add(new CreatureClass { Class = Wizard, Level = 40 });
        var enemy = w.Creatures.FromBlueprint("nw_goblina")!;
        var summon = w.Creatures.FromBlueprint("nw_goblina")!;
        w.AddToArea(enemy, pc.Area!, pc.Position + new Vector3(3, 0, 0), 0);
        w.AddToArea(summon, pc.Area!, pc.Position + new Vector3(2, 0, 0), 0);
        Assert.True(ForkIncantatrix.Use(w, pc, ForkIncantatrix.FeatSnatchSpell, 0, summon.Id, summon.Location));
        Assert.NotEqual(pc.Id, summon.Master);                                                 // it isn't a summoned creature yet
        summon.Master = enemy.Id;
        summon.AssociateType = OpenWinter.Game.Scripting.EffectConstants.Of(w)["ASSOCIATE_TYPE_SUMMONED"];
        ForkIncantatrix.Use(w, pc, ForkIncantatrix.FeatSnatchSpell, 0, summon.Id, summon.Location);
        Assert.Equal(pc.Id, summon.Master);                                                    // 40 caster levels against a goblin's one
    }
}
