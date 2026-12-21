using System;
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
        Assert.Null(r.Advance(route, Me, 1600, 0, 1500));
        Ping done = r.Advance(route, Me, 1400, 0, 1500);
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

public class StaleFadeTests
{
    [Fact]
    public void TheOutdatedDistance_IsTheGames()
    {
        // HUDUnitMarker.UpdateVisibility and MapToolTip call IsTargetPositionAccurate(unit, 20) (0.35 IL).
        Assert.Equal(20f, StaleFade.OutdatedMetres);
    }


    [Theory]
    [InlineData(true, true, false, true, false, true)]
    [InlineData(false, true, false, true, false, false)]
    [InlineData(true, false, false, true, false, false)]
    [InlineData(true, true, true, true, false, false)]
    [InlineData(true, true, false, false, false, false)]
    [InlineData(true, true, false, true, true, false)]
    public void OnlyUnseenUnselectedEnemies_Fade(bool enabled, bool enemy, bool selected, bool tracked, bool observed, bool expected) =>
        Assert.Equal(expected, StaleFade.Applies(enabled, enemy, selected, tracked, observed));

    [Theory]
    [InlineData(UnitKind.Aircraft, true, true)]
    [InlineData(UnitKind.GroundVehicle, true, true)]
    [InlineData(UnitKind.GroundVehicle, false, false)]
    [InlineData(UnitKind.Ship, true, true)]
    [InlineData(UnitKind.Missile, true, true)]
    [InlineData(UnitKind.Pilot, true, true)]
    [InlineData(UnitKind.Container, true, true)]
    [InlineData(UnitKind.Building, true, false)]
    [InlineData(UnitKind.Scenery, true, false)]
    [InlineData(UnitKind.Observer, true, false)]
    [InlineData(UnitKind.Other, true, true)]
    public void OnlyUnitsThatCanMove_Fade(UnitKind kind, bool vehicleMobile, bool expected)
    {
        Assert.Equal(expected, StaleFade.Moves(kind, vehicleMobile));
        Assert.Equal(expected, StaleFade.Applies(true, true, false, true, false, StaleFade.Moves(kind, vehicleMobile)));
    }

    [Fact]
    public void TheMobileFlag_CountsForGroundVehiclesOnly()
    {
        Assert.True(StaleFade.Moves(UnitKind.Aircraft, vehicleMobile: false));
        Assert.False(StaleFade.Moves(UnitKind.Building, vehicleMobile: true));
    }

    [Fact]
    public void AnOutdatedContact_IsALightRedBetweenGreyAndRed()
    {
        // Gerry (2026-12-20): "ein Rot zwischen Grau und Rot, light, nicht faden"; the vanilla theme's Map Icon Hostile
        // #FF140A (read from the game server) becomes #DF6A65.
        var hostile = (1.0, 0x14 / 255.0, 0x0A / 255.0);
        (double r, double g, double b) = StaleFade.Outdated(hostile);
        Assert.Equal(0xDF, (int)Math.Round(r * 255));
        Assert.Equal(0x6A, (int)Math.Round(g * 255));
        Assert.Equal(0x65, (int)Math.Round(b * 255));
        Assert.True(r > g && r > b, "still reads red");
        Assert.True(g > hostile.Item2 && b > hostile.Item3, "lighter and greyer than the hostile red");
    }

    [Fact]
    public void TheOutdatedColour_IsTheSameEveryTime() =>
        Assert.Equal(StaleFade.Outdated((1, 0.25, 0.2)), StaleFade.Outdated((1, 0.25, 0.2)));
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
    public void AFollowWaypoint_IsNotKept()
    {
        // Phase 9: retired; the book takes none, with or without its aircraft.
        var book = new PingBook();
        Assert.Equal(AddResult.Rejected, book.Add(new Ping(Me, 1, PingKind.Follow, 0, 0, 77, 0), 0));
        Assert.Equal(AddResult.Rejected, book.Add(new Ping(Me, 2, PingKind.Follow, 0, 0, 0, 0), 0));
        Assert.Empty(book.Of(Me));
    }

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

public class ClickFallbackTests
{
    [Fact]
    public void AClickAction_FallsBackToItsMouseButtonWithTheSameModifiers()
    {
        Binding action = Binding.Parse("Mod+" + ClickActions.Waypoint, k => false);
        Binding mouse = action.OnMouse(ClickActions.FallbackMouseButton(action.Trigger));
        Assert.Equal(TriggerKind.Mouse, mouse.Kind);
        Assert.Equal(1, mouse.MouseButton);
        Assert.Equal(Modifiers.Mod, mouse.Modifiers);
        // Mouse0 and Mouse1 act on the map only, like the actions they stand in for.
        Assert.True(mouse.WorksIn(InputContext.Map));
        Assert.False(mouse.WorksIn(InputContext.Cockpit));
    }

