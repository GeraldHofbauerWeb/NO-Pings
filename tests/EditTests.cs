using System.Collections.Generic;
using System.Linq;
using NOPings.Core;
using Xunit;

// Phase 8 (Seb, 2026-12-21): editing a waypoint from the WP list.
public class WaypointSelectionTests
{
    private const ulong Me = 1, Seb = 2;

    private static Ping Wp(ulong owner, uint id, int number = 1, double? alt = 9144) =>
        new Ping(owner, id, PingKind.Waypoint, id * 1000, 0, 0, number, PingSource.Player, number, alt);

    [Fact]
    public void AClick_Selects_AndASecondClickClears()
    {
        var s = new WaypointSelection();
        Ping wp = Wp(Me, 1);
        Assert.False(s.Any);
        Assert.True(s.Click(wp));
        Assert.True(s.IsSelected(wp));
        Assert.False(s.Click(wp));
        Assert.False(s.Any);
    }

    [Fact]
    public void AnotherRow_TakesTheSelection()
    {
        var s = new WaypointSelection();
        s.Click(Wp(Me, 1));
        Assert.True(s.Click(Wp(Seb, 2)));
        Assert.False(s.IsSelected(Wp(Me, 1)));
        Assert.True(s.IsSelected(Wp(Seb, 2)));
    }

    [Fact]
    public void TheSelection_IsByOwnerAndId()
    {
        var s = new WaypointSelection();
        s.Click(Wp(Me, 1));
        Assert.False(s.IsSelected(Wp(Seb, 1)));
        // The same waypoint with a new height is still the selected one.
        Assert.True(s.IsSelected(WaypointEdit.WithAltitude(Wp(Me, 1), null)));
    }

    [Fact]
    public void ADeletedOrClearedWaypoint_ClearsTheSelection()
    {
        var s = new WaypointSelection();
        Ping a = Wp(Me, 1), b = Wp(Me, 2, 2);
        s.Click(a);
        Assert.Same(a, s.Resolve(new List<Ping> { a, b }));
        Assert.Null(s.Resolve(new List<Ping> { b }));
        Assert.False(s.Any);
        // It does not come back with the waypoint.
        Assert.Null(s.Resolve(new List<Ping> { a, b }));
    }

    [Fact]
    public void ResolveGivesTheNewestCopy()
    {
        var s = new WaypointSelection();
        s.Click(Wp(Me, 1));
        Ping changed = WaypointEdit.WithAltitude(Wp(Me, 1), null);
        Assert.Same(changed, s.Resolve(new List<Ping> { changed }));
    }

    [Fact]
    public void OnlyWaypoints_AreSelected()
    {
        var s = new WaypointSelection();
        Assert.False(s.Click(new Ping(Me, 1, PingKind.Ground, 0, 0, 0, 0)));
        Assert.False(s.Click(new Ping(Me, 2, PingKind.Follow, 0, 0, 7, 0)));
        Assert.False(s.Click(null));
        Assert.False(s.Any);
    }
}

public class WaypointEditTests
{
    private const ulong Me = 1, Seb = 2;

    private static string NameOf(ulong id) => id == Seb ? "Seb" : "Player";

    private static Ping Wp(ulong owner, uint id, int number = 1, double? alt = 9144) =>
        new Ping(owner, id, PingKind.Waypoint, id * 1000, 0, 0, number, PingSource.Player, number, alt);

    [Fact]
    public void OnlyOwnWaypoints_CanBeChanged()
    {
        Assert.True(WaypointEdit.CanEdit(Wp(Me, 1), Me));
        Assert.False(WaypointEdit.CanEdit(Wp(Seb, 1), Me));
        Assert.False(WaypointEdit.CanEdit(Wp(Me, 1), 0));
        Assert.False(WaypointEdit.CanEdit(new Ping(Me, 1, PingKind.Ground, 0, 0, 0, 0), Me));
        Assert.False(WaypointEdit.CanEdit(null, Me));
    }

    [Fact]
    public void WithoutASelection_TheRowsShowTheNewOnes()
    {
        WaypointEditView v = WaypointEdit.View(null, Me, NameOf, imperial: true, newHeightIndex: 3, newRadius: 5556, new RouteState());
        Assert.Null(v.Target);
        Assert.True(v.Editable);
        Assert.Equal("New waypoints", v.Caption);
        Assert.Equal(3, v.HeightIndex);
        Assert.Equal(1, v.RadiusIndex);
    }

    [Fact]
    public void AnOwnSelection_ShowsItsOwnValues()
    {
        var route = new RouteState();
        Ping wp = Wp(Me, 4, 3, alt: 50000 * WaypointHeights.MetresPerFoot);
        route.SetRadius(wp, 1852);
        WaypointEditView v = WaypointEdit.View(wp, Me, NameOf, true, 3, 5556, route);
        Assert.Same(wp, v.Target);
        Assert.True(v.Editable);
        Assert.Equal("WP3", v.Caption);
        Assert.Equal(5, v.HeightIndex);
        Assert.Equal(0, v.RadiusIndex);
    }

