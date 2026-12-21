using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using NOPings.Core;
using Xunit;

// Phase 13 (Seb, 2026-12-21): row info, columns that cannot overflow, titles that never shrink.
public class PingRowTextTests
{
    private static PingLabelLayout Layout(PingKind kind, PingLookKind side, string sender, string code) =>
        PingStyle.Layout(kind, side, sender, code, "4.7nm");

    [Fact]
    public void AUnitPing_ShowsItsCode_AGroundPing_NoMainLabel()
    {
        Assert.Equal("MBT", PingRowText.MainLabel(Layout(PingKind.Target, PingLookKind.EnemyUnit, "Seb", "MBT")));
        Assert.Equal("SAM R", PingRowText.MainLabel(Layout(PingKind.Target, PingLookKind.FriendlyUnit, "Seb", "SAM R")));
        Assert.Equal("", PingRowText.MainLabel(Layout(PingKind.Ground, PingLookKind.Ground, "Seb", null)));
        // A unit this client does not know: the sender is at the end already.
        Assert.Equal("", PingRowText.MainLabel(Layout(PingKind.Target, PingLookKind.UnknownUnit, "Seb", null)));
        Assert.Equal("", PingRowText.MainLabel(null));
    }

    [Fact]
    public void TheInfo_ReadsSenderGridRangeTime()
    {
        Assert.Equal("You | Hc76 | 4.7nm | 0:41", PingRowText.Line("You", "Hc76", "4.7nm", "0:41"));
        // Outside the grid (no label) and a commander ping without an end (no time).
        Assert.Equal("Commander | 4.7nm", PingRowText.Line("Commander", "", "4.7nm", ""));
    }

    [Fact]
    public void OwnPings_AreYou()
    {
        var book = new PingBook(new PingLimits(groundLifetime: 90, targetLifetime: 300));
        book.Add(new Ping(1, 1, PingKind.Ground, 3000, 4000, 0, 0), 0);
        book.Add(new Ping(2, 7, PingKind.Ground, 0, 1852, 0, 10), 10);
        List<PingRow> rows = PingList.Rows(book, 30, 1, p => (p.X, p.Z), id => "Sebastian the Long", (0, 0));
        Assert.Equal(new[] { "Sebastian the Long", "You" }, rows.Select(r => r.Sender));
    }
}

public class ColumnSampleTests
{
    // UnitConverter.DistanceReading as the 0.35 IL has it, for both systems.
    private static string Reading(double metres, bool imperial)
    {
        var c = CultureInfo.InvariantCulture;
        float d = (float)metres;
        if (!imperial)
        {
            if (d > 10000) return string.Format(c, "{0:F0}km", d * 0.001f);
            if (d > 1000) return string.Format(c, "{0:F1}km", d * 0.001f);
            return string.Format(c, "{0:F0}m", d);
        }
        float yards = d * 1.09361f;
        if (yards < 1000) return string.Format(c, "{0:F0}yd", yards);
        return string.Format(c, "{0:F1}nm", d * 0.000539957f);
    }

    [Fact]
    public void TheRangeSamples_CoverEveryFormOfTheGamesReading()
    {
        Assert.Equal(new[] { "914m", "10.0km", "28km", "150km" }, ColumnSamples.Range(m => Reading(m, false)));
        Assert.Equal(new[] { "1000yd", "5.4nm", "15.1nm", "81.0nm" }, ColumnSamples.Range(m => Reading(m, true)));
    }

    [Fact]
    public void TheTimeSamples_AreTheLongestLifetime() =>
        Assert.Equal(new[] { "5:00", "4:59" }, ColumnSamples.Time());

    [Fact]
    public void GridLabels_HaveFourCharacters() =>
        Assert.All(ColumnSamples.Grid(), g => Assert.Equal(4, g.Length));

    [Fact]
    public void TheHeightSamples_AreTheRowsOwnTexts()
    {
        Assert.Contains("GRD", ColumnSamples.Height(false));
        Assert.Contains("15k m", ColumnSamples.Height(false));
        Assert.Contains("12.3k m", ColumnSamples.Height(false));
        Assert.Contains("50k ft", ColumnSamples.Height(true));
        Assert.Contains("40.5k ft", ColumnSamples.Height(true));
        Assert.Contains("done", ColumnSamples.RangeOrDone(m => Reading(m, false)));
    }

    [Fact]
    public void SamplesUseTheWidestDigit() =>
        Assert.Equal("88.8nm", ColumnSamples.WithDigit("15.1nm", '8'));

    [Fact]
    public void AColumn_IsAsWideAsItsLongestValue()
    {
        // One unit per character: the samples' longest, unless a row shows a longer value now.
        Func<string, double> measure = s => s.Length;
        Assert.Equal(6, RowColumns.Width(measure, new[] { "4.7nm", "15.1nm" }, new[] { "0.5nm" }));
        Assert.Equal(7, RowColumns.Width(measure, new[] { "4.7nm", "15.1nm" }, new[] { "150.0nm", null, "" }));
        Assert.Equal(0, RowColumns.Width(measure, null, null));
    }
}

public class RowColumnLayoutTests
{
    private static RowSpace Space(double right) => new RowSpace { Left = 40, Right = right, Separator = 12, Gap = 6, SenderMin = 20 };
    private static readonly double[] Pings = { 40, 50, 30 };

