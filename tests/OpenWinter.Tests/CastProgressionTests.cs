using System.Text;
using OpenWinter.Aurora.Formats;
using OpenWinter.Aurora.Resources;
using OpenWinter.Game;
using OpenWinter.Game.Objects;
using OpenWinter.Game.Rules;
using Xunit;

namespace OpenWinter.Tests;

/// <summary>classes.2da ArcCastProg: which of a class's levels advance existing spellcasting (irregular tables).</summary>
public class CastProgressionTests
{
    const int Wizard = 10, Fighter = 4;

    /// <summary>Stock data with an ArcCastProg column; the fighter row stands in for a prestige class.</summary>
    static World Make(string prog)
    {
        var rm = new ResMan(TestData.Paths);
        rm.AddBaseGame(includeUserOverride: false);
        var lines = Encoding.Latin1.GetString(rm.Read("classes", ResType.TwoDA)!).Replace("\r", "").TrimEnd('\n').Split('\n').ToList();
        int head = lines.FindIndex(l => l.Contains("PreReqTable"));
        lines[head] += " ArcCastProg";
        for (int i = head + 1; i < lines.Count; i++)
            lines[i] = lines[i].TrimEnd() + (lines[i].TrimStart().StartsWith(Fighter + " ") ? " " + prog : " ****");
        var source = new OpenWinter.Game.Persistence.MemorySource("cast progression");
        source.Set(ResKey.Of("classes", ResType.TwoDA), Encoding.Latin1.GetBytes(string.Join("\n", lines) + "\n"));
        rm.AddFirst(source);
        return new World(rm);
    }

    [DataTheory]
    [InlineData("0110110110", 1, 3)] // nothing at the first level
    [InlineData("0110110110", 3, 5)]
    [InlineData("0101010101", 4, 5)] // even levels only
    [InlineData("****", 4, 3)]       // no string and no classic column: no advance
    public void AdvancesWizardCasting(string prog, int prestigeLevels, int expected)
    {
        var w = Make(prog);
        var c = new Creature();
        c.Classes.Add(new CreatureClass { Class = Wizard, Level = 3 });
        c.Classes.Add(new CreatureClass { Class = Fighter, Level = prestigeLevels });
        Assert.Equal(expected, CreatureRules.CasterLevel(w, c, Wizard));
    }
}
