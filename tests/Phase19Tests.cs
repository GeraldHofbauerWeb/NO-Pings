using NOPings.Core;
using Xunit;

// Phase 19 (Seb, 2026-12-21): a pinged unit always visible; the TGT row's "?"; one text style on the map.
public class ForcedVisibilityTests
{
    [Theory]
    // gear down, landing mode, aircraft, pilot, pilot icons on -> the game's reason
    [InlineData(true, false, false, false, true, GameHide.GearDown)]
    [InlineData(true, false, true, false, true, GameHide.None)]
    [InlineData(false, true, false, false, true, GameHide.LandingMode)]
    [InlineData(false, true, true, false, true, GameHide.None)]
    [InlineData(false, false, false, true, false, GameHide.PilotIconsOff)]
    [InlineData(false, false, false, true, true, GameHide.None)]
    [InlineData(false, false, false, false, true, GameHide.None)]
    public void TheHudsReasons(bool gear, bool landing, bool aircraft, bool pilot, bool pilotIcons, GameHide expected) =>
        Assert.Equal(expected, PingVisibilityRules.HudReason(gear, landing, aircraft, pilot, pilotIcons));

    [Fact]
    public void TheMapsOnlyReason_IsPilotIcons()
    {
        Assert.Equal(GameHide.PilotIconsOff, PingVisibilityRules.MapReason(isPilot: true, pilotIconsOn: false));
        Assert.Equal(GameHide.None, PingVisibilityRules.MapReason(isPilot: true, pilotIconsOn: true));
        Assert.Equal(GameHide.None, PingVisibilityRules.MapReason(isPilot: false, pilotIconsOn: false));
    }

    [Theory]
    // active, unticked, known -> forced
    [InlineData(true, false, true, true)]
    [InlineData(true, true, true, false)]
    [InlineData(false, false, true, false)]
    [InlineData(true, false, false, false)]
    public void APing_ForcesItsUnitVisible(bool active, bool unticked, bool known, bool forced) =>
        Assert.Equal(forced, PingVisibilityRules.Forced(active, unticked, known));

    [Fact]
    public void TheGamesRule_AppliesAgainWhenThePingGoes()
    {
        Assert.False(PingVisibilityRules.Hidden(GameHide.GearDown, forced: true));
        Assert.True(PingVisibilityRules.Hidden(GameHide.GearDown, forced: false));
        Assert.False(PingVisibilityRules.Hidden(GameHide.None, forced: false));
        Assert.True(PingVisibilityRules.Restore(wasForced: true, forcedNow: false));
        Assert.False(PingVisibilityRules.Restore(wasForced: true, forcedNow: true));
        Assert.False(PingVisibilityRules.Restore(wasForced: false, forcedNow: false));
    }

    [Fact]
    public void NeverALabelWithoutItsIcon()
    {
        Assert.True(PingVisibilityRules.LabelNeedsOwnIcon(gameIconDrawn: false));
        Assert.False(PingVisibilityRules.LabelNeedsOwnIcon(gameIconDrawn: true));
    }
}

public class UnknownPositionRowTests
{
    [Fact]
    public void AnOutdatedUnit_ShowsAQuestionMarkForTheGrid_AndKeepsTheRange()
    {
        // Phase 20 (Seb): like the TGT row, "?" only replaces the grid; the range to the known position stays.
        Assert.Equal(("?", "4.7nm"), PingRowText.Columns(true, "Hc76", "4.7nm"));
        Assert.Equal(("Hc76", "4.7nm"), PingRowText.Columns(false, "Hc76", "4.7nm"));
    }

    [Fact]
    public void OwnSideUnitsAndGroundPings_NeverDo()
    {
        Assert.True(PingRowText.UnknownPosition(unitPing: true, ownSide: false, accurate100: false));
        Assert.False(PingRowText.UnknownPosition(unitPing: true, ownSide: true, accurate100: false));
        Assert.False(PingRowText.UnknownPosition(unitPing: false, ownSide: false, accurate100: false));
        // Back to grid and range once the side knows the unit again.
        Assert.False(PingRowText.UnknownPosition(unitPing: true, ownSide: false, accurate100: true));
    }

    [Fact]
    public void TheThreshold_IsTheTgtRows() => Assert.Equal(100f, PingRowText.RowAccuracyMetres);
}

public class MapTextSpecTests
{
    [Fact]
    public void OneTextStyle_ForAllThreeKinds()
    {
        Assert.True(MapTextSpec.Square(MapTextKind.UnitBox));
        Assert.False(MapTextSpec.Square(MapTextKind.GroundPing));
        Assert.False(MapTextSpec.Square(MapTextKind.Waypoint));
        Assert.True(MapTextSpec.Name(MapTextKind.GroundPing) && MapTextSpec.Name(MapTextKind.Waypoint) && MapTextSpec.Name(MapTextKind.UnitBox));
        Assert.True(MapTextSpec.Range(MapTextKind.GroundPing));
        Assert.False(MapTextSpec.Range(MapTextKind.Waypoint));
        Assert.True(MapTextSpec.TopLine(MapTextKind.UnitBox));
        Assert.False(MapTextSpec.TopLine(MapTextKind.GroundPing));
    }

    [Fact]
    public void ScaledLikeTheLockBox_WithAFallback()
    {
        Assert.Equal(0.5, MapBoxRules.Scale(true, 2), 6);
        Assert.True(MapTextSpec.UsesLockBox(prefabThere: true));
        Assert.False(MapTextSpec.UsesLockBox(prefabThere: false));
    }

    [Theory]
    [InlineData("WP1", false, false, "WP1", false)]
    [InlineData("WP2", true, false, "WP2", true)]
    [InlineData("WP3 Seb", false, true, "WP3 Seb (done)", false)]
    [InlineData("WP4", true, true, "WP4 (done)", false)]
    public void AWaypointsMapLabel_IsItsTitle(string title, bool current, bool done, string text, bool bold)
    {
        Assert.Equal(text, MapTextSpec.WaypointLabel(title, done));
        Assert.Equal(bold, MapTextSpec.WaypointBold(current, done));
    }
}
