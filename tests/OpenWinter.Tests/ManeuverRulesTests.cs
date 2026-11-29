using OpenWinter.Aurora.Resources;
using OpenWinter.Game;
using OpenWinter.Game.Combat;
using OpenWinter.Game.Objects;
using OpenWinter.Game.Rules;
using Xunit;

namespace OpenWinter.Tests;

/// <summary>
/// The PRC cls_move table only records 架势/打击/应对/增幅/其它 (Type); the real action type is per
/// maneuver in the book. These are the exceptions the port must not flatten to "everything is a
/// standard action" (round, move, swift, immediate and standard overrides).
/// </summary>
public class ManeuverRulesTests
{
    static PrcManeuver M(string label, int type = PrcManeuvers.TypeStrike) =>
        new(0, -1, 0, 0, 1, 0, type, 0, label);

    [Theory]
    [InlineData("Warblade_TimeStandsStill", PrcManeuvers.TypeStrike, TurnEconomy.FullRound)]
    [InlineData("Warblade_BoulderRoll", PrcManeuvers.TypeBoost, TurnEconomy.FullRound)]
    [InlineData("Warblade_ShadowStride", PrcManeuvers.TypeOther, TurnEconomy.Move)]
    [InlineData("Warblade_OrderForgedFromChaos", PrcManeuvers.TypeBoost, TurnEconomy.Move)]
    [InlineData("Warblade_ShadowBlink", PrcManeuvers.TypeOther, TurnEconomy.Swift)]
    [InlineData("Swordsage_FeignedOpening", PrcManeuvers.TypeCounter, TurnEconomy.Swift)]
    [InlineData("Swordsage_HydraSlayingStrike", PrcManeuvers.TypeStrike, TurnEconomy.Immediate)]
    [InlineData("Warblade_HamstringAttack", PrcManeuvers.TypeBoost, TurnEconomy.Standard)]
    [InlineData("Warblade_BurningBlade", PrcManeuvers.TypeBoost, TurnEconomy.Swift)]
    [InlineData("Warblade_SteelWind", PrcManeuvers.TypeStrike, TurnEconomy.Standard)]
    [InlineData("Warblade_ShadowJaunt", PrcManeuvers.TypeOther, TurnEconomy.Standard)]
    public void TurnCostFollowsTheManeuverText(string label, int type, int expected)
    {
        Assert.Equal(expected, PrcManeuvers.TurnCost(M(label, type)));
    }

    [Theory]
    [InlineData(234, 4, true)]
    [InlineData(235, 6, true)]
    [InlineData(236, 20, true)]
    [InlineData(234, 3, false)]
    [InlineData(235, 5, false)]
    [InlineData(236, 2, false)]
    [InlineData(190, 4, false)]
    public void SwapsHappenAtEvenLevelsFromFour(int cls, int level, bool canSwap)
    {
        Assert.Equal(canSwap, PrcManeuvers.CanSwapManeuvers(cls, level));
    }

    [Fact]
    public void BladeMagicPrcLevelsCountTowardInitiatorLevel()
    {
        var w = new World(new ResMan(new GamePaths("", "")));
        var c = new Creature();
        c.Classes.Add(new CreatureClass { Class = 236, Level = 4 }); // Warblade
        c.Classes.Add(new CreatureClass { Class = 194, Level = 4 }); // Ruby Knight Vindicator
        c.Classes.Add(new CreatureClass { Class = 195, Level = 2 }); // Master of Nine

        // 4 本职 + 4 红玉 + 2 九剑宗师 = 10 级都按完整武术家等级算，总 HD 也是 10。
        Assert.Equal(10, PrcManeuvers.InitiatorLevel(w, c, 236));
    }
}
