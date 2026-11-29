using OpenWinter.Client.Preferences;
using Xunit;

namespace OpenWinter.Tests;

public class UpdateChannelSettingsTests
{
    [Fact]
    public void StartsOnTheStableChannelAndKeepsTheDevChoice()
    {
        var settings = new GameSettings();
        Assert.Equal("", settings.Interface.UpdateChannel);
        settings.Interface.UpdateChannel = "dev";
        Assert.Equal("dev", settings.Clone().Interface.UpdateChannel);
        Assert.Equal("dev", GameSettings.FromJson(settings.ToJson()).Interface.UpdateChannel);
    }
}
