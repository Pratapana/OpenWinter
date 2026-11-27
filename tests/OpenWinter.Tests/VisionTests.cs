using OpenWinter.Game.Rules;
using Xunit;

namespace OpenWinter.Tests;

public class VisionTests
{
    [DataFact]
    public void RacialNightSightComesFromTheFeats()
    {
        var rm = new OpenWinter.Aurora.Resources.ResMan(TestData.Paths);
        rm.AddBaseGame(includeUserOverride: false);
        var w = new OpenWinter.Game.World(rm);
        var c = new OpenWinter.Game.Objects.Creature();
        Assert.Equal(NightSight.None, CreatureRules.NightSightOf(w, c));
        c.Feats.Add(CreatureRules.FeatLowLightVision);
        Assert.Equal(NightSight.LowLight, CreatureRules.NightSightOf(w, c));
        c.Feats.Add(CreatureRules.FeatDarkvision);
        Assert.Equal(NightSight.Dark, CreatureRules.NightSightOf(w, c));
    }
}
