using System.Collections.Generic;
using System.Linq;
using NOPings.Core;
using Xunit;

public class RouteStateTests
{
    private const ulong Me = 1, Seb = 2;

    private static Ping Wp(ulong owner, uint id, int number, double x, double z = 0) =>
        new Ping(owner, id, PingKind.Waypoint, x, z, 0, number, PingSource.Player, number, 9144);

    private static List<Ping> Route() => new List<Ping> { Wp(Me, 10, 1, 0), Wp(Me, 11, 2, 10000), Wp(Me, 12, 3, 20000), Wp(Seb, 5, 1, 50000) };

    [Fact]
    public void TheFirstWaypoint_IsCurrent()
    {
        var r = new RouteState();
        Assert.Equal(1, r.Current(Route(), Me).Number);
        Assert.Equal(5u, r.Current(Route(), Seb).Id);
        Assert.Null(r.Current(Route(), 99));
    }

    [Fact]
    public void Order_IsByNumberWhateverTheListOrder()
    {
        List<Ping> shuffled = Route().AsEnumerable().Reverse().ToList();
        Assert.Equal(new[] { 1, 2, 3 }, RouteState.Ordered(shuffled, Me).Select(p => p.Number));
    }

    [Fact]
    public void FlyingNear_CompletesAndMovesOn()
    {
        var r = new RouteState();
        List<Ping> route = Route();
        Assert.Null(r.Advance(route, Me, 1600, 0, RouteState.DefaultArrivalRadius));
        Ping done = r.Advance(route, Me, 1400, 0, RouteState.DefaultArrivalRadius);
        Assert.Equal(1, done.Number);
        Assert.True(r.IsDone(done));
        Assert.Equal(2, r.Current(route, Me).Number);
    }

    [Fact]
    public void Height_IsIgnored()
    {
        var r = new RouteState();
        // The aircraft is right above WP1, whatever its height: horizontal distance 0.
        Assert.NotNull(r.Advance(Route(), Me, 0, 0, 1500));
    }

    [Fact]
    public void OnlyTheCurrent_Completes()
    {
        var r = new RouteState();
        // Near WP3 while WP1 is current: nothing happens.
        Assert.Null(r.Advance(Route(), Me, 20000, 0, 1500));
        Assert.Equal(1, r.Current(Route(), Me).Number);
    }

    [Fact]
    public void AFinishedRoute_HasNoCurrent()
    {
        var r = new RouteState();
        List<Ping> route = Route();
        r.Advance(route, Me, 0, 0, 1500);
        r.Advance(route, Me, 10000, 0, 1500);
        r.Advance(route, Me, 20000, 0, 1500);
        Assert.Null(r.Current(route, Me));
    }

    [Fact]
    public void DeletingTheCurrent_MakesTheNextCurrent()
    {
        var r = new RouteState();
        List<Ping> route = Route();
        r.Advance(route, Me, 0, 0, 1500);
        Assert.Equal(2, r.Current(route, Me).Number);
        route.RemoveAll(p => p.Sender == Me && p.Number == 2);
        Assert.Equal(3, r.Current(route, Me).Number);
    }

    [Fact]
    public void DeletingTheLastCurrent_FallsBackToTheFirstOpen()
    {
        var r = new RouteState();
        List<Ping> route = Route();
        r.MakeCurrent(route.Single(p => p.Number == 3 && p.Sender == Me));
        route.RemoveAll(p => p.Sender == Me && p.Number == 3);
        Assert.Equal(1, r.Current(route, Me).Number);
    }

    [Fact]
    public void Clicking_MakesAWaypointCurrentAndReopensIt()
    {
        var r = new RouteState();
        List<Ping> route = Route();
        r.Advance(route, Me, 0, 0, 1500);
        Ping wp1 = route[0];
        Assert.True(r.IsDone(wp1));
        r.MakeCurrent(wp1);
        Assert.False(r.IsDone(wp1));
        Assert.Equal(1, r.Current(route, Me).Number);
        r.MakeCurrent(route[2]);
        Assert.Equal(3, r.Current(route, Me).Number);
    }

