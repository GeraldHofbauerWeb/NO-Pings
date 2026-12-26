using System.Collections.Generic;
using System.Linq;
using NOPings.Core;
using Xunit;

// Phase 5 (Seb, 2026-12-20/21): the NO-Pings colours in the game's colour menu. The tests use their own sets and never
// change PingColours.Current, which other test classes read in parallel.
public class ColourSlotTests
{
    [Fact]
    public void TheSlots_AreSebs()
    {
        string[] ids = ColourSlots.All.Select(s => s.Id).ToArray();
        Assert.Equal(new[]
        {
            "playerColour1", "playerColour2", "playerColour3", "playerColour4", "wingman", "outdated", "enemyFrame",
            "friendlyFrame", "commanderMission",
        }, ids);
        Assert.Equal(ids.Length, ids.Distinct().Count());
    }

    [Fact]
    public void NamesAndTooltips_AreInTheGamesStyle()
    {
        foreach (ColourSlot s in ColourSlots.All)
        {
            Assert.StartsWith("NO-Pings ", s.Name);
            Assert.StartsWith("Color of ", s.Tooltip);
            Assert.Contains(".", s.Tooltip);
        }
        Assert.Equal("NO-Pings Player Color 1", ColourSlots.Get("playerColour1").Name);
        Assert.StartsWith("Color of the ground pings and waypoints of players who chose color 1 ", ColourSlots.Get("playerColour1").Tooltip);
    }

    [Fact]
    public void TheDefaults_AreTodaysColours()
    {
        var set = new PingColourSet();
        for (int i = 0; i < 4; i++) Assert.Equal(PlayerColours.Palette[i], set.Player(i));
        Assert.Equal("#00FFFF", set.WingmanColour);
        // Phase 15: the brightest pair (Seb).
        Assert.Equal("#FFA726", set.EnemyFrame);
        Assert.Equal("#00F5C4", set.FriendlyFrame);
        // Phase 24: one commander slot, lemon.
        Assert.Equal("#F2FF00", set.Commander(PingSource.MissionTarget));
        Assert.Equal("#F2FF00", set.Commander(PingSource.AcceptedRequest));
        Assert.Equal("#F2FF00", set.Commander(PingSource.Objective));
        Assert.Null(set.OutdatedOverride);
        Assert.Empty(set.Stored);
    }

    [Fact]
    public void OneCommanderSlot_ForEverySource()
    {
        var set = new PingColourSet();
        set.Set(ColourSlots.CommanderMission, "#FFAA00");
        Assert.Equal("#FFAA00", set.Commander(PingSource.MissionTarget));
        Assert.Equal("#FFAA00", set.Commander(PingSource.Objective));
        Assert.Equal(ColourSlots.CommanderMission, ColourSlots.CommanderOf(PingSource.AcceptedRequest));
        Assert.Null(ColourSlots.CommanderOf(PingSource.Player));
        Assert.Equal("NO-Pings Commander Target", ColourSlots.Get(ColourSlots.CommanderMission).Name);
    }

    [Fact]
    public void APlayerIndex_WrapsRound()
    {
        var set = new PingColourSet();
        Assert.Equal(set.Player(0), set.Player(8));
        Assert.Equal(set.Player(7), set.Player(-1));
    }
}

public class OutdatedColourTests
{
    [Fact]
    public void TheOutdatedDefault_FollowsTheThemesHostile()
    {
        var set = new PingColourSet { ThemeHostile = "#FF140A" };
        Assert.Equal("#DF6A65", set.Get(ColourSlots.Outdated));
        set.ThemeHostile = "#0000FF";
        Assert.Equal(PingColours.OutdatedOf("#0000FF"), set.Get(ColourSlots.Outdated));
        Assert.NotEqual("#DF6A65", set.Get(ColourSlots.Outdated));
        Assert.Null(set.OutdatedOverride);
    }

    [Fact]
    public void TheDerivedValue_IsNotStored_UntilChanged()
    {
        var set = new PingColourSet { ThemeHostile = "#FF140A" };
        // The picker shows the derived value; saving it unchanged keeps following the theme.
        set.Set(ColourSlots.Outdated, "#DF6A65");
        Assert.False(set.IsSet(ColourSlots.Outdated));
        set.Set(ColourSlots.Outdated, "#123456");
        Assert.True(set.IsSet(ColourSlots.Outdated));
        Assert.Equal("#123456", set.OutdatedOverride);
        set.ThemeHostile = "#0000FF";
        Assert.Equal("#123456", set.Get(ColourSlots.Outdated));
    }

    [Fact]
    public void ABrokenHostile_FallsBackToTheVanillaOne() => Assert.Equal("#DF6A65", PingColours.OutdatedOf("nonsense"));
}