    [Fact]
    public void TheGroup_IsLaidOutFromTheRightEdge()
    {
        RowLayout l = RowColumns.Lay(Space(400), 30, 25, Pings);
        Assert.Equal(400, l.Columns[2].Right, 3);
        Assert.Equal(370, l.Columns[2].X, 3);
        Assert.Equal(358, l.Separators[2].X, 3);
        Assert.Equal(308, l.Columns[1].X, 3);
        Assert.Equal(256, l.Columns[0].X, 3);
        Assert.Equal(244, l.Separators[0].X, 3);
        Assert.Equal(12, l.Separators[0].Width, 3);
        Assert.Equal(219, l.Sender.X, 3);
        Assert.Equal(25, l.Sender.Width, 3);
        Assert.Equal(40, l.Main.X, 3);
        Assert.Equal(173, l.Main.Width, 3);
        Assert.False(l.SenderCut);
        Assert.False(l.MainCut);
        // Nothing reaches past the right edge.
        Assert.True(l.Columns.All(c => c.Right <= 400 + 1e-6));
    }

    [Fact]
    public void ALongName_IsCutToItsShare()
    {
        RowLayout l = RowColumns.Lay(Space(400), 30, 200, Pings);
        Assert.True(l.SenderCut);
        Assert.Equal(RowColumns.SenderShare * 360, l.Sender.Width, 3);
        Assert.Equal(l.Separators[0].X, l.Sender.Right, 3);
        Assert.False(l.MainCut);
    }

    [Fact]
    public void AGroundPing_LetsTheSenderTakeTheRoomUpToItsShare()
    {
        RowLayout l = RowColumns.Lay(Space(300), 0, 200, Pings);
        // Room in front of the group: 300 - 156 - 40 = 104; the share of 260 is 104 too.
        Assert.Equal(104, l.Sender.Width, 3);
        Assert.Equal(40, l.Sender.X, 3);
    }

    [Fact]
    public void WhenRoomIsShort_TheSenderIsCutFirst_ThenTheMainLabel()
    {
        // 250 wide: the group starts at 94, 54 left in front of it.
        RowLayout fits = RowColumns.Lay(Space(250), 20, 200, Pings);
        Assert.True(fits.SenderCut);
        Assert.False(fits.MainCut);
        Assert.Equal(54 - 26, fits.Sender.Width, 3);

        RowLayout cut = RowColumns.Lay(Space(250), 30, 200, Pings);
        Assert.True(cut.SenderCut);
        Assert.Equal(20, cut.Sender.Width, 3);
        Assert.True(cut.MainCut);
        Assert.Equal(94 - 20 - 6 - 40, cut.Main.Width, 3);
    }

    [Fact]
    public void ASeparator_IsDrawnOnlyBetweenTwoFilledParts()
    {
        RowLayout l = RowColumns.Lay(Space(400), 30, 25, Pings, new[] { false, true, false });
        Assert.Equal(0, l.Separators[0].Width);
        Assert.Equal(0, l.Separators[1].Width);
        Assert.Equal(0, l.Separators[2].Width);
        // Empty columns keep their place, so the rows stay aligned.
        Assert.Equal(308, l.Columns[1].X, 3);
        RowLayout noSender = RowColumns.Lay(Space(400), 30, 0, Pings);
        Assert.Equal(0, noSender.Separators[0].Width);
        Assert.Equal(12, noSender.Separators[1].Width);
    }

    [Fact]
    public void AWaypointRow_HasNoSender()
    {
        RowLayout l = RowColumns.Lay(Space(400), 300, null, new double[] { 50, 50 });
        Assert.Equal(0, l.Sender.Width);
        Assert.Equal(0, l.Separators[0].Width);
        Assert.Equal(400 - 50 - 12 - 50 - 6 - 40, l.Main.Width, 3);
        Assert.True(l.MainCut);
    }

    [Fact]
    public void AWingRow_CutsItsNameAtTheRightEdge()
    {
        RowLayout l = RowColumns.Lay(Space(338), 500, null, null);
        Assert.Equal(298, l.Main.Width, 3);
        Assert.True(l.MainCut);
        Assert.Empty(l.Columns);
    }

    [Fact]
    public void ANarrowRow_NeverGetsNegativeWidths()
    {
        RowLayout l = RowColumns.Lay(Space(60), 30, 200, Pings);
        Assert.True(l.Main.Width >= 0 && l.Sender.Width >= 0);
        Assert.Equal(60, l.Columns[2].Right, 3);
    }
}

public class PanelTitleTests
{
    private static double Width(string s) => s.Length * 10;

    [Fact]
    public void TheLongTitle_StaysWhenItFitsAtTheTgtSize()
    {
        Assert.Equal("GROUP MANAGEMENT AND SETTINGS", PanelTitle.Pick("GROUP MANAGEMENT AND SETTINGS", "GROUP AND SETTINGS", Width, 290));
        Assert.Equal("GROUP AND SETTINGS", PanelTitle.Pick("GROUP MANAGEMENT AND SETTINGS", "GROUP AND SETTINGS", Width, 289));
        // Without a short form the title stays (and never shrinks).
        Assert.Equal("NO-PINGS", PanelTitle.Pick("NO-PINGS", null, Width, 10));
    }

    [Fact]
    public void NothingFits_WithoutAWidth()
    {
        Assert.False(PanelTitle.Fits(10, 0));
        Assert.True(PanelTitle.Fits(100, 100));
        Assert.False(PanelTitle.Fits(100.5, 100));
    }
}
