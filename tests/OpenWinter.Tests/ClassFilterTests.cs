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

    [Theory]
    [InlineData(true, false, true, true)]
    [InlineData(true, false, false, false)]
    [InlineData(false, false, true, false)] // closing the list folds it, even with another book picked
    [InlineData(false, true, true, true)]   // what still filters stays in sight
    [InlineData(true, true, false, true)]
    public void BookChips(bool open, bool picked, bool reachable, bool shown) =>
        Assert.Equal(shown, ClassFilter.BookChipShown(open, picked, reachable));

    [Theory]
    [InlineData("", 0)]
    [InlineData("完美战力", 1)]
    [InlineData("完美战力|崇善之书|", 2)]
    public void BookCell(string cell, int count) => Assert.Equal(count, ClassFilter.Books(cell).Length);

    [Fact]
    public void BooksAddUpAmongThemselvesAndNarrowTheOtherLayers()
    {
        var zh = new HashSet<string> { "ZH" }; var books = new HashSet<string> { "完美战力", "崇善之书" };
        bool Shows(string origin, params string[] item) => ClassFilter.Matches(zh, None, false, origin, true, false, books, item);
        Assert.True(Shows("ZH", "完美战力"));
        Assert.True(Shows("ZH", "龙之魔力", "崇善之书"));   // any of the row's books
        Assert.False(Shows("ZH", "龙之魔力"));               // right origin, other book
        Assert.False(Shows("ZH"));                           // no book known
        Assert.False(Shows("PRC8", "完美战力"));             // right book, other origin
    }
}