    [Fact]
    public void HiddenWaypoints_AreSkipped()
    {
        var r = new RouteState();
        List<Ping> route = Route();
        r.SetVisible(route[0], false);
        Assert.Equal(2, r.Current(route, Me).Number);
        r.SetVisible(route[1], false);
        Assert.Equal(3, r.Current(route, Me).Number);
        r.SetVisible(route[0], true);
        Assert.Equal(3, r.Current(route, Me).Number);
    }

    [Fact]
    public void RoutesAreIndependent()
    {
        var r = new RouteState();
        List<Ping> route = Route();
        r.Advance(route, Me, 0, 0, 1500);
        Assert.Equal(1, r.Current(route, Seb).Number);
        Assert.NotNull(r.Advance(route, Seb, 50000, 0, 1500));
        Assert.Equal(2, r.Current(route, Me).Number);
    }

    [Fact]
    public void Prune_ForgetsGoneWaypoints()
    {
        var r = new RouteState();
        List<Ping> route = Route();
        r.Advance(route, Me, 0, 0, 1500);
        r.Prune(route.Skip(1));
        Assert.False(r.IsDone(route[0]));
    }

    [Fact]
    public void Numbers_CountOnAndRestartAfterAllAreDeleted()
    {
        Assert.Equal(1, RouteState.NextNumber(new Ping[0]));
        List<Ping> route = Route().Where(p => p.Sender == Me).ToList();
        Assert.Equal(4, RouteState.NextNumber(route));
        route.RemoveAt(1);
        Assert.Equal(4, RouteState.NextNumber(route));
        route.RemoveAt(1);
        Assert.Equal(2, RouteState.NextNumber(route));
    }
}

public class WaypointHeightTests
{
    [Fact]
    public void ThirtyThousandFeet_IsTheDefault()
    {
        Assert.Equal("30k", WaypointHeights.Label(WaypointHeights.DefaultIndex, imperial: true));
        Assert.Equal(9144, WaypointHeights.Metres(WaypointHeights.DefaultIndex, imperial: true).Value, 6);
        Assert.Equal(9000, WaypointHeights.Metres(WaypointHeights.DefaultIndex, imperial: false).Value, 6);
    }

    [Fact]
    public void Ground_HasNoHeight()
    {
        Assert.Null(WaypointHeights.Metres(0, true));
        Assert.Equal("GRD", WaypointHeights.Label(0, false));
        Assert.Equal("GRD", WaypointHeights.ShortLabel(null, true));
    }

    [Fact]
    public void TheLabels_FollowTheUnitSystem()
    {
        Assert.Equal(new[] { "GRD", "10k", "20k", "30k", "40k", "50k" }, Enumerable.Range(0, 6).Select(i => WaypointHeights.Label(i, true)));
        Assert.Equal(new[] { "GRD", "3k", "6k", "9k", "12k", "15k" }, Enumerable.Range(0, 6).Select(i => WaypointHeights.Label(i, false)));
    }

    [Fact]
    public void ShortLabels_ForPresetsOnly()
    {
        Assert.Equal("30k ft", WaypointHeights.ShortLabel(9144, true));
        Assert.Equal("9k m", WaypointHeights.ShortLabel(9000, false));
        // A metric wingman's 9 km on an imperial client is no preset there.
        Assert.Null(WaypointHeights.ShortLabel(9000, true));
    }

    [Fact]
    public void OutOfRange_IsClamped()
    {
        Assert.Equal("50k", WaypointHeights.Label(42, true));
        Assert.Null(WaypointHeights.Metres(-3, true));
    }
}

public class StaleContactTests
{
    [Theory]
    [InlineData(true, true, false, true, false, true)]
    [InlineData(false, true, false, true, false, false)]
    [InlineData(true, false, false, true, false, false)]
    [InlineData(true, true, true, true, false, false)]
    [InlineData(true, true, false, false, false, false)]
    [InlineData(true, true, false, true, true, false)]
    public void OnlyUnseenUnselectedEnemies_TakeTheFactionColour(bool enabled, bool enemy, bool selected, bool tracked, bool observed, bool expected) =>
        Assert.Equal(expected, StaleContacts.UseFactionColour(enabled, enemy, selected, tracked, observed));
}

public class WaypointBookTests
{
    private const ulong Me = 1;

    private static Ping Wp(uint id, int number) => new Ping(Me, id, PingKind.Waypoint, 0, 0, 0, id, PingSource.Player, number, null);

