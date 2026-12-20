using System;
using System.Collections.Generic;
using System.Linq;
using NOPings.Core;
using Xunit;

public class FriendBookTests
{
    private const ulong Gerry = 76561198103969658, Seb = 76561198127254055, Third = 76561190000000001;

    [Fact]
    public void ARequestAndAnAccept_MakeWingmen()
    {
        var gerry = new FriendBook();
        var seb = new FriendBook();
        Assert.Equal(FriendOutcome.SendRequest, gerry.Ask(Seb, 0));
        Assert.Equal(FriendStatus.RequestSent, gerry.StatusOf(Seb));
        Assert.Equal(FriendOutcome.ShowRequest, seb.OnRequest(Gerry, 0));
        Assert.Single(seb.IncomingRequests);
        Assert.Equal(FriendOutcome.SendAccept, seb.Accept(Gerry));
        Assert.Equal(FriendOutcome.BecameFriends, gerry.OnAnswer(Seb, true));
        Assert.True(gerry.IsFriend(Seb) && seb.IsFriend(Gerry));
    }

    [Fact]
    public void ADecline_ForgetsBothSides()
    {
        var gerry = new FriendBook();
        var seb = new FriendBook();
        gerry.Ask(Seb, 0);
        seb.OnRequest(Gerry, 0);
        Assert.Equal(FriendOutcome.SendDecline, seb.Decline(Gerry));
        Assert.Equal(FriendOutcome.Declined, gerry.OnAnswer(Seb, false));
        Assert.Equal(FriendStatus.None, gerry.StatusOf(Seb));
        Assert.Equal(FriendStatus.None, seb.StatusOf(Gerry));
    }

    [Fact]
    public void AskingBoth_IsMutual()
    {
        var gerry = new FriendBook();
        gerry.Ask(Seb, 0);
        Assert.Equal(FriendOutcome.SendAccept, gerry.OnRequest(Seb, 1));
        Assert.True(gerry.IsFriend(Seb));
    }

    [Fact]
    public void AskingBack_AcceptsAnOpenRequest()
    {
        var seb = new FriendBook();
        seb.OnRequest(Gerry, 0);
        Assert.Equal(FriendOutcome.SendAccept, seb.Ask(Gerry, 1));
        Assert.True(seb.IsFriend(Gerry));
    }

    [Fact]
    public void AnAnswerWithoutARequest_IsIgnored()
    {
        var gerry = new FriendBook();
        Assert.Equal(FriendOutcome.Nothing, gerry.OnAnswer(Seb, true));
        Assert.False(gerry.IsFriend(Seb));
    }

    [Fact]
    public void ARequestFromAWingman_IsConfirmedAgain()
    {
        var gerry = new FriendBook();
        gerry.Ask(Seb, 0);
        gerry.OnAnswer(Seb, true);
        Assert.Equal(FriendOutcome.SendAccept, gerry.OnRequest(Seb, 5));
        Assert.Equal(FriendOutcome.Nothing, gerry.Ask(Seb, 5));
    }

    [Fact]
    public void Removing_TellsTheOther()
    {
        var gerry = new FriendBook();
        var seb = new FriendBook();
        gerry.Ask(Seb, 0);
        seb.OnRequest(Gerry, 0);
        seb.Accept(Gerry);
        gerry.OnAnswer(Seb, true);
        Assert.Equal(FriendOutcome.SendUnfriend, gerry.Remove(Seb));
        Assert.Equal(FriendOutcome.Removed, seb.OnUnfriend(Gerry));
        Assert.False(gerry.IsFriend(Seb) || seb.IsFriend(Gerry));
        Assert.Equal(FriendOutcome.Nothing, gerry.Remove(Seb));
    }

    [Fact]
    public void OpenRequests_TimeOut()
    {
        var book = new FriendBook();
        book.Ask(Seb, 0);
        book.OnRequest(Third, 50);
        Assert.Empty(book.Expire(FriendBook.RequestTimeout - 1));
        Assert.Single(book.Expire(FriendBook.RequestTimeout));
        Assert.Equal(FriendStatus.RequestReceived, book.StatusOf(Third));
        Assert.Single(book.Expire(50 + FriendBook.RequestTimeout));
    }

    [Fact]
    public void Wingmen_AreSavedWithTheirSwitchAndColour()
    {
        var book = new FriendBook();
        book.Ask(Seb, 0);
        book.OnAnswer(Seb, true);
        book.Ask(Third, 0);
        book.OnAnswer(Third, true);
        book.SetSelected(Third, false);
        book.SetColour(Seb, "#40ffff");
        book.OnRequest(Gerry, 0);
        string line = book.Serialize();
        Assert.Equal("76561190000000001:0:;76561198127254055:1:#40FFFF", line);

        var again = new FriendBook();
        Assert.Equal(2, again.Load(line));
        Assert.True(again.IsSelectedFriend(Seb));
        Assert.True(again.IsFriend(Third));
        Assert.False(again.IsSelectedFriend(Third));
        Assert.Equal("#40FFFF", again.Get(Seb).Colour);
        Assert.Equal(FriendStatus.None, again.StatusOf(Gerry));
    }