    [Fact]
    public void AWingmansSelection_IsReadOnly()
    {
        // No radius line from him (a 0.6 wingman): his waypoint completes at our radius for new waypoints, and shows it.
        WaypointEditView v = WaypointEdit.View(Wp(Seb, 4, 2, alt: null), Me, NameOf, true, 3, 9260, new RouteState());
        Assert.False(v.Editable);
        Assert.Equal("WP2 Seb (read only)", v.Caption);
        Assert.Equal(0, v.HeightIndex);
        Assert.Equal(2, v.RadiusIndex);
    }

    [Fact]
    public void AHeightOfTheOtherUnitSystem_LightsNoButton()
    {
        // 9000 m (a metric wingman's 9k) is none of the imperial presets.
        Assert.Equal(-1, WaypointEdit.View(Wp(Seb, 1, alt: 9000), Me, NameOf, true, 3, 3704, new RouteState()).HeightIndex);
        Assert.Equal(3, WaypointEdit.View(Wp(Seb, 1, alt: 9000), Me, NameOf, false, 3, 3704, new RouteState()).HeightIndex);
    }

    [Fact]
    public void ANewHeight_ReplacesTheWaypointByItsId()
    {
        var book = new PingBook();
        var route = new RouteState();
        Ping wp1 = Wp(Me, 10, 1), wp2 = Wp(Me, 11, 2);
        book.Add(wp1, 0);
        book.Add(wp2, 0);
        route.SetRadius(wp1, 926);
        List<Ping> list = book.Of(Me).ToList();
        route.Advance(list, Me, wp1.X, wp1.Z, 3704);
        Ping changed = WaypointEdit.WithAltitude(wp2, null);
        Assert.Equal(AddResult.Replaced, book.Add(changed, 1));
        Ping now = book.Get(Me, 11);
        Assert.Null(now.Altitude);
        Assert.Equal(2, now.Number);
        Assert.Equal(wp2.X, now.X);
        Assert.Equal(wp2.Created, now.Created);
        Assert.Equal(2, book.Of(Me).Count);
        // The route state is by id: WP1 stays done, WP2 stays current, the radius stays.
        list = book.Of(Me).ToList();
        Assert.True(route.IsDone(wp1));
        Assert.Equal(11u, route.Current(list, Me).Id);
        Assert.Equal(926, route.RadiusOf(book.Get(Me, 10), 3704));
    }

    [Fact]
    public void ANewHeight_GoesOutAsAWaypointLine_WithTheSameIdAndNumber()
    {
        Ping changed = WaypointEdit.WithAltitude(Wp(Me, 10, 4, 9144), 3048);
        Assert.True(PingWire.TryDecode(PingWire.Encode(changed, 0), out WireMessage m, out string error), error);
        Assert.Equal(10u, m.Id);
        Assert.Equal(4, m.Number);
        Assert.Equal(3048, m.Altitude);
    }

    [Fact]
    public void Next_StepsTheSelectedRoute_ElseTheOwn()
    {
        Assert.Equal(Seb, WaypointEdit.NextOwner(Wp(Seb, 3), Me));
        Assert.Equal(Me, WaypointEdit.NextOwner(Wp(Me, 3), Me));
        Assert.Equal(Me, WaypointEdit.NextOwner(null, Me));
    }

    [Fact]
    public void UntickingAWaypoint_DeletesAnOwn_AndHidesAWingmans()
    {
        // 0.8.0 (Seb, 2026-12-21): the PNG rule for the WP list's checkmark.
        Assert.Equal(PingCheck.RemoveOwn, WaypointEdit.Check(Wp(Me, 1), Me, hiddenNow: false));
        Assert.Equal(PingCheck.Hide, WaypointEdit.Check(Wp(Seb, 1), Me, hiddenNow: false));
        Assert.Equal(PingCheck.Show, WaypointEdit.Check(Wp(Seb, 1), Me, hiddenNow: true));
    }

    [Fact]
    public void SetCurrent_TakesTheSelected_UnlessItIsCurrent()
    {
        Ping a = Wp(Me, 1), b = Wp(Me, 2, 2), his = Wp(Seb, 3);
        Assert.Same(b, WaypointEdit.SetCurrentTarget(b, a));
        Assert.Null(WaypointEdit.SetCurrentTarget(a, a));
        Assert.Null(WaypointEdit.SetCurrentTarget(null, a));
        // Routes are local: a wingman's waypoint can be made current on this side.
        Assert.Same(his, WaypointEdit.SetCurrentTarget(his, null));
    }

