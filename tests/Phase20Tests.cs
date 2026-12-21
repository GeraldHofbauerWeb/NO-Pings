using NOPings.Core;
using Xunit;

// Phase 20 (Seb's 0.14.2 test, 2026-12-21): PNG rows like the TGT rows.
public class Phase20Tests
{
    [Fact]
    public void TheRightInset_TakesTheTgtTextsOwnMargin()
    {
        // The TGT distance text's rect ends 2 px before the row's edge, its text 8 px further in (TMP margin).
        Assert.Equal(10, RowEdges.RightInset(300, double.NaN, 298, 8), 6);
    }

    [Fact]
    public void TheRightInset_CountsFromTheVisibleEdge_WhenTheViewportCutsTheRow()
    {
        // The row reaches 12 px past the viewport: the TGT inset of 3 applies from the visible edge.
        Assert.Equal(15, RowEdges.RightInset(300, 288, 297, 0), 6);
        // A viewport wider than the row cuts nothing.
        Assert.Equal(3, RowEdges.RightInset(300, 320, 297, 0), 6);
    }

    [Fact]
    public void TheRightInset_StaysWithinTheTgtLimit()
    {
        Assert.Equal(RowInset.Most, RowEdges.RightInset(300, double.NaN, 250, 20), 6);
        Assert.Equal(0, RowEdges.RightInset(300, double.NaN, 305, -4), 6);
    }

    [Fact]
    public void TheLabel_StartsRightBehindTheIcon_WithTheRowsOwnGap()
    {
        // Checkbox ends at 30, icon from 36 to 60: the label starts at 66.
        Assert.Equal(66, RowEdges.AfterIcon(36, 60, 30), 6);
        // Without a checkbox: 4 px.
        Assert.Equal(64, RowEdges.AfterIcon(36, 60, null), 6);
        // The gap stays between 2 and 12.
        Assert.Equal(62, RowEdges.AfterIcon(31, 60, 30), 6);
        Assert.Equal(72, RowEdges.AfterIcon(80, 60, 30), 6);
    }

    [Fact]
    public void AnOutdatedRow_ReadsLikeTheTgtRow()
    {
        (string grid, string range) = PingRowText.Columns(true, "Hc76", "6.0nm");
        Assert.Equal("Seb | 0:41 | ? | 6.0nm", PingRowText.Line("Seb", "0:41", grid, range));
    }

    [Fact]
    public void TheOrder_IsSenderTimerGridRange()
    {
        (string grid, string range) = PingRowText.Columns(false, "Hc76", "4.7nm");
        Assert.Equal("You | 0:41 | Hc76 | 4.7nm", PingRowText.Line("You", "0:41", grid, range));
    }

    [Fact]
    public void WithoutAnAircraft_TheOutdatedRowKeepsOnlyTheQuestionMark()
    {
        (string grid, string range) = PingRowText.Columns(true, "Hc76", "");
        Assert.Equal("Seb | 0:41 | ?", PingRowText.Line("Seb", "0:41", grid, range));
    }
}
