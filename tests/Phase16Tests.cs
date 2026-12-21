using System.Collections.Generic;
using NOPings.Core;
using Xunit;

// Phase 16 (Seb, 2026-12-21): map pings as copies of the game's lock box, masked by the game's rule.
public class MapBoxMaskTests
{
    private static readonly List<(double x, double y)> NoLocks = new List<(double x, double y)>();

    [Fact]
    public void TheNewestBox_Stays_OlderOnesNearItAreMasked()
    {
        var pings = new List<(double, double, double)> { (0, 0, 1), (50, 0, 3), (20, 30, 2) };
        Assert.Equal(new[] { true, false, true }, MapBoxRules.Masked(pings, NoLocks));
    }

    [Fact]
    public void BoxesApart_AreNotMasked()
    {
        // 80 units apart exactly is not within (the game's "< 80").
        var pings = new List<(double, double, double)> { (0, 0, 1), (80, 0, 2), (0, 200, 3) };
        Assert.Equal(new[] { false, false, false }, MapBoxRules.Masked(pings, NoLocks));
    }

    [Fact]
    public void AGameLockBox_AlwaysCounts()
    {
        // The newest ping box near a lock box is masked too.
        var pings = new List<(double, double, double)> { (0, 0, 5), (300, 0, 1) };
        var locks = new List<(double x, double y)> { (30, 40) };
        Assert.Equal(new[] { true, false }, MapBoxRules.Masked(pings, locks));
    }

    [Fact]
    public void ThePingsOrder_DecidesTies()
    {
        var pings = new List<(double, double, double)> { (0, 0, 2), (10, 0, 2) };
        Assert.Equal(new[] { true, false }, MapBoxRules.Masked(pings, NoLocks));
    }

    [Fact]
    public void AMaskedBox_IsHalfStrength()
    {
        Assert.Equal(0.5, MapBoxRules.Alpha(true));
        Assert.Equal(1, MapBoxRules.Alpha(false));
    }
}

public class MapBoxTextTests
{
    [Fact]
    public void TheRange_ReadsLikeTheGamesLockBox()
    {
        Assert.Equal("RNG 7.1nm", MapBoxRules.RangeText("7.1nm"));
        Assert.Equal("RNG 850m", MapBoxRules.RangeText("850m"));
        // No own aircraft: no range line.
        Assert.Equal("", MapBoxRules.RangeText(""));
        Assert.Equal("", MapBoxRules.RangeText(null));
    }

    [Fact]
    public void TheRange_IsThe3DDistance()
    {
        // 9 km up over a point 12 km away: 15 km, as FastMath.Distance.
        string reading = GameDistance.Reading((0, 9000, 0), (12000, 0, 0), m => (m / 1000).ToString("0") + "km");
        Assert.Equal("RNG 15km", MapBoxRules.RangeText(reading));
    }

    [Fact]
    public void TheName_IsTheCode() => Assert.Equal("VT-7", MapBoxRules.NameText("VT-7"));

    [Fact]
    public void TheTexts_NeedTheOptionAndTheMaximizedMap()
    {
        Assert.True(MapBoxRules.ShowsTexts(true, true));
        Assert.False(MapBoxRules.ShowsTexts(false, true));
        Assert.False(MapBoxRules.ShowsTexts(true, false));
    }
}

public class MapBoxRuleTests
{
    [Fact]
    public void WhileLocked_TheGamesBoxShowsAlone()
    {
        Assert.False(MapBoxRules.Shows(lockBox: true));
        Assert.True(MapBoxRules.Shows(lockBox: false));
    }

    [Fact]
    public void TheBox_ScalesLikeTheGames()
    {
        Assert.Equal(0.25, MapBoxRules.Scale(true, 4), 6);
        Assert.Equal(0.125, MapBoxRules.Scale(false, 4), 6);
        Assert.Equal(1, MapBoxRules.Scale(true, 0), 6);
    }

    [Theory]
    // selected (the game's lock), pinged, flash age, wingman, outdated -> tint
    [InlineData(true, true, 5.0, false, false, HudTint.GameLock)]
    [InlineData(false, true, 5.0, true, true, HudTint.Ping)]
    [InlineData(false, true, 0.1, true, false, HudTint.Wingman)]
    [InlineData(false, true, 0.1, false, true, HudTint.Outdated)]
    [InlineData(false, false, 5.0, false, true, HudTint.Outdated)]
    [InlineData(false, false, 5.0, false, false, HudTint.Side)]
    public void TheMapIcon_TakesTheHudsOrder(bool selected, bool pinged, double age, bool wingman, bool outdated, HudTint expected) =>
        Assert.Equal(expected, HudColours.PickAt(false, selected, pinged, age, wingman, outdated));
}
