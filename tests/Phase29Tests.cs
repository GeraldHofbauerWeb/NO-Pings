using System.Collections.Generic;
using System.Linq;
using NOPings.Core;
using Xunit;

// Phase 29 (Seb, 2026-12-26): four synced player colours, the wingman's ORDERS line on the map.
public class PlayerColourChoiceTests
{
    private const ulong Gerry = 76561198103969658, Seb = 76561198127254055;

    [Fact]
    public void Everyone_StartsGreen()
    {
        var book = new PlayerColourBook();
        Assert.Equal("#00FF00", book.Of(Gerry, Gerry));
        Assert.Equal("#00FF00", book.Of(Seb, Gerry));
        Assert.Equal(0, book.Revision);
    }

    [Fact]
    public void TheOwnChoice_IsOnlyMine()
    {
        var book = new PlayerColourBook();
        Assert.True(book.SetOwn(2));
        Assert.False(book.SetOwn(2));
        Assert.False(book.SetOwn(4));
        Assert.Equal(2, book.IndexOf(Gerry, Gerry));
        Assert.Equal(0, book.IndexOf(Seb, Gerry));
        // Before the own Steam ID is known (0), nobody is taken for the player.
        Assert.Equal(0, book.IndexOf(0, 0));
    }

    [Fact]
    public void ATeammatesChoice_ShowsUntilHeLeaves()
    {
        var book = new PlayerColourBook();
        Assert.True(book.SetOther(Seb, 3));
        Assert.False(book.SetOther(Seb, 3));
        Assert.Equal(3, book.IndexOf(Seb, Gerry));
        Assert.Equal(0, book.IndexOf(Gerry, Gerry));
        int r = book.Revision;
        book.Forget(Seb);
        Assert.Equal(0, book.IndexOf(Seb, Gerry));
        Assert.True(book.Revision > r);
        Assert.False(book.SetOther(0, 1));
        Assert.False(book.SetOther(Seb, -1));
    }

    [Theory]
    [InlineData(1, 0)]
    [InlineData(4, 3)]
    [InlineData(0, 0)]
    [InlineData(5, 0)]
    [InlineData(-2, 0)]
    public void TheSavedNumber_IsCheckedOnLoad(int saved, int index) => Assert.Equal(index, PlayerColours.FromNumber(saved));

    [Fact]
    public void ARecolouredRow_StaysOnTheViewersSide()
    {
        // The wire carries the number; the shade comes from the viewer's own set.
        var mine = new PingColourSet();
        mine.Set(ColourSlots.Player(2), "#123456");
        Assert.True(PingWire.TryDecode(PingWire.PlayerColour(Seb, 2), out WireMessage m, out _));
        Assert.Equal("#123456", mine.Player(m.ColourIndex));
        Assert.Equal("#F2FF00", new PingColourSet().Player(m.ColourIndex));
    }

    [Fact]
    public void OldPlayerRows_AreDropped_OtherColoursStay()
    {
        var set = new PingColourSet();
        int n = set.Load("{\"version\": 4, \"colours\": {\"player1\": \"#111111\", \"player8\": \"#222222\", \"wingman\": \"#ABCDEF\"}}", out _);
        Assert.Equal(1, n);
        for (int i = 0; i < 4; i++) Assert.Equal(PlayerColours.Palette[i], set.Player(i));
        Assert.Equal("#ABCDEF", set.WingmanColour);
    }
}

public class PlayerColourWireTests
{
    private const ulong Gerry = 76561198103969658, Seb = 76561198127254055;

    [Fact]
    public void TheLine_CarriesTheNumber()
    {
        for (int i = 0; i < 4; i++)
        {
            string line = PingWire.PlayerColour(Gerry, i);
            Assert.Equal("NOP1|O|76561198103969658|" + (i + 1), line);
            Assert.True(PingWire.TryDecode(line, out WireMessage m, out string error), error);
            Assert.Equal(WireType.PlayerColour, m.Type);
            Assert.Equal(Gerry, m.Sender);
            Assert.Equal(i, m.ColourIndex);
        }
    }

