using System.Collections.Generic;
using System.Linq;
using NOPings.Core;
using Xunit;

// Phase 14 (Seb, 2026-12-21): outdated contacts on the HUD, pings that recolour like a lock, the fresh-ping flash, labels
// like the lock's, no stacked labels.
public class HudColourOrderTests
{
    [Theory]
    // warning, lock, ping, wingman, outdated -> tint
    [InlineData(true, true, true, true, true, HudTint.GameWarning)]
    [InlineData(true, false, true, false, false, HudTint.GameWarning)]
    [InlineData(false, true, true, true, true, HudTint.GameLock)]
    [InlineData(false, false, true, true, true, HudTint.Ping)]
    [InlineData(false, false, false, true, true, HudTint.Wingman)]
    [InlineData(false, false, false, false, true, HudTint.Outdated)]
    [InlineData(false, false, false, false, false, HudTint.Side)]
    public void OneColourApplies_InTheOrder(bool warning, bool locked, bool pinged, bool wingman, bool outdated, HudTint expected) =>
        Assert.Equal(expected, HudColours.Pick(warning, locked, pinged, wingman, outdated));

    [Fact]
    public void TheMissileWarning_BeatsAFreshPingsFlash()
    {
        foreach (double t in new[] { 0, 0.1, 0.3, 0.6, 0.8, 5 })
            Assert.Equal(HudTint.GameWarning, HudColours.PickAt(true, false, true, t, false, false));
    }

    [Fact]
    public void BetweenItsFlashes_APingShowsTheUnitsNormalColour()
    {
        Assert.Equal(HudTint.Side, HudColours.PickAt(false, false, true, 0.1, false, false));
        Assert.Equal(HudTint.Wingman, HudColours.PickAt(false, false, true, 0.1, true, false));
        Assert.Equal(HudTint.Outdated, HudColours.PickAt(false, false, true, 0.6, false, true));
        Assert.Equal(HudTint.Ping, HudColours.PickAt(false, false, true, 0.3, false, false));
        Assert.Equal(HudTint.Ping, HudColours.PickAt(false, false, true, double.PositiveInfinity, false, false));
        // The lock wins over the flash as over the ping.
        Assert.Equal(HudTint.GameLock, HudColours.PickAt(false, true, true, 0.3, false, false));
    }
}

public class PingFlashTests
{
    [Theory]
    [InlineData(0.0, false)]
    [InlineData(0.2, false)]
    [InlineData(0.25, true)]
    [InlineData(0.49, true)]
    [InlineData(0.5, false)]
    [InlineData(0.74, false)]
    [InlineData(0.75, true)]
    [InlineData(1.0, true)]
    [InlineData(30.0, true)]
    public void AFreshPing_FlashesTwiceThenStays(double t, bool pingColour) =>
        Assert.Equal(pingColour, PingFlash.ShowsPingColour(t));

    [Fact]
    public void TheFlash_IsTwoFlashesWithinASecond()
    {
        // Count the changes from the normal colour to the ping colour over the first two seconds.
        int toPing = 0;
        bool last = PingFlash.ShowsPingColour(0);
        for (double t = 0.01; t < 2; t += 0.01)
        {
            bool now = PingFlash.ShowsPingColour(t);
            if (now && !last) toPing++;
            last = now;
        }
        Assert.Equal(2, toPing);
        Assert.True(PingFlash.Duration <= 1);
        Assert.False(PingFlash.Flashing(PingFlash.Duration));
        Assert.True(PingFlash.Flashing(0.1));
    }

    [Fact]
    public void AnOldPing_DoesNotFlash() => Assert.True(PingFlash.ShowsPingColour(double.PositiveInfinity));
}

public class FlashClockTests
{
    [Fact]
    public void EveryPingFlashes_OnesOwnToo()
    {
        var clock = new FlashClock();
        // Own (sender 1) and a teammate's (sender 2), both just arrived.
        Assert.Equal(0, clock.FlashAge(1, 5, 0, 100), 6);
        Assert.Equal(0, clock.FlashAge(2, 9, 0.3, 100), 6);
        Assert.Equal(0.5, clock.FlashAge(1, 5, 0.5, 100.5), 6);
        Assert.Equal(0.5, clock.FlashAge(2, 9, 0.8, 100.5), 6);
    }

    [Fact]
    public void APingSeenFirstWhenOld_DoesNotFlash()
    {
        var clock = new FlashClock();
        Assert.True(double.IsPositiveInfinity(clock.FlashAge(3, 1, FlashClock.FreshWithin + 1, 50)));
        // A later look does not start it either.
        Assert.True(double.IsPositiveInfinity(clock.FlashAge(3, 1, 0, 51)));
    }

    [Fact]
    public void GonePings_AreForgotten()
    {
        var clock = new FlashClock();
        clock.FlashAge(1, 1, 0, 0);
        clock.FlashAge(1, 2, 0, 0);
        clock.Prune(new HashSet<(ulong, uint)> { (1, 2) });
        Assert.Equal(1, clock.Count);
    }
}

public class LabelSpreadTests
{
    [Fact]
    public void WhereLabelsCrowd_OnlyTheNewestShows()
    {
        var spots = new List<LabelSpot> { new LabelSpot(100, 100, 1), new LabelSpot(110, 105, 3), new LabelSpot(95, 90, 2) };
        Assert.Equal(new[] { false, true, false }, LabelSpread.Shown(spots, 10));
    }

    [Fact]
    public void LabelsApart_AllShow()
    {
        var spots = new List<LabelSpot> { new LabelSpot(100, 100, 1), new LabelSpot(100 + 4 * 10, 100, 2), new LabelSpot(100, 100 + 5 * 10, 3) };
        Assert.All(LabelSpread.Shown(spots, 10), Assert.True);
    }