    [Theory]
    [InlineData(null, true, 0)]
    [InlineData(3048.0, true, 1)]
    [InlineData(15240.0, true, 5)]
    [InlineData(9000.0, true, -1)]
    [InlineData(9000.0, false, 3)]
    [InlineData(9144.2, true, 3)]
    public void HeightIndex_FindsThePreset(double? metres, bool imperial, int expected) =>
        Assert.Equal(expected, WaypointHeights.IndexOf(metres, imperial));

    [Theory]
    [InlineData(1852.4, 0)]
    [InlineData(5556, 1)]
    [InlineData(9260, 2)]
    [InlineData(14816, 3)]
    [InlineData(3704, -1)]
    [InlineData(926, -1)]
    public void RadiusIndex_FindsTheOffered(double metres, int expected) => Assert.Equal(expected, PanelChoices.RadiusIndex(metres));
}

public class WaypointRadiusTests
{
    private const ulong Me = 1, Seb = 2, Ann = 3;

    private static Ping Wp(ulong owner, uint id, int number, double x) =>
        new Ping(owner, id, PingKind.Waypoint, x, 0, 0, number, PingSource.Player, number, 9144);

    [Fact]
    public void AutoComplete_UsesTheWaypointsOwnRadius()
    {
        var route = new RouteState();
        var list = new List<Ping> { Wp(Me, 1, 1, 0), Wp(Me, 2, 2, 50000) };
        route.SetRadius(list[0], 926);
        // 1500 m away: inside the fallback 3704, outside its own 926.
        Assert.Null(route.Advance(list, Me, 1500, 0, 3704));
        Assert.Equal(1u, route.Advance(list, Me, 900, 0, 3704).Id);
    }

    [Fact]
    public void AWaypointWithoutItsOwnRadius_UsesTheFallback()
    {
        var route = new RouteState();
        var list = new List<Ping> { Wp(Seb, 1, 1, 0) };
        Assert.False(route.HasRadius(list[0]));
        Assert.Equal(3704, route.RadiusOf(list[0], 3704));
        Assert.Equal(1u, route.Advance(list, Seb, 3000, 0, 3704).Id);
    }

    [Fact]
    public void TheOwnersRadius_DecidesForHisWaypointOnTheReceiver()
    {
        var route = new RouteState();
        var list = new List<Ping> { Wp(Seb, 7, 1, 0) };
        route.SetRadius(Seb, 7, 5556);
        Assert.Equal(7u, route.Advance(list, Seb, 5000, 0, 926).Id);
    }

    [Fact]
    public void ARadius_GoesWithItsWaypoint()
    {
        var route = new RouteState();
        Ping a = Wp(Me, 1, 1, 0), b = Wp(Me, 2, 2, 0);
        route.SetRadius(a, 926);
        route.SetRadius(b, 1852);
        route.Prune(new List<Ping> { b });
        Assert.False(route.HasRadius(a));
        Assert.True(route.HasRadius(b));
        route.Clear();
        Assert.False(route.HasRadius(b));
    }

    [Fact]
    public void BadRadii_AreIgnored()
    {
        var route = new RouteState();
        Ping a = Wp(Me, 1, 1, 0);
        route.SetRadius(a, double.NaN);
        route.SetRadius(a, -1);
        route.SetRadius(null, 926);
        Assert.False(route.HasRadius(a));
    }

    private static FriendBook FriendsWith(ulong id)
    {
        var friends = new FriendBook();
        friends.Ask(id, 0);
        friends.OnAnswer(id, true);
        Assert.True(friends.IsFriend(id));
        return friends;
    }

    [Fact]
    public void AReceivedRadius_IsTakenFromAWingman_ForHisWaypoint()
    {
        var book = new PingBook();
        book.Add(Wp(Seb, 7, 1, 0), 0);
        book.Add(new Ping(Seb, 8, PingKind.Ground, 0, 0, 0, 0), 0);
        FriendBook friends = FriendsWith(Seb);
        Assert.Null(ShareRules.RejectRadius(Seb, 7, book, friends));
        Assert.Equal("no such waypoint", ShareRules.RejectRadius(Seb, 9, book, friends));
        Assert.Equal("not a waypoint", ShareRules.RejectRadius(Seb, 8, book, friends));
        Assert.Equal("not a wingman", ShareRules.RejectRadius(Ann, 7, book, friends));
    }

    [Fact]
    public void ARadiusLine_FromTheWire_FeedsTheRoute()
    {
        Assert.True(PingWire.TryDecode(PingWire.Radius(Seb, 7, 926), out WireMessage m, out _));
        var route = new RouteState();
        route.SetRadius(m.Sender, m.Id, m.Radius);
        Assert.Equal(926, route.RadiusOf(Wp(Seb, 7, 1, 0), 3704));
    }
}
