using System.Collections.Generic;
using System.Linq;
using NOPings.Core;
using Xunit;

// Phase 18 (Seb, 2026-12-21): full-name buttons, the TGT / PNG line kept while locked, waypoints 1 to 10.
public class WaypointNumberTests
{
    private const ulong Me = 1;

    // Placed in this order: created = the placement step.
    private static Ping Wp(uint id, int number, double created) =>
        new Ping(Me, id, PingKind.Waypoint, 0, 0, 0, created, PingSource.Player, number, null);

    private static List<Ping> Placed(params int[] numbers) => numbers.Select((n, i) => Wp((uint)(100 + i), n, i + 1)).ToList();

    [Fact]
    public void NoWaypoints_StartAtOne()
    {
        Assert.Equal(1, WaypointNumbers.Next(new Ping[0], 0, out Ping replaced));
        Assert.Null(replaced);
        // Also after a full route was cleared: the last number does not count any more.
        Assert.Equal(1, WaypointNumbers.Next(new Ping[0], 7, out _));
    }

    [Fact]
    public void TheNumbers_CountOnFromTheLastPlaced()
    {
        Assert.Equal(4, WaypointNumbers.Next(Placed(1, 2, 3), 3, out Ping replaced));
        Assert.Null(replaced);
    }

    [Fact]
    public void AFreeNumber_IsTaken_NothingGoes()
    {
        // WP5 unticked: the next one is WP5 (Seb).
        Assert.Equal(5, WaypointNumbers.Next(Placed(1, 2, 3, 4), 5, out Ping replaced));
        Assert.Null(replaced);
        // A gap behind: the search goes on from the last placed, then wraps to the gap.
        Assert.Equal(6, WaypointNumbers.Next(Placed(1, 2, 4, 5), 5, out _));
        Assert.Equal(3, WaypointNumbers.Next(Placed(1, 2, 4, 5, 6, 7, 8, 9, 10), 10, out replaced));
        Assert.Null(replaced);
    }

    [Fact]
    public void AllTenTaken_TheOldestGoes_ItsNumberIsReused()
    {
        List<Ping> full = Placed(1, 2, 3, 4, 5, 6, 7, 8, 9, 10);
        Assert.Equal(1, WaypointNumbers.Next(full, 10, out Ping replaced));
        Assert.Equal(1, replaced.Number);
        Assert.Equal(1, replaced.Created);
        // The new WP1 placed, the old one gone: next the old WP2 goes.
        full.Remove(replaced);
        full.Add(Wp(200, 1, 11));
        Assert.Equal(2, WaypointNumbers.Next(full, 1, out replaced));
        Assert.Equal(2, replaced.Number);
    }

    [Fact]
    public void TheCap_IsTen()
    {
        Assert.Equal(10, PingLimits.DefaultMaxWaypoints);
        Assert.Equal(10, WaypointNumbers.Max);
        var book = new PingBook(new PingLimits());
        for (uint i = 1; i <= 11; i++) book.Add(Wp(i, (int)i, i), 20);
        Assert.Equal(10, book.Of(Me).Count);
    }

    [Fact]
    public void TheServer_KeepsItsWiderCap_AndAcceptsReusedNumbers()
    {
        var book = new PingBook(new PingLimits(maxPerSender: 20, maxWaypoints: 50));
        for (uint i = 1; i <= 12; i++) book.Add(Wp(i, (int)((i - 1) % 10 + 1), i), 20);
        Assert.Equal(12, book.Of(Me).Count);
        Assert.Equal(2, book.Of(Me).Count(p => p.Number == 1));
    }
}

public class RouteByPlacementTests
{
    private const ulong Me = 1;

    private static Ping Wp(uint id, int number, double created) =>
        new Ping(Me, id, PingKind.Waypoint, id * 1000.0, 0, 0, created, PingSource.Player, number, null);

