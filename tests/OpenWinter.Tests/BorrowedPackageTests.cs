using System.Text;
using System.Text.RegularExpressions;
using OpenWinter.Aurora.Resources;
using OpenWinter.Game;
using OpenWinter.Game.Persistence;
using OpenWinter.Game.Progression;
using Xunit;

namespace OpenWinter.Tests;

/// <summary>
/// PRC gives many classes no package of their own: classes.2da Package names another class's (Samurai the monk's).
/// Such a character can still be created; any other class's package stays refused.
/// </summary>
public class BorrowedPackageTests
{
    const int Fighter = 4, MonkPackage = 5, WizardPackage = 10;

    /// <summary>Stock data with the fighter's default package set to the monk's.</summary>
    static World Make()
    {
        var rm = new ResMan(TestData.Paths);
        rm.AddBaseGame(includeUserOverride: false);
        var lines = Encoding.Latin1.GetString(rm.Read("classes", ResType.TwoDA)!).Replace("\r", "").Split('\n');
        var header = Regex.Split(lines.First(l => l.Contains("PreReqTable")).Trim(), "[ \t]+").ToList();
        for (int i = 0; i < lines.Length; i++)
        {
            var cells = Regex.Matches(lines[i], "\"[^\"]*\"|[^ \t]+").Select(m => m.Value).ToList();
            if (cells.Count != header.Count + 1 || cells[0] != Fighter.ToString()) continue;
            cells[header.IndexOf("Package") + 1] = MonkPackage.ToString();
            lines[i] = string.Join(" ", cells);
        }
        var source = new MemorySource("borrowed package");
        source.Set(ResKey.Of("classes", ResType.TwoDA), Encoding.Latin1.GetBytes(string.Join("\n", lines)));
        rm.AddFirst(source);
        return new World(rm);
    }

    [DataFact]
    public void AClassCanBeCreatedWithTheDefaultPackageItBorrows()
    {
        var w = Make();
        var n = ProgressionTests.Spec(w, 6, Fighter);
        n.Level = PackageBuilder.Complete(w, ChargenRequests.Blank(w, n), new LevelChoice { Class = Fighter, Package = MonkPackage });
        Assert.Equal(MonkPackage, n.Level.Package);
        var result = CharacterFactory.Build(w, n);
        Assert.True(result.Ok, string.Join("; ", result.Errors));
    }

    [DataFact]
    public void AnotherClassesPackageIsStillRefused()
    {
        var w = Make();
        var n = ProgressionTests.Spec(w, 6, Fighter);
        n.Level.Package = WizardPackage;
        Assert.Contains(CharacterFactory.Build(w, n).Errors, e => e.Code == "package");
    }
}
