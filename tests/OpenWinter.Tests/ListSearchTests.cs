using OpenWinter.Client.Gameplay;
using Xunit;

public class ListSearchTests
{
    [Theory]
    [InlineData("", true)]
    [InlineData("  ", true)]
    [InlineData("死灵", true)]
    [InlineData("真死灵师", true)]
    [InlineData("true necro", true)]
    [InlineData("TrueNecro", true)]
    [InlineData("true_necromancer", true)]
    [InlineData("necro true", true)]
    [InlineData("necro wizard", false)]
    [InlineData("法师", false)]
    public void FindsByShownNameOrLabel(string query, bool found) =>
        Assert.Equal(found, ListSearch.Matches(query, "真死灵师", "True_Necro", "True Necromancer"));

    [Fact]
    public void IgnoresTheMiddleDotOfTransliteratedNames() =>
        Assert.True(ListSearch.Matches("柯瑞隆拉瑞斯安", "柯瑞隆·拉瑞斯安的斗士"));

    [Fact]
    public void EmptyKeysNeverMatchAWord() => Assert.False(ListSearch.Matches("x", null, ""));
}