    /// <summary>WP2 to WP10 placed first, then a new WP1 after the wrap.</summary>
    private static List<Ping> Wrapped()
    {
        var list = new List<Ping>();
        for (int n = 2; n <= 10; n++) list.Add(Wp((uint)n, n, n));
        list.Add(Wp(11, 1, 11));
        return list;
    }

    [Fact]
    public void TheRoute_FollowsPlacementAcrossAWrap()
    {
        List<Ping> route = RouteState.Ordered(Wrapped(), Me);
        Assert.Equal(new[] { 2, 3, 4, 5, 6, 7, 8, 9, 10, 1 }, route.Select(p => p.Number));
    }

    [Fact]
    public void CurrentAndNext_FollowPlacement()
    {
        var r = new RouteState();
        List<Ping> all = Wrapped();
        Assert.Equal(2, r.Current(all, Me).Number);
        // From WP10 DONE goes to the new WP1, not back to the start.
        r.MakeCurrent(all.First(p => p.Number == 10));
        Assert.Equal(10, r.Complete(all, Me).Number);
        Assert.Equal(1, r.Active(all, Me).Number);
    }

    [Fact]
    public void AGoneCurrent_GivesWayToTheNextPlaced()
    {
        var r = new RouteState();
        List<Ping> all = Wrapped();
        r.MakeCurrent(all.First(p => p.Number == 10));
        all.RemoveAll(p => p.Number == 10);
        Assert.Equal(1, r.Current(all, Me).Number);
    }

    [Fact]
    public void TheReachTest_CompletesInPlacementOrder()
    {
        var r = new RouteState();
        List<Ping> all = Wrapped();
        r.MakeCurrent(all.First(p => p.Number == 10));
        Ping done = r.Advance(all, Me, 10000, 0, 1000);
        Assert.Equal(10, done.Number);
        Assert.Equal(1, r.Current(all, Me).Number);
    }
}

public class LockedTopLineTests
{
    [Fact]
    public void WhileLocked_TheHudShowsOnlyTheTopLine_InItsPlace()
    {
        // The same lines as the full label (TGT, code, gap, range, balance), all blank but the top one.
        Assert.Equal("TGT\n \n\n\n \n ", PingLines.LockedHudText("TGT", hasPlayer: false));
        Assert.Equal("PNG\n \n \n\n\n \n ", PingLines.LockedHudText("PNG", hasPlayer: true));
        Assert.Equal(PingLines.HudText("TGT", null, "MBT", "4.7nm").Split('\n').Length,
            PingLines.LockedHudText("TGT", false).Split('\n').Length);
        Assert.Null(PingLines.LockedHudText(null, false));
    }

    [Fact]
    public void OnTheMap_TheLineFollowsTheGamesLockBox()
    {
        Assert.Equal(1, LockedTopLine.Alpha(lockTextsShown: true, lockBoxMasked: false));
        Assert.Equal(0.5, LockedTopLine.Alpha(lockTextsShown: true, lockBoxMasked: true));
        Assert.Equal(0, LockedTopLine.Alpha(lockTextsShown: false, lockBoxMasked: false));
    }

    [Fact]
    public void TheTopLine_StaysWhileLocked() => Assert.Equal("TGT", PingLines.TopLine(PingLookKind.EnemyUnit));
}

public class PanelLabelTests
{
    [Fact]
    public void TheButtons_HaveTheirFullNames()
    {
        Assert.Equal("PING ENTIRE TEAM", PanelLabels.PingEntireTeam);
        Assert.Equal("PING SOUNDS", PanelLabels.PingSounds);
        Assert.Equal("HIGHLIGHT OUTDATED CONTACTS", PanelLabels.HighlightOutdated);
        Assert.Equal("WINGMAN NAMES ON HUD", PanelLabels.WingmanNamesOnHud);
        foreach (string s in new[] { PanelLabels.PingEntireTeam, PanelLabels.PingSounds, PanelLabels.HighlightOutdated, PanelLabels.WingmanNamesOnHud })
            Assert.Equal(s.ToUpperInvariant(), s);
    }
}
