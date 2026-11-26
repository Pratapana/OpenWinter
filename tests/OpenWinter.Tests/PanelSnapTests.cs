using OpenWinter.Client.Gameplay;
using Xunit;

public class PanelSnapTests
{
    static readonly PanelBox[] None = Array.Empty<PanelBox>();
    static SnapResult Move(float x, float y, params PanelBox[] others) => PanelSnap.Move(new PanelBox(x, y, 200, 100), others, 1600, 900);

    [Theory]
    [InlineData(5, 0)]        // flush left
    [InlineData(20, 16)]      // the margin
    [InlineData(1394, 1400)]  // flush right
    [InlineData(1380, 1384)]  // right margin
    [InlineData(708, 700)]    // centred
    [InlineData(300, 300)]    // nothing near
    public void SnapsToTheScreen(float x, float expected) => Assert.Equal(expected, Move(x, 400).X);

    [Fact]
    public void LinesUpWithAnotherPanelsEdgeEvenWhenFarAway()
    {
        var r = Move(505, 600, new PanelBox(500, 50, 300, 100));
        Assert.Equal(500, r.X);
        Assert.Equal(500, r.GuideX);
        Assert.Equal(600, r.Y);
        Assert.Null(r.GuideY);
    }

    [Fact]
    public void DocksBesideAPanelOnlyWhenLevelWithIt()
    {
        var other = new PanelBox(500, 300, 300, 100);
        Assert.Equal(808, Move(812, 330, other).X);   // to its right, with the gap
        Assert.Equal(292, Move(288, 330, other).X);   // to its left
        Assert.Equal(812, Move(812, 700, other).X);   // far below: no docking
    }

    [Fact]
    public void TheNearestLineWins() => Assert.Equal(22, Move(21, 400, new PanelBox(22, 50, 100, 20)).X);

    [Fact]
    public void BothAxesSnapOnTheirOwn()
    {
        var r = Move(6, 792);
        Assert.Equal((0f, 800f), (r.X, r.Y));
    }

    [Fact]
    public void SnappingCanBeTurnedOffButThePanelStaysOnScreen()
    {
        var free = PanelSnap.Move(new PanelBox(5, 400, 200, 100), None, 1600, 900, snap: false);
        Assert.Equal((5f, 400f), (free.X, free.Y));
        var outside = PanelSnap.Move(new PanelBox(-300, 2000, 200, 100), None, 1600, 900, snap: false);
        Assert.Equal((0f, 800f), (outside.X, outside.Y));
    }

    [Fact]
    public void APanelLargerThanTheScreenKeepsItsStartVisible() => Assert.Equal(0, PanelSnap.OnScreen(-50, 2000, 1600));
}
