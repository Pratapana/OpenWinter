using OpenWinter.Aurora.Resources;
using OpenWinter.Game;
using OpenWinter.Game.Persistence;
using OpenWinter.Game.Progression;
using Xunit;

namespace OpenWinter.Tests;

/// <summary>The class cards' source tag: ZH past row 255, PRC8 only in a module that carries PRC8, none for stock.</summary>
public class ClassSourceTests
{
    static World Make(bool prc)
    {
        var rm = new ResMan(TestData.Paths);
        rm.AddBaseGame(includeUserOverride: false);
        if (prc)
        {
            var source = new MemorySource("prc marker");
            source.Set(ResKey.Of("prc_onenter", ResType.Ncs), new byte[] { 1 });
            rm.AddFirst(source);
        }
        return new World(rm);
    }

    [DataTheory]
    [InlineData(false, 4, "")]      // fighter
    [InlineData(false, 27, "")]     // shadowdancer
    [InlineData(false, 60, "")]     // a custom module's own class isn't PRC's
    [InlineData(false, 300, "ZH")]
    [InlineData(true, 4, "")]
    [InlineData(true, 10, "")]
    [InlineData(true, 37, "")]
    [InlineData(true, 41, "")]
    [InlineData(true, 38, "PRC8")]
    [InlineData(true, 55, "PRC8")]  // samurai
    [InlineData(true, 255, "PRC8")]
    [InlineData(true, 256, "ZH")]
    [InlineData(true, 516, "ZH")]
    [InlineData(true, 517, "PRC Classic")]
    [InlineData(true, 543, "PRC Classic")]
    [InlineData(true, 544, "ZH")]      // rows added after the PRC Classic block are ZH again
    [InlineData(false, 520, "PRC Classic")]
    [InlineData(true, 11, "怪物等级")]   // aberration
    [InlineData(true, 18, "怪物等级")]   // dragon
    [InlineData(true, 26, "怪物等级")]
    [InlineData(true, 20, "")]           // commoner is an NPC class, not a monster's
    [InlineData(true, 164, "怪物等级")]  // PRC's plant
    [InlineData(false, 164, "")]
    public void TagsTheSource(bool prc, int cls, string tag) => Assert.Equal(tag, ProgressionRules.ClassSource(Make(prc), cls));
}
