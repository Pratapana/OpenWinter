using OpenWinter.Net;
using Xunit;

namespace OpenWinter.Tests;

public class ItemVisualLightTests
{
    [Fact]
    public void ALightIsDrawnAtItsUsualRadiusUnlessFlaggedDouble()
    {
        var plain = new ItemVisual { LightColor = 1, LightLevel = 4 };
        Assert.Equal(4, plain.LightRow);
        Assert.Equal(1f, plain.LightScale);
        var doubled = new ItemVisual { LightColor = 1, LightLevel = (byte)(4 | ItemVisual.DoubleLightFlag) };
        Assert.Equal(4, doubled.LightRow);
        Assert.Equal(2f, doubled.LightScale);
    }

    [Fact]
    public void TheFlagSurvivesTheMessage()
    {
        var v = new ItemVisual { Slot = 4, BaseItem = 62, LightColor = 1, LightLevel = (byte)(3 | ItemVisual.DoubleLightFlag) };
        var w = new MessageWriter(MessageType.Chat);
        v.Write(w);
        var read = ItemVisual.Read(new MessageReader(w.ToArray()));
        Assert.Equal(3, read.LightRow);
        Assert.Equal(2f, read.LightScale);
    }
}