    [Fact]
    public void ABadButton_IsRefused() =>
        Assert.Throws<System.ArgumentOutOfRangeException>(() => Binding.Parse("Mod+Select", k => false).OnMouse(-1));

    [Fact]
    public void TheDefaultArrivalRadius_IsThreeNauticalMiles()
    {
        // 0.8.0 (Seb, 2026-12-21); 2 nm in 0.6-0.7.
        Assert.Equal(5556, RouteState.DefaultArrivalRadius, 6);
        Assert.Contains(RouteState.DefaultArrivalRadius, PanelChoices.ArrivalRadii);
    }
}

public class WaypointListTests
{
    private const ulong Me = 1, Seb = 2, Ann = 3;

    private static string NameOf(ulong id) => id == Seb ? "Seb" : id == Ann ? "Ann" : "Player";

    private static Ping Wp(ulong owner, uint id, int number, double x, double? alt = 9144) =>
        new Ping(owner, id, PingKind.Waypoint, x, 0, 0, number, PingSource.Player, number, alt);

    private static Ping Follow(ulong owner, uint id, double x) => new Ping(owner, id, PingKind.Follow, x, 0, 77, 0);

    private static List<WaypointRow> Rows(IEnumerable<Ping> list, RouteState route, (double, double)? viewer = null) =>
        WaypointList.Rows(list, route, Me, NameOf, viewer ?? (0, 0), m => ((int)m) + "m", a => a.HasValue ? ((int)a.Value) + "m" : "GRD");

    [Fact]
    public void Titles_NameTheWingman()
    {
        Assert.Equal("WP2", WaypointList.Title(Wp(Me, 1, 2, 0), Me, NameOf));
        Assert.Equal("WP2 Seb", WaypointList.Title(Wp(Seb, 1, 2, 0), Me, NameOf));
    }

    [Fact]
    public void OwnRouteFirst_ThenWingmenByName_AndNoFollowRow()
    {
        var list = new List<Ping> { Wp(Seb, 20, 1, 0), Wp(Me, 11, 2, 0), Follow(Seb, 30, 0), Wp(Ann, 40, 1, 0), Wp(Me, 10, 1, 0) };
        List<WaypointRow> rows = Rows(list, new RouteState());
        Assert.Equal(new[] { "WP1", "WP2", "WP1 Ann", "WP1 Seb" }, rows.Select(r => r.Title));
        Assert.Equal(new[] { true, true, false, false }, rows.Select(r => r.Own));
    }

    [Fact]
    public void TheCurrentOfEachRoute_IsMarked()
    {
        var route = new RouteState();
        var list = new List<Ping> { Wp(Me, 10, 1, 0), Wp(Me, 11, 2, 5000), Wp(Seb, 20, 1, 0), Wp(Seb, 21, 2, 9000) };
        route.Advance(list, Me, 0, 0, 1500);
        List<WaypointRow> rows = Rows(list, route);
        Assert.Equal(new[] { false, true, true, false }, rows.Select(r => r.Current));
        Assert.Equal(new[] { true, false, false, false }, rows.Select(r => r.Done));
    }

    [Fact]
    public void HiddenRows_StayInTheList()
    {
        var route = new RouteState();
        var list = new List<Ping> { Wp(Me, 10, 1, 0), Wp(Me, 11, 2, 5000) };
        route.SetVisible(list[0], false);
        List<WaypointRow> rows = Rows(list, route);
        Assert.Equal(2, rows.Count);
        Assert.True(rows[0].Hidden);
        Assert.False(rows[0].Current);
        Assert.True(rows[1].Current);
    }

    [Fact]
    public void RangeAndHeight_UseTheGivenReadings()
    {
        var list = new List<Ping> { Wp(Me, 10, 1, 3000), Wp(Me, 11, 2, 0, null) };
        List<WaypointRow> rows = WaypointList.Rows(list, new RouteState(), Me, NameOf, (0, 4000), m => ((int)m) + "m",
            a => a.HasValue ? "30k ft" : "GRD", p => (p.X, p.Z));
        Assert.Equal("5000m", rows[0].Range);
        Assert.Equal("30k ft", rows[0].Height);
        Assert.Equal("GRD", rows[1].Height);
    }

