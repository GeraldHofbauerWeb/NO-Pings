using NOPings.Core;
using Xunit;

// Phase 28 (Seb, 2026-12-25): LOCK PINGS takes the players' pings; the commander's only while no player ping has a target.
public class LockPriorityTests
{
    private static LockCandidate Unit(uint id, bool commander = false, double distance = 1000) =>
        new LockCandidate { UnitId = id, Enemy = true, Alive = true, Known = true, Commander = commander, Distance = distance };

    [Fact]
    public void PlayerPings_ComeAlone() =>
        Assert.Equal(new uint[] { 1, 2 }, LockPings.Order(new[] { Unit(1, distance: 900), Unit(9, true, 100), Unit(2, distance: 500) }, 0));

    [Fact]
    public void WithoutPlayerPings_TheCommandersAreLocked() =>
        Assert.Equal(new uint[] { 8, 9 }, LockPings.Order(new[] { Unit(9, true, 100), Unit(8, true, 700) }, 0));

    [Fact]
    public void AUnitPingedByBoth_CountsAsAPlayersPing() =>
        Assert.Equal(new uint[] { 5 }, LockPings.Order(new[] { Unit(5, true), Unit(5), Unit(9, true) }, 0));

    [Fact]
    public void LockedPlayerTargets_StillKeepTheCommandersOut()
    {
        LockCandidate locked = Unit(1);
        locked.Locked = true;
        Assert.Empty(LockPings.Order(new[] { locked, Unit(9, true) }, 1));
    }

    [Theory]
    [InlineData("friendly")]
    [InlineData("dead")]
    [InlineData("unknown")]
    [InlineData("filtered")]
    public void PlayerPingsThatCannotBeLocked_DoNotCount(string why)
    {
        LockCandidate p = Unit(1);
        if (why == "friendly") p.Enemy = false;
        if (why == "dead") p.Alive = false;
        if (why == "unknown") p.Known = false;
        if (why == "filtered") p.Filtered = true;
        Assert.Equal(new uint[] { 9 }, LockPings.Order(new[] { p, Unit(9, true) }, 0));
    }

    [Fact]
    public void ThePingsHeader_FollowsTheTgtHeader() => Assert.Equal("TARGET PINGS", PanelLabels.PingsTitle);
}
