using System.Text;
using OpenWinter.Aurora.Formats;
using OpenWinter.Aurora.Resources;
using OpenWinter.Game;
using OpenWinter.Game.Rules;
using Xunit;

namespace OpenWinter.Tests;

/// <summary>Added race rows count as the stock race they descend from; gnomes resist illusions.</summary>
public class RaceKinTests
{
    [Fact]
    public void ACreatureCountsAsItsParentRaceToo()
    {
        var c = new OpenWinter.Game.Objects.Creature { Race = 101, KinOf = r => r == 101 ? 2 : r };
        Assert.True(c.IsRace(2));
        Assert.True(c.IsRace(101));
        Assert.False(c.IsRace(6));
        Assert.False(new OpenWinter.Game.Objects.Creature { Race = 101 }.IsRace(2));
    }

    [DataFact]
    public void HardinessVsIllusionsAddsToSavesAgainstIllusionSpellsOnly()
    {
        var rm = new ResMan(TestData.Paths);
        rm.AddBaseGame(includeUserOverride: false);
        var w = new World(rm);
        var spells = rm.TwoDA("spells");
        int illusion = Enumerable.Range(0, spells.RowCount).First(i => spells.Get(i, "School") == "I");
        int other = Enumerable.Range(0, spells.RowCount).First(i => spells.Get(i, "School") == "V");
        var c = new OpenWinter.Game.Objects.Creature();
        Assert.Equal(0, CreatureRules.SchoolSaveBonus(w, c, illusion));
        c.Feats.Add(241);
        Assert.Equal(2, CreatureRules.SchoolSaveBonus(w, c, illusion));
        Assert.Equal(0, CreatureRules.SchoolSaveBonus(w, c, other));
        Assert.Equal(0, CreatureRules.SchoolSaveBonus(w, c, -1));
    }
}
