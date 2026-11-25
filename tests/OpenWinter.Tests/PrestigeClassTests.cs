using System.Text;
using System.Text.RegularExpressions;
using OpenWinter.Aurora.Resources;
using OpenWinter.Game;
using OpenWinter.Game.Objects;
using OpenWinter.Game.Persistence;
using OpenWinter.Game.Progression;
using Xunit;

namespace OpenWinter.Tests;

/// <summary>
/// classes.2da EpicLevel -1 marks a base class even when it has a prerequisite table: PRC gives every base class
/// one, holding only a script switch (VAR), and they must stay open at first level.
/// </summary>
public class PrestigeClassTests
{
    const int Fighter = 4, Shadowdancer = 27;

    /// <summary>Stock data with the fighter row given a PRC-style table and the given EpicLevel.</summary>
    static World Make(string epicLevel)
    {
        var rm = new ResMan(TestData.Paths);
        rm.AddBaseGame(includeUserOverride: false);
        var lines = Encoding.Latin1.GetString(rm.Read("classes", ResType.TwoDA)!).Replace("\r", "").Split('\n');
        var header = Regex.Split(lines.First(l => l.Contains("PreReqTable")).Trim(), "[ 	]+").ToList();
        for (int i = 0; i < lines.Length; i++)
        {
            var cells = Regex.Matches(lines[i], "\"[^\"]*\"|[^ 	]+").Select(m => m.Value).ToList();
            if (cells.Count != header.Count + 1 || cells[0] != Fighter.ToString()) continue;
            cells[header.IndexOf("PreReqTable") + 1] = "prc_fighter";
            cells[header.IndexOf("EpicLevel") + 1] = epicLevel;
            lines[i] = string.Join(" ", cells);
        }
        var source = new MemorySource("prc base class");
        source.Set(ResKey.Of("classes", ResType.TwoDA), Encoding.Latin1.GetBytes(string.Join("\n", lines)));
        source.Set(ResKey.Of("prc_fighter", ResType.TwoDA),
            Encoding.ASCII.GetBytes("2DA V2.0\n\n LABEL ReqType ReqParam1 ReqParam2\n0 ScriptVar VAR PRC_AllowFighter 0\n"));
        rm.AddFirst(source);
        return new World(rm);
    }

    static List<string> FirstLevelErrors(World w, Creature c) =>
        ProgressionRules.ClassErrors(w, c, Fighter, player: true).Select(e => e.Message).ToList();

    [DataFact]
    public void ABaseClassWithAScriptSwitchOpensAtFirstLevel()
    {
        var w = Make("-1");
        var c = w.Creatures.FromTemplate(new OpenWinter.Aurora.Formats.GffStruct());
        Assert.False(ProgressionRules.IsPrestige(w, Fighter));
        Assert.True(ProgressionRules.IsPrestige(w, Shadowdancer));
        Assert.DoesNotContain(FirstLevelErrors(w, c), m => m.Contains("prestige") || m.Contains("PRC_AllowFighter"));
        // The switch still works: a script that sets it bars the class.
        c.Locals.Ints["PRC_AllowFighter"] = 1;
        Assert.Contains(FirstLevelErrors(w, c), m => m.Contains("PRC_AllowFighter"));
    }

    [DataTheory]
    [InlineData("10")]
    [InlineData("****")] // without the column's value, a prerequisite table still means prestige
    public void OtherClassesWithATableStayPrestige(string epicLevel) =>
        Assert.True(ProgressionRules.IsPrestige(Make(epicLevel), Fighter));
}
