using System.Text;
using System.Text.RegularExpressions;
using OpenWinter.Aurora.Resources;
using OpenWinter.Game;
using OpenWinter.Game.Objects;
using OpenWinter.Game.Persistence;
using OpenWinter.Game.Rules;
using Xunit;

namespace OpenWinter.Tests;

/// <summary>
/// PRC computes caster levels from class lists written into its scripts, so a class past row 255 (which only this
/// engine can have) is invisible to it. The levels such a class adds are handed over in PRC_CASTERLEVEL_ADJUSTMENT.
/// </summary>
public class PrcCasterLevelTests
{
    const int Cleric = 2, Fighter = 4, Wizard = 10, Sorcerer = 9;
    const int ArcaneEvery = 256, ArcaneHalf = 257, DivineEvery = 258;

    /// <summary>Stock classes padded to row 255, then three prestige rows copied from the fighter.</summary>
    static World Make()
    {
        var rm = new ResMan(TestData.Paths);
        rm.AddBaseGame(includeUserOverride: false);
        var lines = Encoding.Latin1.GetString(rm.Read("classes", ResType.TwoDA)!).Replace("\r", "").Split('\n').Where(l => l.Trim().Length > 0).ToList();
        int head = lines.FindIndex(l => l.Contains("PreReqTable"));
        var header = Regex.Split(lines[head].Trim(), "[ \t]+").ToList();
        List<string> Cells(string line) => Regex.Matches(line, "\"[^\"]*\"|[^ \t]+").Select(m => m.Value).ToList();
        var fighter = Cells(lines.Skip(head + 1).First(l => Cells(l)[0] == Fighter.ToString()));
        for (int r = lines.Count - head - 1; r < 256; r++) lines.Add($"{r} " + string.Join(" ", Enumerable.Repeat("****", header.Count)));
        foreach (var (row, arc, div) in new[] { (ArcaneEvery, 1, 0), (ArcaneHalf, 2, 0), (DivineEvery, 0, 1) })
        {
            var cells = fighter.ToList();
            cells[0] = row.ToString();
            cells[header.IndexOf("ArcSpellLvlMod") + 1] = arc.ToString();
            cells[header.IndexOf("DivSpellLvlMod") + 1] = div.ToString();
            lines.Add(string.Join(" ", cells));
        }
        var source = new MemorySource("new caster prestige rows");
        source.Set(ResKey.Of("classes", ResType.TwoDA), Encoding.Latin1.GetBytes(string.Join("\n", lines)));
        rm.AddFirst(source);
        return new World(rm);
    }

    static Creature With(World w, params (int Class, int Level)[] classes)
    {
        var c = w.Creatures.FromTemplate(new OpenWinter.Aurora.Formats.GffStruct());
        foreach (var (cls, level) in classes) c.Classes.Add(new CreatureClass { Class = cls, Level = level });
        return c;
    }

    [DataFact]
    public void CountsOnlyWhatClassesPastRow255AddToTheCastingClass()
    {
        var w = Make();
        var c = With(w, (Wizard, 5), (ArcaneEvery, 3), (ArcaneHalf, 3), (DivineEvery, 2), (Cleric, 4), (Sorcerer, 1));
        Assert.Equal(5, CreatureRules.NewClassCasterLevels(w, c, Wizard));   // 3 + 2
        Assert.Equal(2, CreatureRules.NewClassCasterLevels(w, c, Cleric));
        Assert.Equal(0, CreatureRules.NewClassCasterLevels(w, c, Sorcerer)); // not the first arcane class
        Assert.Equal(0, CreatureRules.NewClassCasterLevels(w, c, 255));      // an item or innate ability
        Assert.Equal(10, CreatureRules.CasterLevel(w, c, Wizard));           // the engine's own figure is unchanged
    }

    [DataFact]
    public void TheAdjustmentLastsForTheImpactAndKeepsTheModulesOwnValue()
    {
        var w = Make();
        var c = With(w, (Wizard, 5), (ArcaneEvery, 3));
        const string Var = "PRC_CASTERLEVEL_ADJUSTMENT";
        int Now() => c.Locals.Ints.GetValueOrDefault(Var);
        using (CreatureRules.PrcCasterLevelAdjustment(w, c, Wizard)) Assert.Equal(3, Now());
        Assert.False(c.Locals.Ints.ContainsKey(Var));
        c.Locals.Ints[Var] = 2;
        using (CreatureRules.PrcCasterLevelAdjustment(w, c, Wizard)) Assert.Equal(5, Now());
        Assert.Equal(2, Now());
        using (CreatureRules.PrcCasterLevelAdjustment(w, c, 255)) Assert.Equal(2, Now());
    }
}
