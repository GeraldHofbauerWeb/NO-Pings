using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using NOPings.Core;
using Xunit;

// Phase 15 (Seb, 2026-12-21): the 0.11.0 test points.
public class RowTextSizeTests
{
    [Fact]
    public void ADrawnTgtRow_Wins()
    {
        Assert.Equal(14, RowTextSize.Pick(14, 16, 28, 26, 1.2, out RowTextSize.Source s));
        Assert.Equal(RowTextSize.Source.DrawnTgtRow, s);
    }

    [Fact]
    public void WithoutOne_TheTemplateLaidOut_ThenTheStoredSize()
    {
        Assert.Equal(16, RowTextSize.Pick(null, 16, 28, 40, 1.2, out RowTextSize.Source a));
        Assert.Equal(RowTextSize.Source.LaidOutTemplate, a);
        Assert.Equal(18, RowTextSize.Pick(null, null, 18, 40, 1.2, out RowTextSize.Source b));
        Assert.Equal(RowTextSize.Source.Stored, b);
    }

    [Fact]
    public void TheSize_NeverExceedsTheRowHeight()
    {
        // A 28 pt stored size in a 26 px row with 1.3 px of line per point: 20 pt at most.
        Assert.Equal(20, RowTextSize.Pick(null, null, 28, 26, 1.3, out _), 6);
        // Unknown line height: no cap.
        Assert.Equal(28, RowTextSize.Pick(null, null, 28, 26, 0, out _), 6);
    }

    [Fact]
    public void TheDrawnSize_IsTheLargestShown()
    {
        Assert.Equal(15, RowTextSize.Drawn(new[] { 12.5, 15, 14 }));
        Assert.Null(RowTextSize.Drawn(new double[0]));
        Assert.Null(RowTextSize.Drawn(new[] { 0.0, double.NaN }));
    }
}

public class FilterBoxInsetTests
{
    [Fact]
    public void TheInsets_RunToTheTopmostAndFromTheLowestControl()
    {
        // The box from 0 to 120; RESET FILTER at 80-110, CLEAR TARGETS below it at 40-70.
        (double top, double bottom) = BoxInsets.Of(0, 120, new[] { (40.0, 70.0), (80.0, 110.0) });
        Assert.Equal(10, top, 6);
        Assert.Equal(40, bottom, 6);
    }

    [Fact]
    public void NoControls_NoInsets() => Assert.Equal((0.0, 0.0), BoxInsets.Of(0, 100, new (double, double)[0]));

    [Fact]
    public void TheRightInset_IsTheDistanceTextsToTheRowsEdge()
    {
        Assert.Equal(6, RowInset.Right(300, 294), 6);
        // A text that runs past the row gives no inset, a far one at most 30.
        Assert.Equal(0, RowInset.Right(300, 310), 6);
        Assert.Equal(30, RowInset.Right(300, 200), 6);
    }
}

public class UncutCodeTests
{
    private static RowSpace Space(double right) => new RowSpace { Left = 40, Right = right, Separator = 12, Gap = 6, SenderMin = 8, MainFixed = true };
    private static readonly double[] Pings = { 40, 50, 30 };

    [Fact]
    public void TheCode_IsNeverCut_TheSenderGivesWay()
    {
        // 250 wide: the group starts at 94, 54 left; the code takes 36 with its gap, the sender 18.
        RowLayout l = RowColumns.Lay(Space(250), 30, 200, Pings);
        Assert.False(l.MainCut);
        Assert.Equal(30, l.Main.Width, 6);
        Assert.True(l.SenderCut);
        Assert.Equal(18, l.Sender.Width, 6);
    }

    [Fact]
    public void TooLittleRoom_TheSenderGoesAltogether()
    {
        // 233 wide: 77 is where the group starts, 37 left, 1 after the code: less than "…" (8), so none.
        RowLayout l = RowColumns.Lay(Space(233), 30, 200, Pings);
        Assert.Equal(0, l.Sender.Width, 6);
        Assert.False(l.MainCut);
        Assert.True(l.Main.Width >= 30);
    }

    [Fact]
    public void WithRoom_NothingIsCut()
    {
        RowLayout l = RowColumns.Lay(Space(400), 30, 25, Pings);
        Assert.False(l.SenderCut);
        Assert.False(l.MainCut);
        Assert.Equal(25, l.Sender.Width, 6);
    }
}

public class GameDistanceTests
{
    private static string Reading(double m) => (m / 1852).ToString("F1", CultureInfo.InvariantCulture) + "nm";

    [Fact]
    public void TheDistance_Is3D_LikeFastMath()
    {
        Assert.Equal(5, GameDistance.Metres((0, 0, 0), (3, 4, 0)), 6);
        // Heights count: 9 km up over a point 12 km away is 15 km.
        Assert.Equal(15000, GameDistance.Metres((0, 9000, 0), (12000, 0, 0)), 6);
    }

    [Fact]
    public void AUnitPing_GoesToTheKnownPosition_ElseItsOwnPoint()
    {
        Assert.Equal((100.0, 50.0, 200.0), GameDistance.Target((100, 50, 200), (0, 0, 0)));
        Assert.Equal((1.0, 2.0, 3.0), GameDistance.Target(null, (1, 2, 3)));
    }

    [Fact]
    public void WithoutAnOwnAircraft_ThereIsNoRange()
    {
        Assert.Equal("", GameDistance.Reading(null, (1000, 0, 0), Reading));
        Assert.Equal("8.1nm", GameDistance.Reading((0, 9000, 0), (12000, 0, 0), Reading));
    }

    [Fact]
    public void TheLists_TakeTheGamesRange()
    {
        var book = new PingBook(new PingLimits(groundLifetime: 90, targetLifetime: 300));
        book.Add(new Ping(1, 1, PingKind.Ground, 3000, 4000, 0, 0), 0);
        List<PingRow> rows = PingList.Rows(book, 10, 1, p => (p.X, p.Z), id => "Seb", (0, 0), rangeOf: p => "2.7nm");
        Assert.Equal("2.7nm", rows[0].DistanceLabel);
        List<PingRow> none = PingList.Rows(book, 10, 1, p => (p.X, p.Z), id => "Seb", (0, 0), rangeOf: p => "");
        Assert.Equal("", none[0].DistanceLabel);
    }

    [Fact]
    public void TheReachTest_StaysHorizontal()
    {
        // A waypoint at 30k ft: an aircraft 900 m beside it, 9 km below, is within its 1 km radius.
        var route = new RouteState();
        var wp = new List<Ping> { new Ping(1, 10, PingKind.Waypoint, 0, 0, 0, 1, PingSource.Player, 1, 9144) };
        Assert.NotNull(route.Advance(wp, 1, 900, 0, 1000));
    }
}

public class OutdatedAirIconTests
{
    [Theory]
    // outdated, air, minimized, locked -> "?"
    [InlineData(true, true, false, false, true)]
    [InlineData(false, true, false, false, false)]
    [InlineData(true, false, false, false, false)]
    [InlineData(true, true, true, false, false)]
    [InlineData(true, true, false, true, false)]
    public void TheQuestionMark_OnlyOnAnUnlockedOutdatedAirContact(bool outdated, bool air, bool minimized, bool locked, bool shows) =>
        Assert.Equal(shows, OutdatedAirIcon.Shows(outdated, air, minimized, locked));
}
