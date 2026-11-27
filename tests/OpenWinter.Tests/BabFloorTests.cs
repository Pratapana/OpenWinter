using OpenWinter.Game;
using OpenWinter.Game.Objects;
using OpenWinter.Game.Rules;
using Xunit;

namespace OpenWinter.Tests;

/// <summary>The local OW_BAB_FLOOR lifts a creature's base attack bonus (and the attacks per round that follow it), never lowers it.</summary>
public class BabFloorTests
{
    [DataFact]
    public void TheFloorRaisesBaseAttackBonusAndAttacksButNeverLowersThem()
    {
        using var f = new ModuleTransitionTests.Fixture();
        var (session, _) = f.Join("Chanter");
        var w = f.Server.World;
        var pc = session.Creature!;
        pc.Classes.Clear(); pc.Classes.Add(new CreatureClass { Class = 4, Level = 4 });       // fighter 4: +4, one attack
        Assert.Equal(4, CreatureRules.BaseAttackBonus(w, pc));
        Assert.Equal(1, CreatureRules.AttacksPerRound(w, pc));
        pc.Locals.Ints[CreatureRules.BabFloorLocal] = 11;
        Assert.Equal(11, CreatureRules.BaseAttackBonus(w, pc));
        Assert.Equal(3, CreatureRules.AttacksPerRound(w, pc));                                // 11 gives three attacks
        pc.Locals.Ints[CreatureRules.BabFloorLocal] = 2;                                      // a lower floor changes nothing
        Assert.Equal(4, CreatureRules.BaseAttackBonus(w, pc));
        Assert.Equal(1, CreatureRules.AttacksPerRound(w, pc));
        pc.Locals.Ints.Remove(CreatureRules.BabFloorLocal);
        Assert.Equal(4, CreatureRules.BaseAttackBonus(w, pc));
    }
}
