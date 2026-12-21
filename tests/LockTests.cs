using NOPings.Core;
using Xunit;

// Phase 12 (Seb, 2026-12-21): unit pings in the game's own lock look.
public class PingLockTests
{
    [Theory]
    [InlineData(true, true, false, true)]
    [InlineData(true, true, true, false)]
    [InlineData(true, false, false, false)]
    [InlineData(false, true, false, false)]
    public void TheLock_Wins(bool pinged, bool known, bool locked, bool shows) =>
        Assert.Equal(shows, PingLock.ShowsPingLook(pinged, known, locked));

    [Fact]
    public void TheLabel_IsBuiltLikeTargetInfo()
    {
        Assert.Equal("MBT\n\n\n4.7nm", PingLock.LabelText(null, "MBT", "4.7nm"));
        // An aircraft with a player: his name first, as CombatHUD.ShowTargetInfo writes it.
        Assert.Equal("Seb\nFS-20\n\n\n12km", PingLock.LabelText("Seb", "FS-20", "12km"));
        Assert.Equal("\n\n\n", PingLock.LabelText("", null, null));
    }

    [Fact]
    public void TheHudLabel_TakesThePingColour_ByDefault()
    {
        // Phase 14: orange or teal with the unit's marker, as a lock turns both green.
        Assert.False(PingLock.HudLabelInSenderColour);
        Assert.Equal("#FF7A00", PingLock.LabelColour("#FF7A00", "#40FFFF"));
        // The map and the PNG list take it too ("enemy pings orange everywhere").
        Assert.False(PingStyle.LabelInSenderColour);
    }
}

public class HudSizeTests
{
    [Theory]
    [InlineData(false, 40, 52, 52)]
    [InlineData(true, 40, 52, 40)]
    [InlineData(true, 30, 40, 30)]
    [InlineData(false, 40, 0, 40)]
    [InlineData(true, double.NaN, 40, 40)]
    public void TheText_FollowsTheGamesSettingForTheHud(bool physical, double hudText, double hmdText, double expected) =>
        Assert.Equal(expected, HudSizes.TextSize(physical, hudText, hmdText));

    [Theory]
    [InlineData(false, 30, 100, 1)]
    [InlineData(false, 45, 100, 1.5)]
    [InlineData(false, 0, 100, 1)]
    [InlineData(true, 30, 100, 1)]
    [InlineData(true, 30, 150, 1.5)]
    [InlineData(true, 30, 300, 1.5)]
    [InlineData(true, 30, 50, 0.75)]
    public void TheIcons_FollowTheGamesScaling(bool physical, double hmdIcon, double unitIconScaling, double expected) =>
        Assert.Equal(expected, HudSizes.IconFactor(physical, hmdIcon, unitIconScaling), 6);

    [Fact]
    public void TheDefaults_GiveTheBaseSizes()
    {
        Assert.Equal(40, HudSizes.TextSize(false, HudSizes.DefaultTextSize, HudSizes.DefaultTextSize));
        Assert.Equal(1, HudSizes.IconFactor(false, HudSizes.DefaultHmdIconSize, HudSizes.DefaultUnitIconScaling));
        Assert.Equal(1, HudSizes.IconFactor(true, HudSizes.DefaultHmdIconSize, HudSizes.DefaultUnitIconScaling));
    }
}

public class PingRowTests
{
    [Theory]
    [InlineData(PingLookKind.EnemyUnit, RowIconTint.Hostile)]
    [InlineData(PingLookKind.FriendlyUnit, RowIconTint.Friendly)]
    [InlineData(PingLookKind.Ground, RowIconTint.Sender)]
    [InlineData(PingLookKind.UnknownUnit, RowIconTint.Sender)]
    public void ARowsIcon_TakesTheUnitsSideColour(PingLookKind kind, RowIconTint expected) => Assert.Equal(expected, PingRows.IconTint(kind));

    [Theory]
    [InlineData(true, 0, "Pings: whole team")]
    [InlineData(true, 3, "Pings: whole team")]
    [InlineData(false, 0, "Pings: wingmen (none yet)")]
    [InlineData(false, 2, "Pings: wingmen (2)")]
    public void TheShareLine_IsShort(bool team, int wingmen, string expected) => Assert.Equal(expected, PingRows.ShareLine(team, wingmen));

    [Theory]
    [InlineData("CLEAR PINGS", "CLEAR\nPINGS")]
    [InlineData("CLEAR WAYPOINTS", "CLEAR\nWAYPOINTS")]
    [InlineData("CLEAR DONE (3)", "CLEAR\nDONE (3)")]
    [InlineData("CLICK AGAIN TO CLEAR ALL", "CLICK AGAIN\nTO CLEAR ALL")]
    [InlineData("CLEAR", "CLEAR")]
    [InlineData("  ", "  ")]
    public void ClearLabels_GoOnTwoLines(string text, string expected) => Assert.Equal(expected, PingRows.TwoLines(text));
}

public class MapPickRulesTests
{
    [Fact]
    public void ALockedIcon_IsPickable()
    {
        // MapIcon.SelectIcon turns the image's raycast flag off; the ping pick does not ask for it.
        Assert.True(MapPickRules.Pickable(iconActive: true, hasImage: true, unitDisabled: false));
    }

    [Fact]
    public void TheOwnAircraft_IsPickable_AndGivesAGroundPing()
    {
        // Highlighted by the game (raycast off), still picked; classified Self, which pings the ground there (phase 9).
        Assert.True(MapPickRules.Pickable(true, true, false));
        Assert.Equal(PingKind.Ground, PingRules.KindFor(HoverTarget.Self));
    }

    [Theory]
    [InlineData(false, true, false)]
    [InlineData(true, false, false)]
    [InlineData(true, true, true)]
    public void HiddenOrDisabled_AreNot(bool active, bool image, bool disabled) => Assert.False(MapPickRules.Pickable(active, image, disabled));
}
