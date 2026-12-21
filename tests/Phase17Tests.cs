using NOPings.Core;
using Xunit;

// Phase 17 (Seb, 2026-12-21): outdated pings without a range; no flash, a TGT / PNG line; box-only map pings.
public class PingTopLineTests
{
    [Theory]
    [InlineData(PingLookKind.EnemyUnit, false, "TGT")]
    [InlineData(PingLookKind.FriendlyUnit, false, "PNG")]
    [InlineData(PingLookKind.Ground, false, null)]
    [InlineData(PingLookKind.UnknownUnit, false, null)]
    [InlineData(PingLookKind.EnemyUnit, true, null)]
    [InlineData(PingLookKind.FriendlyUnit, true, null)]
    public void TheTopLine_PerKind(PingLookKind kind, bool locked, string expected) =>
        Assert.Equal(expected, PingLines.TopLine(kind, locked));

    [Fact]
    public void TheHudLabel_KeepsTheGamesLayout()
    {
        // The game: "code\n\n\nrange"; ours: the top line above, one blank line below to balance it.
        Assert.Equal("TGT\nMBT\n\n\n4.7nm\n ", PingLines.HudText("TGT", null, "MBT", "4.7nm"));
        Assert.Equal("PNG\nSeb\nFS-20\n\n\n12km\n ", PingLines.HudText("PNG", "Seb", "FS-20", "12km"));
        // Without a top line (a ground ping) the game's text alone.
        Assert.Equal("Seb\n\n\n4.7nm", PingLines.HudText(null, null, "Seb", "4.7nm"));
    }

    [Fact]
    public void AnOutdatedContact_KeepsItsLinesInPlace()
    {
        string withRange = PingLines.HudText("TGT", null, "MBT", "4.7nm");
        string without = PingLines.HudText("TGT", null, "MBT", null);
        Assert.Equal("TGT\nMBT\n\n\n \n ", without);
        Assert.Equal(withRange.Split('\n').Length, without.Split('\n').Length);
    }

    [Fact]
    public void AtAnEdgeArrow_TheTopLineAboveTheOneLine()
    {
        Assert.Equal("TGT\nMBT 7.3nm", PingLines.EdgeText("TGT", "MBT", "7.3nm"));
        Assert.Equal("PNG\nAPC", PingLines.EdgeText("PNG", "APC", null));
        Assert.Equal("MBT 7.3nm", PingLines.EdgeText(null, "MBT", "7.3nm"));
    }
}

public class OutdatedRangeTests
{
    [Fact]
    public void TheMap_ReadsRngDash_LikeTheGamesLockBox()
    {
        Assert.Equal("RNG -", PingRange.Map(false, "4.7nm"));
        Assert.Equal("RNG -", PingRange.Map(false, ""));
        Assert.Equal("RNG 4.7nm", PingRange.Map(true, "4.7nm"));
        Assert.Equal("", PingRange.Map(true, ""));
    }

    [Fact]
    public void TheHud_ShowsNoRange()
    {
        Assert.Null(PingRange.Hud(false, "4.7nm"));
        Assert.Equal("4.7nm", PingRange.Hud(true, "4.7nm"));
        Assert.Null(PingRange.Hud(true, ""));
    }

    [Fact]
    public void TheList_ShowsADash()
    {
        Assert.Equal("-", PingRange.List(false, "4.7nm"));
        Assert.Equal("4.7nm", PingRange.List(true, "4.7nm"));
        Assert.Equal("", PingRange.List(true, null));
    }

    [Fact]
    public void TheRange_ComesBackWithTheContact()
    {
        // The test is asked at every update: outdated, then accurate again.
        bool accurate = false;
        Assert.Equal("-", PingRange.List(accurate, "4.7nm"));
        accurate = true;
        Assert.Equal("4.6nm", PingRange.List(accurate, "4.6nm"));
        Assert.Equal("RNG 4.6nm", PingRange.Map(accurate, "4.6nm"));
    }
}