public class ColourFileTests
{
    [Fact]
    public void AFile_RoundTrips()
    {
        var a = new PingColourSet();
        a.Set("playerColour3", "#123456");
        a.Set(ColourSlots.Wingman, "#abcdef");
        a.Set(ColourSlots.EnemyFrame, PingStyle.EnemyFrame);
        string json = a.ToJson();
        Assert.Contains("\"playerColour3\": \"#123456\"", json);
        Assert.Contains("\"wingman\": \"#ABCDEF\"", json);
        // A value equal to its default is not stored.
        Assert.DoesNotContain("enemyFrame", json);
        var b = new PingColourSet();
        Assert.Equal(2, b.Load(json, out List<string> skipped));
        Assert.Empty(skipped);
        Assert.Equal("#123456", b.Player(2));
        Assert.Equal("#ABCDEF", b.WingmanColour);
        Assert.Equal(a.Stored.OrderBy(kv => kv.Key), b.Stored.OrderBy(kv => kv.Key));
    }

    [Fact]
    public void AnEmptySet_WritesAnEmptyFile()
    {
        string json = new PingColourSet().ToJson();
        Assert.Contains("\"version\": 4", json);
        Assert.Equal(0, new PingColourSet().Load(json, out _));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("{")]
    [InlineData("not json at all")]
    [InlineData("{\"colours\": {\"playerColour1\": 12}}")]
    public void ABrokenFile_GivesTheDefaults(string json)
    {
        var set = new PingColourSet();
        Assert.Equal(0, set.Load(json, out _));
        Assert.Equal(PlayerColours.Palette[0], set.Player(0));
    }

    [Fact]
    public void UnknownSlotsAndBrokenColours_AreSkipped()
    {
        var set = new PingColourSet();
        int n = set.Load("{\"version\": 1, \"colours\": {\"playerColour1\": \"#zzzzzz\", \"later\": \"#FFFFFF\", \"playerColour2\": \" 00ff01 \"}}", out List<string> skipped);
        Assert.Equal(1, n);
        Assert.Equal(new[] { "playerColour1", "later" }, skipped);
        Assert.Equal(PlayerColours.Palette[0], set.Player(0));
        Assert.Equal("#00FF01", set.Player(1));
    }

    [Fact]
    public void LoadingReplacesTheStoredValues()
    {
        var set = new PingColourSet();
        set.Set("playerColour1", "#111111");
        set.Load("{\"colours\": {\"playerColour2\": \"#222222\"}}", out _);
        Assert.False(set.IsSet("playerColour1"));
        Assert.Equal("#222222", set.Player(1));
    }

    [Theory]
    [InlineData("#12ab34", true, "#12AB34")]
    [InlineData(" 12AB34 ", true, "#12AB34")]
    [InlineData("#12AB3", false, null)]
    [InlineData("#12AB345", false, null)]
    [InlineData("red", false, null)]
    [InlineData(null, false, null)]
    public void Hex_IsParsedStrictly(string text, bool ok, string expected)
    {
        Assert.Equal(ok, PingColours.TryHex(text, out string hex));
        Assert.Equal(expected, hex);
    }

    [Fact]
    public void Revision_MovesOnlyOnAChange()
    {
        var set = new PingColourSet();
        int r = set.Revision;
        set.Set("playerColour1", PlayerColours.Palette[0]);
        Assert.Equal(r, set.Revision);
        set.Set("playerColour1", "#010203");
        Assert.True(set.Revision > r);
        set.Set("nonsense", "#010203");
        set.Set("playerColour1", "bad");
        Assert.Equal("#010203", set.Player(0));
    }
}

public class ColourThemeFileTests
{
    [Fact]
    public void TheFile_SitsInTheThemesFolderByName()
    {
        // The game's folder is the theme group's name (ColorTheme.SaveToJson), so Rename moves and Delete removes it with ours.
        Assert.Equal("/data/themes/My Theme/NOPINGS.json", PingColours.FilePath("/data", "My Theme"));
        Assert.NotEqual(PingColours.FilePath("/data", "Old"), PingColours.FilePath("/data", "New"));
    }

    [Fact]
    public void OnlyJsonThemes_AreWritten()
    {
        // Built-in themes (vanilla, premade) cannot be saved in the game either; New makes a JSON copy first.
        Assert.True(PingColours.Writes(themeIsJson: true));
        Assert.False(PingColours.Writes(themeIsJson: false));
    }
}

public class WingmanColourMigrationTests
{
    [Theory]
    [InlineData("#00FFFF", null)]
    [InlineData("#00ffff", null)]
    [InlineData("#00B400", null)]
    [InlineData("#12ab34", "#12AB34")]
    [InlineData("garbage", null)]
    [InlineData("", null)]
    [InlineData(null, null)]
    public void AnOldWingmanColour_MovesIfSet(string config, string expected) => Assert.Equal(expected, PingColours.MigrateWingman(config));

    [Fact]
    public void TheInstallDefault_IsUnderEveryThemesOwn()
    {
        var set = new PingColourSet { InstallDefaults = new Dictionary<string, string> { ["wingman"] = "#12AB34" } };
        Assert.Equal("#12AB34", set.WingmanColour);
        // A theme's own value wins; saving the install default again stores nothing.
        set.Set(ColourSlots.Wingman, "#12AB34");
        Assert.False(set.IsSet(ColourSlots.Wingman));
        set.Set(ColourSlots.Wingman, "#FFFFFF");
        Assert.Equal("#FFFFFF", set.WingmanColour);
        set.Reset(ColourSlots.Wingman);
        Assert.Equal("#12AB34", set.WingmanColour);
    }
}
