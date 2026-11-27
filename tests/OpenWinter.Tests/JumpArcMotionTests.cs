using System.Numerics;
using OpenWinter.Client.Gameplay.Logic;
using Xunit;

namespace OpenWinter.Tests;

public class JumpArcMotionTests
{
    static JumpArcMotion Begin()
    {
        var m = new JumpArcMotion();
        m.Begin(Vector3.Zero, Vector3.Zero, new Vector3(10, 0, 2), 1f, 2f);
        return m;
    }

    [Fact]
    public void FliesAParabolaAndEndsOnTheServersLandingSpot()
    {
        var m = Begin();
        Assert.Equal(new Vector3(5, 0, 3), m.Step(0.5f));
        Assert.Equal(2f, m.Lift); // what the camera leaves out
        m.Reconcile(Vector3.Zero, false); // still at the start: ignored
        m.Reconcile(new Vector3(10.5f, 0, 2), false); // landed a step aside
        Assert.Equal(new Vector3(10.5f, 0, 2), m.Step(0.6f));
        Assert.False(m.Active);
    }

    [Fact]
    public void WaitsAtTheDestinationForTheLandingThenGivesUp()
    {
        var m = Begin();
        Assert.Equal(new Vector3(10, 0, 2), m.Step(1.2f));
        Assert.True(m.Active);
        m.Step(1f);
        Assert.False(m.Active);
    }

    [Theory]
    [InlineData(-20f, false)] // taken somewhere else
    [InlineData(0f, true)]    // died in flight
    public void SomethingElseEndsTheFlight(float x, bool dead)
    {
        var m = Begin();
        m.Step(0.3f);
        m.Reconcile(new Vector3(x, 0, 0), dead);
        Assert.False(m.Active);
    }
}
