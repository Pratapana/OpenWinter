using OpenWinter.Client.Gameplay;
using Xunit;

public class ClassFilterTests
{
    static readonly HashSet<string> None = new();

    [Fact]
    public void NoChipsShowEverything() => Assert.True(ClassFilter.Matches(None, None, false, "ZH", true, false));

    [Theory]
    [InlineData(true, "", "Original")]
    [InlineData(false, "怪物等级", "Monster")]
    [InlineData(false, "PRC Classic", "PRC Classic")]
    [InlineData(false, "", "")]
    public void OriginChip(bool stock, string source, string chip) => Assert.Equal(chip, ClassFilter.Origin(stock, source, "怪物等级"));

    [Fact]
    public void ChipsOfOneGroupAddUp()
    {
        var o = new HashSet<string> { "PRC8", "PRC Classic" };
        Assert.True(ClassFilter.Matches(o, None, false, "PRC Classic", false, false));
        Assert.True(ClassFilter.Matches(o, None, false, "PRC8", false, false));
        Assert.False(ClassFilter.Matches(o, None, false, "ZH", false, false));
    }

    [Fact]
    public void GroupsNarrowDown()
    {
        var o = new HashSet<string> { "ZH" }; var k = new HashSet<string> { "Prestige" };
        Assert.True(ClassFilter.Matches(o, k, true, "ZH", true, true));
        Assert.False(ClassFilter.Matches(o, k, true, "ZH", false, true));   // a base class
        Assert.False(ClassFilter.Matches(o, k, true, "ZH", true, false));   // no spells
        Assert.False(ClassFilter.Matches(o, k, false, "PRC8", true, true)); // other origin
    }
}
