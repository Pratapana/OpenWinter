using System.Text;
using OpenWinter.Aurora.Resources;
using OpenWinter.Game;
using OpenWinter.Game.Objects;
using OpenWinter.Game.Persistence;
using OpenWinter.Game.Progression;
using Xunit;

namespace OpenWinter.Tests;

/// <summary>ruleset.2da MULTICLASS_LIMIT sets how many classes a character may have (EE: 1 to 8, stock 3).</summary>
public class MulticlassLimitTests
{
    static World Make(int? limit)
    {
        var rm = new ResMan(TestData.Paths);
        rm.AddBaseGame(includeUserOverride: false);
        if (limit is { } n)
        {
            var source = new MemorySource("multiclass limit");
            source.Set(ResKey.Of("ruleset", ResType.TwoDA), Encoding.ASCII.GetBytes($"2DA V2.0\n\n Label Value\n0 MULTICLASS_LIMIT {n}\n"));
            rm.AddFirst(source);
        }
        return new World(rm);
    }

    [DataTheory]
    [InlineData(null, 3)]
    [InlineData(8, 8)]
    [InlineData(5, 5)]
    [InlineData(20, 8)]
    public void RulesetSetsTheLimit(int? ruleset, int expected)
    {
        var w = Make(ruleset);
        Assert.Equal(expected, ProgressionRules.MaxClasses(w));
        var c = w.Creatures.FromTemplate(new OpenWinter.Aurora.Formats.GffStruct());
        for (int cls = 0; cls < expected - 1; cls++) c.Classes.Add(new CreatureClass { Class = cls, Level = 1 });
        const int another = 10; // wizard: not among the first eight rows
        bool Full() => ProgressionRules.ClassErrors(w, c, another, player: true).Any(e => e.Message.Contains("at most"));
        Assert.False(Full());
        c.Classes.Add(new CreatureClass { Class = expected - 1, Level = 1 });
        Assert.True(Full());
    }
}
