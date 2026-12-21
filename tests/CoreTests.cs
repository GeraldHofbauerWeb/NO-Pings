using NOPings.Core;
using Xunit;

public class PingRulesTests
{
    [Theory]
    [InlineData(HoverTarget.Ground, PingKind.Ground)]
    [InlineData(HoverTarget.EnemyUnit, PingKind.Target)]
    // Phase 11 (Seb, 2026-12-21): any friendly unit, players included, gets a unit ping; no wingman request.
    [InlineData(HoverTarget.FriendlyPlayer, PingKind.Target)]
    // Phase 9 (Seb, 2026-12-21): the own aircraft gives a ground ping, no follow waypoint.
    [InlineData(HoverTarget.Self, PingKind.Ground)]
    [InlineData(HoverTarget.FriendlyAiUnit, PingKind.Target)]
    [InlineData(HoverTarget.Nothing, PingKind.None)]
    public void TheHoverTarget_DecidesThePing(HoverTarget hover, PingKind expected) =>
        Assert.Equal(expected, PingRules.KindFor(hover));
}

public class DistanceTests
{
    [Fact]
    public void Metres_IsTheHorizontalDistance() => Assert.Equal(5000, Distance.Metres(0, 0, 3000, 4000), 6);

    [Theory]
    [InlineData(1852, "1.9 km / 1.0 nm")]
    [InlineData(12345, "12.3 km / 6.7 nm")]
    [InlineData(250000, "250 km / 135 nm")]
    public void Label_GivesKilometresAndNauticalMiles(double metres, string expected) =>
        Assert.Equal(expected, Distance.Label(metres));
}