    [Fact]
    public void BrokenSavedEntries_AreSkipped()
    {
        var book = new FriendBook();
        Assert.Equal(2, book.Load("garbage;0:1:;12:2:;13:1:#XYZ;14:0"));
        Assert.True(book.IsFriend(14));
        // A broken colour keeps the wingman with the automatic colour.
        Assert.True(book.IsFriend(13));
        Assert.Null(book.Get(13).Colour);
        Assert.Equal(0, book.Load(""));
    }

    [Fact]
    public void ALeaverKeepsHisSwitch()
    {
        // The book knows nothing about who is online: a wingman who leaves and comes back keeps his state.
        var book = new FriendBook();
        book.Ask(Seb, 0);
        book.OnAnswer(Seb, true);
        book.SetSelected(Seb, false);
        var restored = new FriendBook();
        restored.Load(book.Serialize());
        Assert.False(restored.IsSelectedFriend(Seb));
        Assert.True(restored.IsFriend(Seb));
    }
}

public class PlayerColourTests
{
    private const ulong Gerry = 76561198103969658, Seb = 76561198127254055;

    // CIE Lab (D65) and the CIE76 difference, enough to check the palette keeps apart what must not be confused.
    private static (double l, double a, double b) Lab(string hex)
    {
        Assert.True(PlayerColours.TryParse(hex, out (byte r, byte g, byte b) c), hex);
        double Lin(byte v) { double x = v / 255.0; return x <= 0.04045 ? x / 12.92 : Math.Pow((x + 0.055) / 1.055, 2.4); }
        double r = Lin(c.r), g = Lin(c.g), b = Lin(c.b);
        double X = (r * 0.4124 + g * 0.3576 + b * 0.1805) / 0.95047, Y = r * 0.2126 + g * 0.7152 + b * 0.0722, Z = (r * 0.0193 + g * 0.1192 + b * 0.9505) / 1.08883;
        double F(double t) => t > 0.008856 ? Math.Pow(t, 1 / 3.0) : 7.787 * t + 16 / 116.0;
        return (116 * F(Y) - 16, 500 * (F(X) - F(Y)), 200 * (F(Y) - F(Z)));
    }

    private static double DeltaE(string a, string b)
    {
        var x = Lab(a);
        var y = Lab(b);
        return Math.Sqrt((x.l - y.l) * (x.l - y.l) + (x.a - y.a) * (x.a - y.a) + (x.b - y.b) * (x.b - y.b));
    }

    private static string Hex((double r, double g, double b) c) =>
        PlayerColours.Hex((byte)Math.Round(c.r * 255), (byte)Math.Round(c.g * 255), (byte)Math.Round(c.b * 255));

    [Fact]
    public void ThePalette_HasEightValidColours()
    {
        Assert.Equal(8, PlayerColours.Palette.Length);
        Assert.All(PlayerColours.Palette, c => Assert.True(PlayerColours.TryParse(c, out _), c));
        Assert.Equal(PlayerColours.Palette.Length, PlayerColours.Palette.Distinct(StringComparer.OrdinalIgnoreCase).Count());
    }

    [Fact]
    public void ThePalette_KeepsAwayFromTheGamesMeaningColours()
    {
        foreach (string c in PlayerColours.Palette)
        foreach (string r in PlayerColours.Reserved)
            Assert.True(DeltaE(c, r) >= 30, c + " vs " + r + ": " + DeltaE(c, r));
    }

    [Fact]
    public void ThePalette_KeepsAwayFromTheOutdatedRed()
    {
        // The outdated contact's light grey-red (#DF6A65 for the vanilla theme's #FF140A) must not read as a player's ping colour.
        string outdated = Hex(StaleFade.Outdated((1.0, 0x14 / 255.0, 0x0A / 255.0)));
        foreach (string c in PlayerColours.Palette) Assert.True(DeltaE(c, outdated) >= 35, c + " vs outdated " + outdated);
    }

    [Fact]
    public void ThePaletteColours_AreApartAndBright()
    {
        string[] p = PlayerColours.Palette;
        for (int i = 0; i < p.Length; i++)
        {
            Assert.True(Lab(p[i]).l >= 60, p[i] + " is too dark for terrain");
            for (int j = i + 1; j < p.Length; j++) Assert.True(DeltaE(p[i], p[j]) >= 30, p[i] + " vs " + p[j]);
        }
    }