    [Fact]
    public void WithoutAViewer_TheRangeIsEmpty()
    {
        List<WaypointRow> rows = WaypointList.Rows(new[] { Wp(Me, 10, 1, 3000) }, new RouteState(), Me, NameOf, null, m => "x", a => "h");
        Assert.Equal("", rows[0].Range);
    }

    [Fact]
    public void PingsAreLeftOut() =>
        Assert.Empty(Rows(new[] { new Ping(Me, 1, PingKind.Ground, 0, 0, 0, 0) }, new RouteState()));
}

public class ClearButtonTests
{
    [Fact]
    public void WithoutOwnWaypoints_ItIsDisabled()
    {
        var b = new ClearButton();
        Assert.Equal(ClearButtonMode.Disabled, b.Mode(0, 0, 10));
        Assert.Equal(ClearClick.Nothing, b.Click(0, 0, 10));
        Assert.Equal("Clear waypoints", b.Label(0, 0, 10));
    }

    [Fact]
    public void DoneWaypoints_GoWithOneClick()
    {
        var b = new ClearButton();
        Assert.Equal("Clear done (2)", b.Label(2, 5, 10));
        Assert.Equal(ClearClick.RemoveDone, b.Click(2, 5, 10));
        // No confirmation step afterwards: the next click with done ones left removes them again.
        Assert.Equal(ClearClick.RemoveDone, b.Click(1, 3, 10.1));
    }

    [Fact]
    public void ClearAll_NeedsASecondClickWithinThreeSeconds()
    {
        var b = new ClearButton();
        Assert.Equal("Clear all (3)", b.Label(0, 3, 10));
        Assert.Equal(ClearClick.Armed, b.Click(0, 3, 10));
        Assert.Equal(ClearButtonMode.ConfirmAll, b.Mode(0, 3, 12));
        Assert.Equal("Click again to clear all", b.Label(0, 3, 12));
        Assert.Equal(ClearClick.RemoveAll, b.Click(0, 3, 12.9));
        Assert.Equal(ClearButtonMode.ClearAll, b.Mode(0, 3, 13));
    }

    [Fact]
    public void TheQuestion_RevertsAfterThreeSeconds()
    {
        var b = new ClearButton();
        b.Click(0, 3, 10);
        Assert.Equal(ClearButtonMode.ClearAll, b.Mode(0, 3, 13.1));
        // A late second click asks again instead of clearing.
        Assert.Equal(ClearClick.Armed, b.Click(0, 3, 13.2));
    }

    [Fact]
    public void AWaypointGettingDone_CancelsTheQuestion()
    {
        var b = new ClearButton();
        b.Click(0, 3, 10);
        Assert.Equal(ClearButtonMode.ClearDone, b.Mode(1, 3, 11));
        Assert.Equal(ClearClick.RemoveDone, b.Click(1, 3, 11.5));
        // Back to no done ones: the question starts over.
        Assert.Equal(ClearButtonMode.ClearAll, b.Mode(0, 2, 12));
    }

    [Fact]
    public void LosingTheLastWaypoint_CancelsTheQuestion()
    {
        var b = new ClearButton();
        b.Click(0, 1, 10);
        Assert.Equal(ClearButtonMode.Disabled, b.Mode(0, 0, 11));
        Assert.Equal(ClearButtonMode.ClearAll, b.Mode(0, 1, 11.5));
    }
}

public class WingmanInfoTests
{
    [Theory]
    [InlineData(TooltipMode.None, WingmanDisplay.Nothing)]
    [InlineData(TooltipMode.Info, WingmanDisplay.GameTooltip)]
    [InlineData(TooltipMode.Ammo, WingmanDisplay.GameTooltip)]
    [InlineData(TooltipMode.Order, WingmanDisplay.NameOnly)]
    public void TheGamesTooltipMode_DecidesWhatAWingmanShows(TooltipMode mode, WingmanDisplay expected) =>
        Assert.Equal(expected, WingmanInfo.DisplayFor((int)mode));

    [Fact]
    public void AnUnknownMode_ShowsNothing() => Assert.Equal(WingmanDisplay.Nothing, WingmanInfo.DisplayFor(9));