    [Fact]
    public void TheArea_ScalesWithTheLabelSize()
    {
        var spots = new List<LabelSpot> { new LabelSpot(0, 0, 1), new LabelSpot(30, 0, 2) };
        Assert.Equal(new[] { true, true }, LabelSpread.Shown(spots, 7));
        Assert.Equal(new[] { false, true }, LabelSpread.Shown(spots, 8));
    }

    [Fact]
    public void AHiddenLabel_HidesNoOther()
    {
        // B is under A (newest); C is in B's area but not A's, so C shows.
        var spots = new List<LabelSpot> { new LabelSpot(0, 0, 3), new LabelSpot(30, 0, 2), new LabelSpot(60, 0, 1) };
        Assert.Equal(new[] { true, false, true }, LabelSpread.Shown(spots, 10));
    }

    [Fact]
    public void NoLabels_NoTrouble() => Assert.Empty(LabelSpread.Shown(new List<LabelSpot>(), 10));
}

public class PingHudRuleTests
{
    [Fact]
    public void AFriendlyPing_NeverShowsTheLocksX()
    {
        Assert.Equal(HudSprite.Own, PingHudSprite.Of(friendly: true));
        Assert.Equal(HudSprite.Own, PingHudSprite.Of(friendly: false));
    }

    [Theory]
    [InlineData(28, false, 40, 40, 28)]
    [InlineData(0, false, 40, 33.7, 33)]
    [InlineData(0, true, 41.9, 40, 41)]
    [InlineData(double.NaN, false, 40, 0, 40)]
    public void TheLabelSize_IsTheGameTexts(double game, bool physical, double hud, double hmd, double expected) =>
        Assert.Equal(expected, HudSizes.LabelSize(game, physical, hud, hmd), 6);
}

public class PingColourDistanceTests
{
    [Fact]
    public void TheDistance_IsCiede2000()
    {
        // Sharma, Wu and Dalal (2005), pairs 1 and 17 of their test data.
        Assert.Equal(2.0425, ColourDistance.DeltaE2000(50, 2.6772, -79.7751, 50, 0, -82.7485), 4);
        Assert.Equal(27.1492, ColourDistance.DeltaE2000(50, 2.5, 0, 73, 25, -18), 4);
        Assert.Equal(0, ColourDistance.DeltaE2000("#00AE9A", "#00AE9A"), 6);
    }

    [Theory]
    [InlineData("#00FFFF", 20)] // the wingman cyan
    [InlineData("#40FFFF", 20)] // the palette cyan
    [InlineData("#00FF00", 30)] // the HUD and selection green
    [InlineData("#40FF9F", 20)] // the palette spring green
    [InlineData("#A0FF50", 30)] // the palette lime
    [InlineData("#008FFF", 30)] // the map's friendly blue it flashes with
    [InlineData("#2AA3FF", 30)] // the reserved friendly blue
    [InlineData("#FF7A00", 50)] // the enemy ping orange
    public void TheTeal_StaysApart(string other, double least)
    {
        double d = ColourDistance.DeltaE2000(PingStyle.FriendlyFrame, other);
        Assert.True(d >= least, PingStyle.FriendlyFrame + " vs " + other + ": " + d.ToString("0.0"));
    }

    [Fact]
    public void TheTeal_IsNearSebsPick() => Assert.True(ColourDistance.DeltaE2000(PingStyle.FriendlyFrame, "#00B39E") < 3);
}

public class FriendlySlotMigrationTests
{
    [Fact]
    public void AnOldFileWithTheOldBlue_TakesTheTeal()
    {
        var set = new PingColourSet();
        set.Load("{\n  \"version\": 1,\n  \"colours\": {\n    \"friendlyFrame\": \"#2F5BFF\"\n  }\n}\n", out _);
        Assert.Equal(PingStyle.FriendlyFrame, set.FriendlyFrame);
        Assert.False(set.IsSet(ColourSlots.FriendlyFrame));
    }

    [Fact]
    public void AnOwnColour_Stays()
    {
        var set = new PingColourSet();
        set.Load("{\n  \"version\": 1,\n  \"colours\": {\n    \"friendlyFrame\": \"#123456\"\n  }\n}\n", out _);
        Assert.Equal("#123456", set.FriendlyFrame);
    }

    [Fact]
    public void TheOldBlueChosenAfterwards_Stays()
    {
        // Picked on purpose in 0.11.0 or later: stored in a version 2 file and kept.
        var set = new PingColourSet();
        set.Set(ColourSlots.FriendlyFrame, PingStyle.RetiredFriendlyFrame);
        string json = set.ToJson();
        Assert.Contains("\"version\": 2", json);
        var again = new PingColourSet();
        again.Load(json, out _);
        Assert.Equal(PingStyle.RetiredFriendlyFrame, again.FriendlyFrame);
    }

    [Fact]
    public void TheVersion_IsRead()
    {
        Assert.Equal(1, PingColours.VersionOf("{}"));
        Assert.Equal(1, PingColours.VersionOf(null));
        Assert.Equal(2, PingColours.VersionOf("{ \"version\": 2 }"));
    }

    [Fact]
    public void TheTooltips_SayWhereThePingColoursShow()
    {
        Assert.Contains("HUD", ColourSlots.Get(ColourSlots.FriendlyFrame).Tooltip);
        Assert.Contains("map", ColourSlots.Get(ColourSlots.EnemyFrame).Tooltip);
        Assert.Contains("Color", ColourSlots.Get(ColourSlots.EnemyFrame).Tooltip);
    }
}