    [Fact]
    public void TheDefault_IsStablePerSteamIdAndSpreads()
    {
        Assert.Equal(PlayerColours.DefaultIndex(Seb), PlayerColours.DefaultIndex(Seb));
        Assert.Equal(new PlayerColourBook().Of(Seb), new PlayerColourBook().Of(Seb));
        var used = new HashSet<int>();
        for (ulong id = 76561198000000000; id < 76561198000000200; id++) used.Add(PlayerColours.DefaultIndex(id));
        Assert.Equal(PlayerColours.Palette.Length, used.Count);
    }

    [Fact]
    public void Cycling_GoesThroughThePaletteAndBackToTheDefault()
    {
        var book = new PlayerColourBook();
        string start = book.Of(Gerry);
        var seen = new List<string> { start };
        for (int i = 1; i < PlayerColours.Palette.Length; i++)
        {
            seen.Add(book.Next(Gerry));
            Assert.True(book.IsChosen(Gerry));
        }
        Assert.Equal(PlayerColours.Palette.Length, seen.Distinct().Count());
        Assert.Equal(start, book.Next(Gerry));
        Assert.False(book.IsChosen(Gerry));
    }

    [Fact]
    public void Choices_AreSavedAndLoadedPerSteamId()
    {
        var book = new PlayerColourBook();
        book.Next(Gerry);
        book.Next(Seb);
        book.Next(Seb);
        var again = new PlayerColourBook();
        Assert.Equal(2, again.Load(book.Serialize()));
        Assert.Equal(book.Of(Gerry), again.Of(Gerry));
        Assert.Equal(book.Of(Seb), again.Of(Seb));
    }

    [Fact]
    public void BrokenOrForeignColours_AreSkipped()
    {
        var book = new PlayerColourBook();
        Assert.Equal(0, book.Load("12:#123456;x:#FFFFFF;0:#FFFFFF;13;14:#FF40FF:1"));
        Assert.Equal(PlayerColours.Palette[PlayerColours.DefaultIndex(12)], book.Of(12));
    }

    [Fact]
    public void OldWingmanColours_AreTakenOverWhenInThePalette()
    {
        var book = new PlayerColourBook();
        string other = PlayerColours.Palette[(PlayerColours.DefaultIndex(Seb) + 3) % PlayerColours.Palette.Length];
        Assert.True(book.Migrate(Seb, other.ToLowerInvariant()));
        Assert.Equal(other, book.Of(Seb));
        Assert.False(book.Migrate(Gerry, "#4FD1C5"));
        Assert.False(book.IsChosen(Gerry));
        // A choice made since wins.
        Assert.False(book.Migrate(Seb, PlayerColours.Palette[PlayerColours.DefaultIndex(Seb)]));
    }

    [Theory]
    [InlineData("")]
    [InlineData("#12345")]
    [InlineData("123456#")]
    [InlineData("#GGGGGG")]
    public void BadHex_FailsToParse(string text) => Assert.False(PlayerColours.TryParse(text, out _));
}

public class ShareRuleTests
{
    private static readonly ulong[] Team = { 1, 2, 3 };
    private static bool Selected(ulong id) => id == 2;

    [Fact]
    public void Pings_GoToTheTeamWhileTeamIsOn() =>
        Assert.Equal(Team, ShareRules.Receivers(PingCategory.Ping, teamOn: true, Team, Selected));

    [Fact]
    public void Pings_GoOnlyToSelectedWingmenWithTeamOff() =>
        Assert.Equal(new ulong[] { 2 }, ShareRules.Receivers(PingCategory.Ping, teamOn: false, Team, Selected));

    [Fact]
    public void Waypoints_NeverGoToTheWholeTeam()
    {
        Assert.Equal(new ulong[] { 2 }, ShareRules.Receivers(PingCategory.Waypoint, teamOn: true, Team, Selected));
        Assert.Equal(new ulong[] { 2 }, ShareRules.Receivers(PingCategory.Waypoint, teamOn: false, Team, Selected));
    }

    [Fact]
    public void WaypointsAreTakenFromWingmenAndShownWhileSelected()
    {
        var book = new FriendBook();
        book.Ask(2, 0);
        book.OnAnswer(2, true);
        Assert.True(ShareRules.AcceptWaypointFrom(2, book));
        Assert.False(ShareRules.AcceptWaypointFrom(3, book));
        Assert.True(ShareRules.ShowWaypointsOf(2, 99, book));
        book.SetSelected(2, false);
        Assert.False(ShareRules.ShowWaypointsOf(2, 99, book));
        Assert.True(ShareRules.ShowWaypointsOf(99, 99, book));
    }
}
