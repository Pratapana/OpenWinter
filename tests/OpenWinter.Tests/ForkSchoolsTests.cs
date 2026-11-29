using System.Text;
using OpenWinter.Aurora.Resources;
using OpenWinter.Game;
using OpenWinter.Game.Objects;
using OpenWinter.Game.Persistence;
using OpenWinter.Game.Rules;
using Xunit;

namespace OpenWinter.Tests;

/// <summary>A school a prestige class prohibits: no new spells of it, but the ones already known stay usable.</summary>
public class ForkSchoolsTests
{
    const int Wizard = 10, Cleric = 2, Evocation = 5, Banning = 0, Barring = 1, Fireball = 58, MageArmor = 102;

    static (World W, Creature C) Make(int feat)
    {
        var rm = new ResMan(TestData.Paths);
        rm.AddBaseGame(includeUserOverride: false);
        var source = new MemorySource("fork schools");
        source.Set(ResKey.Of("fork_banschool", ResType.TwoDA), Encoding.ASCII.GetBytes(
            $"2DA V2.0\n\n   Feat School NoCast\n0  {Banning} {Evocation} 0\n1  {Barring} {Evocation} 1\n"));
        rm.AddFirst(source);
        var c = new Creature();
        c.Classes.Add(new CreatureClass { Class = Wizard, Level = 5 });
        if (feat >= 0) c.Feats.Add(feat);
        return (new World(rm), c);
    }

    [DataFact]
    public void AProhibitedSchoolCannotBeLearnedButKnownSpellsStillCast()
    {
        var (w, c) = Make(Banning);
        Assert.False(ForkSchools.MayLearn(w, c, Wizard, Fireball));
        Assert.True(ForkSchools.MayCast(w, c, Wizard, Fireball));
        Assert.True(ForkSchools.MayLearn(w, c, Wizard, MageArmor));        // another school
        Assert.True(ForkSchools.MayLearn(w, c, Cleric, Fireball));         // arcane classes only
        w.Module.Locals.Ints["OW_RULES_CLASSIC"] = 1;
        Assert.False(ForkSchools.MayCast(w, c, Wizard, Fireball));         // classic: it can't be cast either
        Assert.False(ForkSchools.MayLearn(w, c, Wizard, Fireball));
    }

    [DataFact]
    public void AClassThatSaysSoAlsoStopsTheCastingAndNoFeatBansNothing()
    {
        var (w, c) = Make(Barring);
        Assert.False(ForkSchools.MayCast(w, c, Wizard, Fireball));
        var (w2, plain) = Make(-1);
        Assert.True(ForkSchools.MayLearn(w2, plain, Wizard, Fireball));
        Assert.True(ForkSchools.MayCast(w2, plain, Wizard, Fireball));
    }
}
