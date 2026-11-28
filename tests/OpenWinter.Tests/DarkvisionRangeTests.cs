using OpenWinter.Game.Rules;
using Xunit;

namespace OpenWinter.Tests;

public class DarkvisionRangeTests
{
    [Theory]
    [InlineData("90", 1, 90)]
    [InlineData("120", 20, 120)]
    [InlineData("30;6=60;9=120", 1, 30)]
    [InlineData("30;6=60;9=120", 5, 30)]
    [InlineData("30;6=60;9=120", 6, 60)]
    [InlineData("30;6=60;9=120", 8, 60)]
    [InlineData("30;6=60;9=120", 9, 120)]
    [InlineData("30;6=60;9=120", 30, 120)]
    [InlineData("", 10, 0)]
    [InlineData("junk;x=y", 10, 0)]
    public void RangeFollowsHitDice(string spec, int hitDice, int feet) => Assert.Equal(feet, CreatureRules.DarkvisionFeet(spec, hitDice));

    [Fact]
    public void AFootIsAboutThirtyCentimetres() => Assert.Equal(18.288, CreatureRules.StandardDarkvisionFeet * (double)CreatureRules.FeetToMeters, 2);
}