    [Fact]
    public void Waypoints_NeverExpire()
    {
        var book = new PingBook();
        book.Add(Wp(1, 1), 0);
        Assert.Empty(book.Sweep(1e9));
        Assert.True(double.IsPositiveInfinity(book.ExpiresAt(book.Of(Me)[0])));
    }

    [Fact]
    public void PingsAndWaypoints_HaveTheirOwnCaps()
    {
        var book = new PingBook(new PingLimits(maxPerSender: 2, maxWaypoints: 3));
        for (uint i = 1; i <= 4; i++) book.Add(Wp(i, (int)i), 0);
        for (uint i = 10; i <= 12; i++) book.Add(new Ping(Me, i, PingKind.Ground, 0, 0, 0, i), 20);
        Assert.Equal(new uint[] { 2, 3, 4 }, book.Snapshot(20, PingCategory.Waypoint).Select(p => p.Id));
        Assert.Equal(new uint[] { 11, 12 }, book.Snapshot(20, PingCategory.Ping).Select(p => p.Id));
    }

    [Fact]
    public void OneFollowWaypoint_PerSender()
    {
        var book = new PingBook();
        book.Add(new Ping(Me, 1, PingKind.Follow, 0, 0, 77, 0), 0);
        book.Add(new Ping(Me, 2, PingKind.Follow, 0, 0, 77, 1), 1, out Ping dropped);
        Assert.Equal(1u, dropped.Id);
        Assert.Single(book.Of(Me));
    }

    [Fact]
    public void AFollowWaypointNeedsAUnit() =>
        Assert.Equal(AddResult.Rejected, new PingBook().Add(new Ping(Me, 1, PingKind.Follow, 0, 0, 0, 0), 0));

    [Fact]
    public void UnpingAndClearPings_LeaveWaypoints()
    {
        var book = new PingBook();
        book.Add(Wp(1, 1), 0);
        book.Add(new Ping(Me, 2, PingKind.Ground, 0, 0, 0, 1), 1);
        book.Add(Wp(3, 2), 2);
        Assert.Equal(2u, book.RemoveLast(Me).Id);
        Assert.Null(book.RemoveLast(Me));
        book.Add(new Ping(Me, 4, PingKind.Ground, 0, 0, 0, 3), 3);
        Assert.Equal(1, book.Clear(Me, PingCategory.Ping));
        Assert.Equal(2, book.Of(Me).Count);
        Assert.Equal(2, book.Clear(Me, PingCategory.Waypoint));
    }

    [Fact]
    public void ThePingList_LeavesWaypointsOut()
    {
        var book = new PingBook();
        book.Add(Wp(1, 1), 0);
        book.Add(new Ping(Me, 2, PingKind.Ground, 0, 0, 0, 0), 0);
        Assert.Single(PingList.Rows(book, 1, Me, p => (p.X, p.Z), id => "", null));
    }

    [Fact]
    public void Names_AreWpAndNumber()
    {
        Assert.Equal("WP7", Wp(1, 7).Name);
        Assert.Equal("Follow", new Ping(Me, 1, PingKind.Follow, 0, 0, 3, 0).Name);
        Assert.Equal("", new Ping(Me, 1, PingKind.Ground, 0, 0, 0, 0).Name);
    }
}

public class ClickActionTests
{
    [Fact]
    public void TheClickActions_AreMapOnly()
    {
        Binding ping = Binding.Parse("Mod+" + ClickActions.MapPing, k => false);
        Binding wp = Binding.Parse("Mod+" + ClickActions.Waypoint, k => false);
        Assert.True(ping.WorksIn(InputContext.Map));
        Assert.False(ping.WorksIn(InputContext.Cockpit));
        Assert.False(wp.WorksIn(InputContext.Cockpit));
        Assert.True(Binding.Parse("Mod+Select", k => false).WorksIn(InputContext.Cockpit));
    }

    [Fact]
    public void TheFallbackButtons_AreLeftAndRight()
    {
        Assert.Equal(0, ClickActions.FallbackMouseButton(ClickActions.MapPing));
        Assert.Equal(1, ClickActions.FallbackMouseButton(ClickActions.Waypoint));
        Assert.Equal(-1, ClickActions.FallbackMouseButton("Select"));
    }
}
