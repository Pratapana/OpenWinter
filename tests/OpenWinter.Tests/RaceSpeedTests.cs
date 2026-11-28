using OpenWinter.Aurora.Resources;
using OpenWinter.Game;
using OpenWinter.Game.Objects;
using OpenWinter.Game.Persistence;
using OpenWinter.Game.Rules;
using Xunit;

namespace OpenWinter.Tests;

public class RaceSpeedTests
{
    static World Make()
    {
        var rm = new ResMan(TestData.Paths);
        rm.AddBaseGame(includeUserOverride: false);
        var source = new MemorySource("races with speeds");
        // Row 0 a dwarf, row 1 a human (no value), row 2 a thri-kreen, row 3 a row with a junk value.
        source.Set(ResKey.Of("racialtypes", ResType.TwoDA),
            System.Text.Encoding.ASCII.GetBytes("2DA V2.0\n\n Label ForkSpeed\n0 Dwarf 20\n1 Human ****\n2 Kreen 40\n3 Odd 0\n"));
        rm.AddFirst(source);
        return new World(rm);
    }

    [DataFact]
    public void ARaceMovesAtItsOwnSpeedAgainstAHumansThirty()
    {
        var w = Make();
        Assert.Equal(20f / 30f, CreatureRules.RaceSpeedFactor(w, new Creature { Race = 0 }), 4);
        Assert.Equal(1f, CreatureRules.RaceSpeedFactor(w, new Creature { Race = 1 }));
        Assert.Equal(40f / 30f, CreatureRules.RaceSpeedFactor(w, new Creature { Race = 2 }), 4);
        Assert.Equal(1f, CreatureRules.RaceSpeedFactor(w, new Creature { Race = 3 }));
        Assert.Equal(1f, CreatureRules.RaceSpeedFactor(w, new Creature { Race = 200 }));
    }

    [DataFact]
    public void ClassicRulesKeepEveryRaceAtTheSameSpeed()
    {
        var w = Make();
        w.Module.Locals.Ints[OpenWinter.Game.Skills.SkillSystem.ClassicRulesVariable] = 1;
        Assert.Equal(1f, CreatureRules.RaceSpeedFactor(w, new Creature { Race = 0 }));
        Assert.Equal(1f, CreatureRules.RaceSpeedFactor(w, new Creature { Race = 2 }));
    }
}
