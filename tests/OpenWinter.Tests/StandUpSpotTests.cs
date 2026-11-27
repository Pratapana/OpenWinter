using System.Numerics;
using OpenWinter.Aurora.Resources;
using OpenWinter.Game;
using OpenWinter.Game.Areas;
using OpenWinter.Game.Objects;
using OpenWinter.Game.WorldObjects;
using Xunit;

namespace OpenWinter.Tests;

/// <summary>Standing up from a seat goes back to where the creature sat down from, not into whatever is beside the seat.</summary>
public class StandUpSpotTests
{
    [DataFact]
    public void StandingUpGoesBackToWhereItSatDownFrom()
    {
        var rm = new ResMan(TestData.Paths);
        rm.AddBaseGame(includeUserOverride: false);
        var w = new World(rm);
        w.EnableScripts();
        w.Register(w.Module);
        var area = new Area { ResRef = "tavern", Tag = "tavern" };
        w.Register(area);
        w.Areas.Add(area);
        var sitter = w.Creatures.FromTemplate(new OpenWinter.Aurora.Formats.GffStruct());
        w.Register(sitter);
        var from = new Vector3(5, 4, 0);
        w.AddToArea(sitter, area, from, 0);
        var bench = new Placeable();
        w.Register(bench);
        w.AddToArea(bench, area, new Vector3(5, 5, 0), 0);

        Assert.True(DoorService.Sit(w, sitter, bench));
        Assert.True(DoorService.Sit(w, sitter, bench)); // sitting down again keeps the first spot
        DoorService.StandUp(w, sitter);
        Assert.Equal(from, sitter.Position);

        // With no remembered spot (a loaded game) it steps off to the north, as before.
        Assert.True(DoorService.Sit(w, sitter, bench));
        sitter.SatFrom = null;
        DoorService.StandUp(w, sitter);
        Assert.Equal(bench.Position + new Vector3(0, 0.6f, 0), sitter.Position);
    }
}
