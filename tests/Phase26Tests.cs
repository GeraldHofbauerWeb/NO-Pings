using System.Collections.Generic;
using System.Linq;
using NOPings.Core;
using Xunit;

// Phase 26 (Seb, 2026-12-24): one active waypoint, waypoints on the map only, the reworked keys.
public class ActiveWaypointTests
{
    private const ulong Me = 1, Seb = 2, Ann = 3;

    private static Ping Wp(ulong owner, uint id, double created) =>
        new Ping(owner, id, PingKind.Waypoint, id * 10000, 0, 0, created, PingSource.Player, (int)id % 10, 9144);

    private static readonly List<Ping> Two = new List<Ping> { Wp(Me, 1, 1), Wp(Me, 2, 2), Wp(Seb, 11, 1), Wp(Seb, 12, 2) };

    private static List<uint> Marked(RouteState route, List<Ping> list) =>
        WaypointList.Rows(list, route, Me, id => "P" + id, null, m => "", a => "").Where(r => r.Current).Select(r => r.Waypoint.Id).ToList();

    [Fact]
    public void OnlyOneRow_IsMarked_AcrossAllRoutes()
    {
        var route = new RouteState();
        Assert.Equal(new uint[] { 1 }, Marked(route, Two));
        route.MakeCurrent(Two[3]);
        Assert.Equal(new uint[] { 12 }, Marked(route, Two));
        route.MakeCurrent(Two[1]);
        Assert.Equal(new uint[] { 2 }, Marked(route, Two));
    }

    [Fact]
    public void AWingmansRoute_PausesTheOwn_UntilItIsFinished()
    {
        var route = new RouteState();
        route.Active(Two, Me);
        route.MakeCurrent(Two[2]);
        // Over the own WP1: nothing happens while his route is the active one.
        Assert.Null(route.Advance(Two, Me, Two[0].X, 0, 100));
        Assert.Equal(11u, route.Advance(Two, Me, Two[2].X, 0, 100).Id);
        Assert.Equal(12u, route.Active(Two, Me).Id);
        Assert.Equal(12u, route.Complete(Two, Me).Id);
        // His route is finished: back to where the own one was.
        Assert.Equal(1u, route.Active(Two, Me).Id);
        Assert.False(route.IsDone(Two[0]));
    }

    [Fact]
    public void ANewWaypoint_DoesNotChangeTheActiveOne()
    {
        var route = new RouteState();
        route.MakeCurrent(Two[1]);
        List<Ping> more = Two.Concat(new[] { Wp(Me, 3, 3), Wp(Ann, 21, 4) }).ToList();
        Assert.Equal(2u, route.Active(more, Me).Id);
        // Also while a wingman's route is on.
        route.MakeCurrent(more[2]);
        Assert.Equal(11u, route.Active(more.Concat(new[] { Wp(Me, 4, 5) }).ToList(), Me).Id);
    }

    [Fact]
    public void ClickingADoneWaypoint_ReopensIt()
    {
        var route = new RouteState();
        route.Complete(Two, Me);
        Assert.True(route.IsDone(Two[0]));
        route.MakeCurrent(Two[0]);
        Assert.False(route.IsDone(Two[0]));
        Assert.Equal(1u, route.Active(Two, Me).Id);
    }

    [Fact]
    public void AWingmanWhoLeaves_GivesTheOwnRouteBack()
    {
        var route = new RouteState();
        route.MakeCurrent(Two[2]);
        Assert.Equal(1u, route.Active(Two.Where(p => p.Sender == Me).ToList(), Me).Id);
        Assert.Null(route.Active(new List<Ping>(), Me));
    }

    [Fact]
    public void OnlyTheLastPlaced_SetsTheValuesForNewOnes()
    {
        List<Ping> own = Two.Where(p => p.Sender == Me).ToList();
        Assert.False(WaypointEdit.IsLastPlaced(own[0], own));
        Assert.True(WaypointEdit.IsLastPlaced(own[1], own));
        Assert.True(WaypointEdit.IsLastPlaced(WaypointEdit.WithAltitude(own[1], null), own));
        Assert.False(WaypointEdit.IsLastPlaced(null, own));
    }
}

public class Phase26KeyTests
{
    private static BindingGroup Group(params (PingAction action, Binding binding)[] b) =>
        Assert.Single(BindingSet.Build(b.Select(x => new KeyValuePair<PingAction, Binding>(x.action, x.binding)), null));

    [Fact]
    public void Waypoints_ArePlacedOnTheMapOnly()
    {
        BindingGroup key = Group((PingAction.PlaceWaypoint, Binding.Direct("NOPingsWaypoint")));
        Assert.True(key.WorksIn(InputContext.Map));
        Assert.False(key.WorksIn(InputContext.Cockpit));
        Assert.False(key.WorksIn(InputContext.None));
    }

    [Theory]
    [InlineData(PingAction.Ping)]
    [InlineData(PingAction.GroundPing)]
    [InlineData(PingAction.UnpingLast)]
    [InlineData(PingAction.LockPings)]
    [InlineData(PingAction.ClearAll)]
    public void TheOtherKeys_WorkInTheCockpitToo(PingAction action)
    {
        BindingGroup key = Group((action, Binding.Direct("Some")));
        Assert.True(key.WorksIn(InputContext.Map));
        Assert.True(key.WorksIn(InputContext.Cockpit));
    }

    [Fact]
    public void OneChordForAWaypointAndAPing_StillPingsInTheCockpit() =>
        Assert.True(Group((PingAction.PlaceWaypoint, Binding.Direct("X", hold: true)), (PingAction.Ping, Binding.Direct("X"))).WorksIn(InputContext.Cockpit));

    [Fact]
    public void TheMapClicks_AreMapOnly()
    {
        Assert.False(Binding.Parse("Mod+Mouse0", k => false).WorksIn(InputContext.Cockpit));
        Assert.False(Binding.Parse("Mod+Mouse1", k => false).WorksIn(InputContext.Cockpit));
        Assert.True(Binding.Parse("Mod+Mouse1", k => false).WorksIn(InputContext.Map));
    }

    [Theory]
    [InlineData("Mod+Select, Mod+NOPingsMapClick", "Mod+Select, Mod+Mouse0")]
    [InlineData("Mod+NOPingsWaypointClick", "Mod+Mouse1")]
    [InlineData("Ctrl+P, Mod+NOPingsMapClick", "Ctrl+P, Mod+Mouse0")]
    [InlineData("Ctrl+P", "Ctrl+P")]
    [InlineData(null, null)]
    public void OldClickActions_BecomeTheirMouseButtons(string old, string expected) => Assert.Equal(expected, Binding.WithoutClickActions(old));

    [Theory]
    [InlineData(false, false, false, false, true)]
    // Bound already, given before (and removed on purpose), or the key is in use: nothing is added.
    [InlineData(true, false, false, false, false)]
    [InlineData(false, true, false, false, false)]
    [InlineData(false, false, false, true, false)]
    // "Restore defaults" offers it again, but never over another binding.
    [InlineData(false, true, true, false, true)]
    [InlineData(false, true, true, true, false)]
    public void DefaultKeys_AreGivenOnce_AndOnlyWhenFree(bool bound, bool applied, bool restore, bool taken, bool expected) =>
        Assert.Equal(expected, ModifierDefaults.GivesKey(bound, applied, restore, taken));
}
