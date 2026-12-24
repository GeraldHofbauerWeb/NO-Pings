using System.Collections.Generic;
using System.Linq;
using NOPings.Core;
using Xunit;

// Phase 27 (Seb, 2026-12-24): hints with the player's keys, CLEAR PINGS also hides the other players' pings.
public class ControlHintTests
{
    [Theory]
    [InlineData("O", "Left Alt", "No waypoints. Press O or hold Left Alt and right-click the map.")]
    [InlineData(null, "Left Alt", "No waypoints. Set waypoint has no key. Hold Left Alt and right-click the map.")]
    [InlineData("O", null, "No waypoints. Press O on the map. The Ping modifier has no key.")]
    [InlineData("", " ", "No waypoints. No keys set for waypoints: Controls > Edit bindings > NO-Pings.")]
    public void TheWaypointHint_NamesTheKeys(string key, string modifier, string expected) =>
        Assert.Equal(expected, ControlHints.Waypoints(key, modifier));

    [Theory]
    [InlineData("P", "Left Alt", "Button 5", "No active pings. Press P or hold Left Alt and press Button 5.")]
    [InlineData(null, "Left Alt", "E", "No active pings. Set ping has no key. Hold Left Alt and press E.")]
    [InlineData("P", null, "E", "No active pings. Press P. The Ping modifier has no key.")]
    [InlineData("P", "Left Alt", null, "No active pings. Press P. Target Select has no key.")]
    [InlineData(null, null, "E", "No active pings. No keys set for pings: Controls > Edit bindings > NO-Pings.")]
    [InlineData(null, "Left Alt", null, "No active pings. No keys set for pings: Controls > Edit bindings > NO-Pings.")]
    public void ThePingHint_NamesTheKeys(string key, string modifier, string lockKey, string expected) =>
        Assert.Equal(expected, ControlHints.Pings(key, modifier, lockKey));
}

public class ClearPingsTests
{
    private const ulong Me = 1, Seb = 2, Ann = 3;

    private static readonly Ping Mine = new Ping(Me, 1, PingKind.Ground, 0, 0, 0, 1);
    private static readonly Ping Sebs = new Ping(Seb, 1, PingKind.Ground, 0, 0, 0, 2);
    private static readonly Ping Anns = new Ping(Ann, 1, PingKind.Target, 0, 0, 77, 3);
    private static readonly Ping SebsWaypoint = new Ping(Seb, 2, PingKind.Waypoint, 0, 0, 0, 4, PingSource.Player, 1);
    private static readonly Ping Commander = new Ping(PingRules.ServerSender, 1, PingKind.Target, 0, 0, 78, 5, PingSource.MissionTarget);
    private static readonly Ping[] All = { Mine, Sebs, Anns, SebsWaypoint, Commander };

    [Fact]
    public void OtherPlayersPings_AreHidden_NothingElse()
    {
        var v = new PingVisibility();
        Assert.Equal(2, v.HideOthers(All, Me));
        Assert.Equal(new[] { false, true, true, false, false }, All.Select(v.IsHidden));
        // Nothing left to hide: the button goes grey.
        Assert.Empty(v.OthersShown(All, Me));
        Assert.Equal(0, v.HideOthers(All, Me));
    }

    [Fact]
    public void AHiddenOne_IsShownAgainByItsCheckmark()
    {
        var v = new PingVisibility();
        v.HideOthers(All, Me);
        Assert.Equal(PingCheck.Show, PingVisibility.Click(Sebs, Me, v.IsHidden(Sebs)));
        v.Show(Sebs);
        Assert.False(v.IsHidden(Sebs));
        Assert.True(v.IsHidden(Anns));
    }

    [Fact]
    public void APingPlacedAfterwards_Shows()
    {
        var v = new PingVisibility();
        v.HideOthers(All, Me);
        Assert.False(v.IsHidden(new Ping(Seb, 3, PingKind.Ground, 0, 0, 0, 9)));
    }
}
