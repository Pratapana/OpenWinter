using OpenWinter.Content;
using Xunit;

namespace OpenWinter.Tests;

public class UiStringsTests
{
    [Fact]
    public void ParsesEntriesAndAnswersForUpperCasedHeadings()
    {
        var table = UiStrings.Parse(["# comment", "", "Options\t选项", "OPTIONS\t专用", "Line\\nbreak\t换\\n行", "NotDone\t", "NoTab"]);
        Assert.Equal("选项", table["Options"]);
        Assert.Equal("专用", table["OPTIONS"]);       // an explicit entry wins over the derived one
        Assert.Equal("换\n行", table["Line\nbreak"]);
        Assert.Equal("换\n行", table["LINE\nBREAK"]);
        Assert.False(table.ContainsKey("NotDone"));
        Assert.False(table.ContainsKey("NoTab"));
    }

    [Fact]
    public void ShippedChineseTableIsWellFormed()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "localization", "cn.tsv"))) dir = dir.Parent;
        Assert.NotNull(dir);
        var rows = File.ReadAllLines(Path.Combine(dir.FullName, "localization", "cn.tsv")).Where(l => l.Length > 0 && l[0] != '#').ToArray();
        Assert.All(rows, r => Assert.Equal(2, r.Split('\t').Length));
        var sources = rows.Select(r => r.Split('\t')[0]).ToArray();
        Assert.Empty(sources.GroupBy(s => s).Where(g => g.Count() > 1).Select(g => g.Key));
    }
}
