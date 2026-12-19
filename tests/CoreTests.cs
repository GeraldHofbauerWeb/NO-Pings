using NOPings.Core;
using Xunit;

public class PingRulesTests
{
    [Theory]
    [InlineData(HoverTarget.Ground, PingKind.Ground)]
    [InlineData(HoverTarget.EnemyUnit, PingKind.Target)]
    [InlineData(HoverTarget.FriendlyPlayer, PingKind.Wingman)]
    [InlineData(HoverTarget.Self, PingKind.Follow)]
    [InlineData(HoverTarget.FriendlyAiUnit, PingKind.Ground)]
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
