using System.Collections.Generic;
using System.Linq;
using NOPings.Core;
using Xunit;

// Phase 25 (Gerry, 2026-12-23): LOCK PINGS locks the pinged enemy units, on top of the current targets.
public class Phase25Tests
{
    private static LockCandidate Unit(uint id, double distance = 1000) =>
        new LockCandidate { UnitId = id, Enemy = true, Alive = true, Known = true, Distance = distance };

    [Fact]
    public void TheNearest_IsAddedLast_SoItTopsTheGamesList()
    {
        Assert.Equal(new uint[] { 3, 1, 2 }, LockPings.Order(new[] { Unit(1, 2000), Unit(2, 500), Unit(3, 9000) }, 0));
    }

    [Fact]
    public void OwnSide_Dead_Unknown_Filtered_AndLockedUnits_AreLeftOut()
    {
        LockCandidate friendly = Unit(1), dead = Unit(2), unknown = Unit(3), filtered = Unit(4), locked = Unit(5);
        friendly.Enemy = false;
        dead.Alive = false;
        unknown.Known = false;
        filtered.Filtered = true;
        locked.Locked = true;
        Assert.Equal(new uint[] { 6 }, LockPings.Order(new[] { friendly, dead, unknown, filtered, locked, Unit(6), Unit(0) }, 1));
    }

    [Fact]
    public void AUnitWithSeveralPings_IsLockedOnce()
    {
        Assert.Equal(new uint[] { 7 }, LockPings.Order(new[] { Unit(7), Unit(7) }, 0));
    }

    [Fact]
    public void OverTheGamesLimit_TheNearestAreKept()
    {
        IEnumerable<LockCandidate> many = Enumerable.Range(1, 10).Select(i => Unit((uint)i, i * 100));
        Assert.Equal(new uint[] { 2, 1 }, LockPings.Order(many, LockPings.MaxTargets - 2));
        Assert.Empty(LockPings.Order(many, LockPings.MaxTargets));
        Assert.Empty(LockPings.Order(null, 0));
    }

    [Fact]
    public void TheButtonText_BreaksLikeClearPings() => Assert.Equal("LOCK\nPINGS", PingRows.TwoLines(PanelLabels.LockPings));
}