    [Theory]
    [InlineData(WingmanDisplay.GameTooltip, true, true, true, false, true)]
    [InlineData(WingmanDisplay.NameOnly, true, true, true, false, true)]
    [InlineData(WingmanDisplay.Nothing, true, true, true, false, false)]
    [InlineData(WingmanDisplay.GameTooltip, false, true, true, false, false)]
    [InlineData(WingmanDisplay.GameTooltip, true, false, true, false, false)]
    [InlineData(WingmanDisplay.GameTooltip, true, true, false, false, false)]
    [InlineData(WingmanDisplay.GameTooltip, true, true, true, true, false)]
    public void TheInfo_ShowsForOnlineWingmenOnTheOpenMap(WingmanDisplay display, bool maximized, bool online, bool icon, bool hovered, bool expected) =>
        Assert.Equal(expected, WingmanInfo.Shows(display, maximized, online, icon, hovered));

    [Fact]
    public void TheDirectWaypointAction_IsNotMapOnly()
    {
        // "Place waypoint" (no modifier, for HOTAS and extra buttons) works in the cockpit too; only the click actions
        // are map-only.
        Assert.False(ClickActions.IsMapOnly("NOPingsWaypoint"));
        Assert.True(Binding.Direct("NOPingsWaypoint").WorksIn(InputContext.Cockpit));
        Assert.True(Binding.Direct("NOPingsWaypoint").WorksIn(InputContext.Map));
    }
}

public class Phase6Tests
{
    [Theory]
    [InlineData(0, true)]
    [InlineData(1, true)]
    [InlineData(2, false)]
    [InlineData(3, false)]
    public void AnOldConfig_IsResetToTeamOffOnce(int marker, bool reset) => Assert.Equal(reset, TeamDefault.NeedsReset(marker));

    [Fact]
    public void TheTabs_HaveTheirOwnButtons()
    {
        // Phase 10 (Seb, 2026-12-21): left PNG 4 and WING 5, right WP 4; 3 and the right 5 stay empty.
        Assert.Equal(4, PanelButtons.Png);
        Assert.Equal(5, PanelButtons.Wing);
        Assert.Equal(4, PanelButtons.Wp);
        Assert.Equal(new[] { 4, 5, 3 }, PanelButtons.Plan(PanelButtons.Png));
        Assert.Equal(new[] { 5, 3, 4 }, PanelButtons.Plan(PanelButtons.Wing));
        Assert.Equal(new[] { 3, 4, 5 }, PanelButtons.Plan(3));
    }

    [Fact]
    public void ATakenButton_FallsBackToTheNextFree()
    {
        // PNG takes 4, then WING finds 5; were 4 ever the game's, PNG would take 5 and WING 3.
        var taken = new HashSet<int>();
        int png = PanelButtons.FirstFree(PanelButtons.Plan(PanelButtons.Png), i => !taken.Contains(i));
        taken.Add(png);
        int wing = PanelButtons.FirstFree(PanelButtons.Plan(PanelButtons.Wing), i => !taken.Contains(i));
        Assert.Equal((4, 5), (png, wing));
        taken = new HashSet<int> { 4 };
        png = PanelButtons.FirstFree(PanelButtons.Plan(PanelButtons.Png), i => !taken.Contains(i));
        taken.Add(png);
        wing = PanelButtons.FirstFree(PanelButtons.Plan(PanelButtons.Wing), i => !taken.Contains(i));
        Assert.Equal((5, 3), (png, wing));
        Assert.Equal(-1, PanelButtons.FirstFree(PanelButtons.Plan(PanelButtons.Wp), i => false));
    }

    [Theory]
    [InlineData(true, false, true)]
    [InlineData(true, true, false)]
    [InlineData(false, false, false)]
    public void TheWingmanColour_LeavesSelectedIconsAlone(bool wingman, bool selected, bool expected) =>
        Assert.Equal(expected, WingmanColour.Applies(wingman, selected));

    [Fact]
    public void TheWingmanColour_IsCyanUnlessConfigured()
    {
        Assert.Equal(((byte)0, (byte)255, (byte)255), WingmanColour.Parse(WingmanColour.Default));
        Assert.Equal(((byte)0x12, (byte)0x34, (byte)0xAB), WingmanColour.Parse(" #1234ab "));
        Assert.Equal(((byte)0, (byte)255, (byte)255), WingmanColour.Parse("cyan"));
        Assert.Equal(((byte)0, (byte)255, (byte)255), WingmanColour.Parse(null));
    }

    [Theory]
    [InlineData(true, "?", true)]
    [InlineData(true, "? | 12km", true)]
    [InlineData(true, "C4 | 12km", false)]
    [InlineData(false, "?", false)]
    [InlineData(true, "", false)]
    [InlineData(true, null, false)]
    public void UnknownHostileRows_AreTinted(bool hostile, string text, bool expected) => Assert.Equal(expected, TargetRows.Tinted(hostile, text));
}
