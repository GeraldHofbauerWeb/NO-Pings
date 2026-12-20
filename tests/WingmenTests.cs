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
        book.SetColour(Seb, "#4fd1c5");
        book.OnRequest(Gerry, 0);
        string line = book.Serialize();
        Assert.Equal("76561190000000001:0:;76561198127254055:1:#4FD1C5", line);

        var again = new FriendBook();
        Assert.Equal(2, again.Load(line));
        Assert.True(again.IsSelectedFriend(Seb));
        Assert.True(again.IsFriend(Third));
        Assert.False(again.IsSelectedFriend(Third));
        Assert.Equal("#4FD1C5", again.Get(Seb).Colour);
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

public class FriendColourTests
{
    [Fact]
    public void TheColour_IsStablePerSteamId()
    {
        Assert.Equal(FriendColours.FromSteamId(76561198127254055), FriendColours.FromSteamId(76561198127254055));
        Assert.NotEqual(FriendColours.FromSteamId(76561198127254055), FriendColours.FromSteamId(76561198127254056));
    }

    [Fact]
    public void Colours_AreValidHexAndAvoidHostileRed()
    {
        for (ulong id = 76561198000000000; id < 76561198000000400; id++)
        {
            string c = FriendColours.FromSteamId(id);
            Assert.True(FriendColours.TryParse(c, out (byte r, byte g, byte b) rgb), c);
            bool reddish = rgb.r > 200 && rgb.g < 120 && rgb.b < 120;
            Assert.False(reddish, c);
        }
    }

    [Fact]
    public void Hsv_HitsThePrimaries()
    {
        Assert.Equal("#FF0000", FriendColours.FromHsv(0, 1, 1));
        Assert.Equal("#00FF00", FriendColours.FromHsv(120, 1, 1));
        Assert.Equal("#0000FF", FriendColours.FromHsv(240, 1, 1));
    }

    [Fact]
    public void Next_CyclesThroughThePaletteAndBackToAutomatic()
    {
        string c = FriendColours.Next(null);
        Assert.Equal(FriendColours.Palette[0], c);
        for (int i = 1; i < FriendColours.Palette.Length; i++) c = FriendColours.Next(c);
        Assert.Equal(FriendColours.Palette.Last(), c);
        Assert.Null(FriendColours.Next(c));
    }

    [Theory]
    [InlineData("#12345")]
    [InlineData("123456")]
    [InlineData("#GG0000")]
    [InlineData(null)]
    public void BadHex_FailsToParse(string text) => Assert.False(FriendColours.TryParse(text, out _));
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