    [Theory]
    [InlineData("NOP1|O|76561198103969658|0")]
    [InlineData("NOP1|O|76561198103969658|5")]
    [InlineData("NOP1|O|76561198103969658|-1")]
    [InlineData("NOP1|O|76561198103969658|4294967297")]
    [InlineData("NOP1|O|76561198103969658|#FF40FF")]
    [InlineData("NOP1|O|76561198103969658|")]
    [InlineData("NOP1|O|76561198103969658")]
    [InlineData("NOP1|O|76561198103969658|1|2")]
    [InlineData("NOP1|O|0|1")]
    public void BrokenLines_AreRejected(string line) => Assert.False(PingWire.TryDecode(line, out _, out _));

    private static CopyResult Apply(ServerCopies copies, ulong player, string team, string line)
    {
        Assert.True(PingWire.TryDecode(line, out WireMessage m, out string error), error);
        return copies.Apply(player, team, "x", m, 10);
    }

    [Fact]
    public void TheServer_RelaysAndKeepsTheColour()
    {
        var copies = new ServerCopies();
        Apply(copies, Seb, "Boscali", PingWire.TeamShare(Seb, false));
        CopyResult r = Apply(copies, Seb, "Boscali", PingWire.PlayerColour(Seb, 2));
        Assert.Null(r.Rejected);
        // Also with the Team switch off: his wingmen see his waypoints in it.
        Assert.True(r.Relay);
        Assert.Equal(2, copies.ColourOf(Seb));
        Assert.Equal(0, copies.ColourOf(Gerry));
        Assert.Equal("#F2FF00", ServerViews.OfPlayerPing(new Ping(Seb, 1, PingKind.Ground, 0, 0, 0, 0), "Boscali", "Seb", 1, null, copies.ColourOf(Seb)).Colour);
    }

    [Fact]
    public void SomeoneElsesColour_IsRejected()
    {
        var copies = new ServerCopies();
        Assert.NotNull(Apply(copies, Gerry, "Boscali", PingWire.PlayerColour(Seb, 2)).Rejected);
        Assert.Equal(0, copies.ColourOf(Seb));
    }

    [Fact]
    public void ALateJoiner_GetsHisTeamsColoursOnly()
    {
        var copies = new ServerCopies();
        Apply(copies, Seb, "Boscali", PingWire.PlayerColour(Seb, 1));
        Apply(copies, 7, "Primeva", PingWire.PlayerColour(7, 3));
        // An older client that never sent a colour is not in the list.
        Apply(copies, 8, "Boscali", PingWire.TeamShare(8, true));
        Assert.Equal(new[] { (Seb, 1) }, copies.ColoursFor("Boscali", Gerry));
        Assert.Empty(copies.ColoursFor("Boscali", Seb));
        copies.Drop(Seb);
        Assert.Empty(copies.ColoursFor("Boscali", Gerry));
    }
}

public class WingmanOrdersTests
{
    private static string Text(out bool line, params (string, bool)[] targets) => WingmanInfo.OrdersText("Seb", targets, out line);

    [Fact]
    public void NoTarget_IsTheNameOnly()
    {
        Assert.Equal("Seb", Text(out bool line));
        Assert.False(line);
        Assert.Equal("Seb", WingmanInfo.OrdersText("Seb", null, out line));
        Assert.False(line);
    }

    [Fact]
    public void OneTarget_ShowsItsCodeAndTheLine()
    {
        Assert.Equal("Seb\nSAM", Text(out bool line, ("SAM", true)));
        Assert.True(line);
    }

    [Fact]
    public void SeveralTargets_AreCounted()
    {
        Assert.Equal("Seb\nSAM +2", Text(out bool line, ("SAM", true), ("MBT", true), ("APC", true)));
        Assert.True(line);
        // One without a known position does not count.
        Assert.Equal("Seb\nSAM +1", Text(out line, ("SAM", true), ("MBT", false), ("APC", true)));
    }

    [Fact]
    public void AnUnknownTarget_GivesNothingAway()
    {
        Assert.Equal("Seb", Text(out bool line, ("SAM", false), ("MBT", true)));
        Assert.False(line);
    }
}
