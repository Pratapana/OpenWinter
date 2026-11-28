using System.Numerics;
using OpenWinter.Game;
using OpenWinter.Game.Areas;
using OpenWinter.Game.Rules;
using Xunit;

namespace OpenWinter.Tests;

/// <summary>Flight: the fliers' view of the walkmesh, and a flier's height above the ground.</summary>
public class FlightTests
{
    static void Tri(Walkmesh wm, float x, bool walkable, int owner = 0, bool flyable = false) =>
        wm.Add(new(x, 0, 0), new(x + 10, 0, 0), new(x, 10, 0), 1, walkable, owner, false, flyable);

    [Fact]
    public void AFlierCrossesLavaAndPlaceablesButNotWalls()
    {
        var wm = new Walkmesh();
        Tri(wm, 0, true);                       // floor
        Tri(wm, 20, false, flyable: true);      // lava
        Tri(wm, 40, false);                     // a wall
        Tri(wm, 0, false, owner: 7);            // a placeable's footprint on the floor
        wm.SetPlaceableOwner(7);
        Assert.Null(wm.GroundHeight(22, 2, 0));                 // a walker can't cross lava
        Assert.Equal(0f, wm.Flying.GroundHeight(22, 2, 0));     // a flier can
        Assert.Null(wm.Flying.GroundHeight(42, 2, 0));          // nobody crosses the wall
        Assert.Null(wm.GroundHeight(2, 2, 0));                  // the footprint blocks a walker...
        Assert.Equal(0f, wm.Flying.GroundHeight(2, 2, 0));      // ...not a flier
        Assert.Same(wm.Flying, wm.Flying.Flying);               // views are cached, not nested
        Assert.NotSame(wm.Swimming, wm.Flying);
        Assert.Null(wm.Swimming.GroundHeight(22, 2, 0));        // a swimmer's view doesn't take lava
    }

    [DataFact]
    public void AFlierClimbsToItsHeightAndLandsAgainWithoutMovingTheGround()
    {
        using var f = new ModuleTransitionTests.Fixture();
        var (session, _) = f.Join("Flier");
        var pc = session.Creature!;
        float groundZ = pc.Position.Z;
        Assert.False(CreatureRules.IsFlying(pc));
        pc.Locals.Ints[CreatureRules.FlyLocal] = 20;              // 2 m
        Assert.True(CreatureRules.IsFlying(pc));
        for (int i = 0; i < 10; i++) CreatureRules.StepAltitude(pc, 0.25f);   // 2.5 s at 2 m/s
        Assert.Equal(2f, pc.FlightAltitude);
        Assert.Equal(groundZ, pc.Position.Z);
        pc.Locals.Ints.Remove(CreatureRules.FlyLocal);
        for (int i = 0; i < 10; i++) CreatureRules.StepAltitude(pc, 0.25f);
        Assert.Equal(0f, pc.FlightAltitude);
    }

    [DataFact]
    public void HeightSeparatesMeleeReachUnderTheTabletopRulesOnly()
    {
        using var f = new ModuleTransitionTests.Fixture();
        var (session, _) = f.Join("Flier");
        var w = f.Server.World; var pc = session.Creature!;
        var walker = w.Creatures.FromBlueprint("nw_goblina")!;
        var other = w.Creatures.FromBlueprint("nw_goblina")!;
        pc.FlightAltitude = 3f;
        Assert.Equal(3f, OpenWinter.Game.Combat.ForkClassRules.VerticalGap(w, pc, walker));
        Assert.Equal(3f, OpenWinter.Game.Combat.ForkClassRules.VerticalGap(w, walker, pc));
        Assert.Equal(0f, OpenWinter.Game.Combat.ForkClassRules.VerticalGap(w, walker, other));
        other.FlightAltitude = 3f;
        Assert.Equal(0f, OpenWinter.Game.Combat.ForkClassRules.VerticalGap(w, pc, other));       // two fliers meet at one height
        w.Module.Locals.Ints["OW_RULES_CLASSIC"] = 1;
        Assert.Equal(0f, OpenWinter.Game.Combat.ForkClassRules.VerticalGap(w, pc, walker));      // classic combat is flat
    }

    [DataFact]
    public void ScornEarthHoversAFootUpWithoutAScript()
    {
        using var f = new ModuleTransitionTests.Fixture();
        var (session, _) = f.Join("Hover");
        var pc = session.Creature!;
        pc.Feats.Add(CreatureRules.FeatScornEarth);
        Assert.True(CreatureRules.IsFlying(pc));
        for (int i = 0; i < 4; i++) CreatureRules.StepAltitude(pc, 0.25f);
        Assert.Equal(0.3f, pc.FlightAltitude);
        pc.Locals.Ints[CreatureRules.FlyLocal] = 30;                 // wings win over the hover
        Assert.Equal(3f, CreatureRules.FlyHeight(pc));
    }
}
