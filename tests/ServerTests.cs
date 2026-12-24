using System.Collections.Generic;
using System.Linq;
using NOPings.Core;
using Xunit;

public class ServerWireTests
{
    private const ulong Gerry = 76561198103969658, Seb = 76561198127254055;

    private static WireMessage Decode(string line)
    {
        Assert.True(PingWire.TryDecode(line, out WireMessage m, out string error), error);
        return m;
    }

    private static string Error(string line)
    {
        Assert.False(PingWire.TryDecode(line, out _, out string error), line);
        return error;
    }

    [Fact]
    public void AServerPing_RoundTrips()
    {
        var p = new Ping(PingRules.ServerSender, 7, PingKind.Target, 1234.5, -987.6, 4242, 10, PingSource.MissionTarget, label: "SAM site A1", ttl: 300);
        string line = PingWire.ServerPing(p, 12.5);
        Assert.Equal("NOP1|S|7|M|T|1234.5|-987.6|4242|300000|2500|SAM site A1", line);
        WireMessage m = Decode(line);
        Assert.Equal(WireType.ServerPing, m.Type);
        Ping back = m.ToPing(100);
        Assert.Equal(PingRules.ServerSender, back.Sender);
        Assert.Equal(PingSource.MissionTarget, back.Source);
        Assert.Equal(PingKind.Target, back.Kind);
        Assert.Equal(4242u, back.UnitId);
        Assert.Equal("SAM site A1", back.Label);
        Assert.Equal(300, back.Ttl, 3);
        Assert.Equal(97.5, back.Created, 3);
        Assert.True(back.IsServer);
    }

    [Fact]
    public void ServerGroundPings_AndSources_RoundTrip()
    {
        foreach (PingSource s in new[] { PingSource.MissionTarget, PingSource.AcceptedRequest, PingSource.Objective })
        {
            var p = new Ping(PingRules.ServerSender, 3, PingKind.Ground, 0, 0, 0, 0, s, label: "", ttl: 0);
            Ping back = Decode(PingWire.ServerPing(p, 0)).ToPing(0);
            Assert.Equal(s, back.Source);
            Assert.Equal(0, back.Ttl);
            Assert.Equal("", back.Label);
        }
    }

    [Fact]
    public void Labels_AreCleaned()
    {
        Assert.Equal("a?b ?c", PingWire.CleanLabel("  a|b äc  "));
        Assert.Equal(PingWire.MaxLabel, PingWire.CleanLabel(new string('x', 200)).Length);
        Assert.Equal("", PingWire.CleanLabel(null));
    }

    [Fact]
    public void AServerPingFromAPlayer_IsRefusedByTheEncoder() =>
        Assert.Throws<System.ArgumentException>(() => PingWire.ServerPing(new Ping(Gerry, 1, PingKind.Ground, 0, 0, 0, 0), 0));

    [Theory]
    [InlineData("NOP1|S|7|X|G|0.0|0.0|0|0|0|x", "bad source")]
    [InlineData("NOP1|S|7|M|T|0.0|0.0|0|0|0|x", "target without a unit")]
    [InlineData("NOP1|S|7|M|G|0.0|0.0|5|0|0|x", "ground ping with a unit")]
    [InlineData("NOP1|S|0|M|G|0.0|0.0|0|0|0|x", "bad id")]
    [InlineData("NOP1|S|7|M|G|0.0|0.0|0|99999999999|0|x", "bad ttl")]
    [InlineData("NOP1|S|7|M|G|0.0|0.0|0|0|0|a|b", "expected 11 fields, got 12")]
    [InlineData("NOP1|E|P", "bad source")]
    [InlineData("NOP1|M|76561198103969658|1,x", "bad wingman list")]
    [InlineData("NOP1|T|76561198103969658|2", "bad switch")]
    [InlineData("NOP1|V|76561198103969658|1|0", "bad done list")]
    public void BrokenServerLines_AreRejected(string line, string error) => Assert.Equal(error, Error(line));

    [Fact]
    public void ALongLabel_IsRejected() => Assert.Equal("label too long", Error("NOP1|S|7|M|G|0.0|0.0|0|0|0|" + new string('x', 49)));

    [Fact]
    public void RemoveAndClear_RoundTrip()
    {
        WireMessage q = Decode(PingWire.ServerRemove(9));
        Assert.Equal(WireType.ServerRemove, q.Type);
        Assert.Equal(9u, q.Id);
        WireMessage e = Decode(PingWire.ServerClear(PingSource.Objective));
        Assert.Equal(WireType.ServerClear, e.Type);
        Assert.Equal(PingSource.Objective, e.Source);
    }

    [Fact]
    public void ClientStateLines_RoundTrip()
    {
        WireMessage m = Decode(PingWire.WingmanList(Gerry, new[] { Seb, Seb, Gerry, 0UL }));
        Assert.Equal(WireType.WingmanList, m.Type);
        Assert.Equal(new[] { Seb }, m.Wingmen);
        Assert.Empty(Decode(PingWire.WingmanList(Gerry, new ulong[0])).Wingmen);
        WireMessage t = Decode(PingWire.TeamShare(Gerry, false));
        Assert.Equal(WireType.TeamShare, t.Type);
        Assert.False(t.Accept);
        WireMessage v = Decode(PingWire.RouteState(Gerry, 12, new uint[] { 10, 11, 0 }));
        Assert.Equal(WireType.RouteState, v.Type);
        Assert.Equal(12u, v.Current);
        Assert.Equal(new uint[] { 10, 11 }, v.Done);
    }

    [Fact]
    public void ServerPings_HaveTheirOwnLifetimeAndNoPlayerCap()
    {
        var book = new PingBook(new PingLimits(maxPerSender: 2));
        for (uint i = 1; i <= 10; i++)
            Assert.Equal(AddResult.Added, book.Add(new Ping(PingRules.ServerSender, i, PingKind.Ground, i, 0, 0, 0, PingSource.Objective, ttl: 0), 0));
        Assert.Equal(10, book.Of(PingRules.ServerSender).Count);
        // Until removed: no expiry.
        Assert.Empty(book.Sweep(1e7));
        book.Add(new Ping(PingRules.ServerSender, 50, PingKind.Ground, 0, 0, 0, 0, PingSource.MissionTarget, ttl: 30), 0);
        Assert.Single(book.Sweep(31));
        // The player cap of 2 leaves the server's markers alone.
        Assert.Equal(10, book.Of(PingRules.ServerSender).Count);
    }
}

public class ServerPeersTests
{
    [Fact]
    public void Hellos_FollowTheScheduleUntilAnswered()
    {
        var peers = new ServerPeers();
        peers.OnConnected(1, 100);
        Assert.Equal(new[] { 1 }, peers.DueHellos(100));
        Assert.Empty(peers.DueHellos(101));
        Assert.Equal(new[] { 1 }, peers.DueHellos(102));
        Assert.True(peers.OnAck(1, 103));
        Assert.True(peers.IsLinked(1));
        Assert.False(peers.OnAck(1, 104));
        Assert.Empty(peers.DueHellos(200));
    }

    [Fact]
    public void AVanillaClient_GetsFiveHellosThenSilence()
    {
        var peers = new ServerPeers();
        peers.OnConnected(2, 0);
        int sent = 0;
        for (double t = 0; t < 120; t += 0.5) sent += peers.DueHellos(t).Count;
        Assert.Equal(ServerPeers.HelloSchedule.Length, sent);
        Assert.True(peers.GaveUp(2));
        Assert.False(peers.IsLinked(2));
    }

    [Fact]
    public void ALateAnswer_StillLinks_AndALeaverIsForgotten()
    {
        var peers = new ServerPeers();
        Assert.True(peers.OnAck(5, 0));
        Assert.True(peers.IsLinked(5));
        peers.OnDisconnected(5);
        Assert.False(peers.Knows(5));
        peers.OnConnected(5, 10);
        Assert.False(peers.IsLinked(5));
    }

    [Fact]
    public void AClient_StaysSilentUntilTheHello()
    {
        var link = new ClientLink();
        Assert.False(link.Linked);
        Assert.True(link.OnHello());
        Assert.False(link.OnHello());
        Assert.True(link.Linked);
        link.Reset();
        Assert.False(link.Linked);
        Assert.True(link.OnHello());
    }
}

public class TombstoneTests
{
    private const ulong Gerry = 76561198103969658;

    [Fact]
    public void ALateCopyOfARemovedPing_IsStale()
    {
        var t = new Tombstones();
        var p = new Ping(Gerry, 4, PingKind.Ground, 0, 0, 0, 10);
        Assert.False(t.IsStale(p, 11));
        t.Removed(Gerry, 4, 12);
        Assert.True(t.IsStale(p, 13));
        Assert.False(t.IsStale(p, 12 + Tombstones.Keep + 1));
    }

    [Fact]
    public void PingsMadeBeforeAClear_AreStale_NewOnesAreNot()
    {
        var t = new Tombstones();
        t.Cleared(Gerry, 20);
        Assert.True(t.IsStale(new Ping(Gerry, 1, PingKind.Ground, 0, 0, 0, 15), 21));
        Assert.False(t.IsStale(new Ping(Gerry, 2, PingKind.Ground, 0, 0, 0, 20.5), 21));
        t.Sweep(20 + Tombstones.Keep + 1);
        Assert.False(t.IsStale(new Ping(Gerry, 1, PingKind.Ground, 0, 0, 0, 15), 21));
    }

    [Fact]
    public void TheSameCopyTwice_ReplacesInTheBook()
    {
        var book = new PingBook();
        var p = new Ping(Gerry, 9, PingKind.Ground, 1, 2, 0, 0);
        Assert.Equal(AddResult.Added, book.Add(p, 1));
        Assert.Equal(AddResult.Replaced, book.Add(new Ping(Gerry, 9, PingKind.Ground, 1, 2, 0, 0.2), 1));
        Assert.Single(book.Snapshot(1));
    }
}

public class ServerCopiesTests
{
    private const ulong Gerry = 76561198103969658, Seb = 76561198127254055, Ann = 76561198000000001;
    private const string Blue = "Boscali", Red = "Primeva";

    private static WireMessage M(string line)
    {
        Assert.True(PingWire.TryDecode(line, out WireMessage m, out string error), error);
        return m;
    }

    private static string PingLine(ulong sender, uint id, double x = 100) =>
        PingWire.Encode(new Ping(sender, id, PingKind.Ground, x, 0, 0, 0), 0);

    [Fact]
    public void APlayersCopy_IsKeptPerTeam()
    {
        var c = new ServerCopies();
        CopyResult r = c.Apply(Gerry, Blue, "Gerry", M(PingLine(Gerry, 1)), 0);
        Assert.Null(r.Rejected);
        Assert.Single(r.Placed);
        Assert.True(r.Relay);
        c.Apply(Ann, Red, "Ann", M(PingLine(Ann, 1)), 0);
        Assert.Single(c.PingsOf(Blue, 1));
        Assert.Single(c.PingsOf(Red, 1));
        Assert.Equal(2, c.PingsOf(null, 1).Count);
        Assert.Equal(Blue, c.TeamOf(Gerry));
        Assert.Equal("Gerry", c.NameOf(Gerry));
    }

    [Fact]
    public void SomeoneElsesLine_IsRejected()
    {
        var c = new ServerCopies();
        CopyResult r = c.Apply(Gerry, Blue, "Gerry", M(PingLine(Seb, 1)), 0);
        Assert.NotNull(r.Rejected);
        Assert.Empty(c.PingsOf(null, 1));
    }

    [Fact]
    public void ServerLinesFromAClient_AreRejected()
    {
        var c = new ServerCopies();
        WireMessage fake = M(PingWire.ServerRemove(1));
        Assert.NotNull(c.Apply(Gerry, Blue, "Gerry", fake, 0).Rejected);
        Assert.NotNull(c.Apply(Gerry, Blue, "Gerry", M(PingWire.FriendRequest(Gerry)), 0).Rejected);
    }

    [Fact]
    public void NoTeam_NoCopy() => Assert.NotNull(new ServerCopies().Apply(Gerry, null, "Gerry", M(PingLine(Gerry, 1)), 0).Rejected);

    [Fact]
    public void WithTeamOff_PingsAreKeptButNotRelayed()
    {
        var c = new ServerCopies();
        c.Apply(Gerry, Blue, "Gerry", M(PingWire.TeamShare(Gerry, false)), 0);
        CopyResult r = c.Apply(Gerry, Blue, "Gerry", M(PingLine(Gerry, 1)), 0);
        Assert.False(r.Relay);
        Assert.Single(c.PingsOf(Blue, 1));
        Assert.Empty(c.RelayFor(Blue, Seb, 1));
    }

    [Fact]
    public void WaypointsAreKept_NeverRelayed_WithTheirRouteState()
    {
        var c = new ServerCopies();
        var wp1 = new Ping(Gerry, 10, PingKind.Waypoint, 0, 0, 0, 0, PingSource.Player, 1, 9144);
        var wp2 = new Ping(Gerry, 11, PingKind.Waypoint, 5000, 0, 0, 0, PingSource.Player, 2, 9144);
        Assert.False(c.Apply(Gerry, Blue, "Gerry", M(PingWire.Encode(wp1, 0)), 0).Relay);
        c.Apply(Gerry, Blue, "Gerry", M(PingWire.Encode(wp2, 0)), 0);
        c.Apply(Gerry, Blue, "Gerry", M(PingWire.RouteState(Gerry, 11, new uint[] { 10 })), 0);
        List<Ping> wps = c.WaypointsOf(Blue, 1);
        Assert.Equal(2, wps.Count);
        Assert.True(c.IsDone(wps.First(p => p.Id == 10)));
        Assert.True(c.IsCurrent(wps.First(p => p.Id == 11)));
        Assert.Empty(c.PingsOf(Blue, 1));
    }

    [Fact]
    public void RemoveAndClear_ReportWhatWent()
    {
        var c = new ServerCopies();
        c.Apply(Gerry, Blue, "Gerry", M(PingLine(Gerry, 1)), 0);
        c.Apply(Gerry, Blue, "Gerry", M(PingLine(Gerry, 2)), 0);
        CopyResult removed = c.Apply(Gerry, Blue, "Gerry", M(PingWire.Remove(Gerry, 1)), 0);
        Assert.Single(removed.Removed);
        Assert.True(removed.Relay);
        CopyResult cleared = c.Apply(Gerry, Blue, "Gerry", M(PingWire.Clear(Gerry)), 0);
        Assert.Single(cleared.Removed);
        Assert.Empty(c.PingsOf(null, 1));
    }

    [Fact]
    public void ChangingSides_DropsTheOldSidesMarks()
    {
        var c = new ServerCopies();
        c.Apply(Gerry, Blue, "Gerry", M(PingLine(Gerry, 1)), 0);
        CopyResult r = c.Apply(Gerry, Red, "Gerry", M(PingLine(Gerry, 2)), 0);
        Assert.Single(r.Removed);
        Assert.Empty(c.PingsOf(Blue, 1));
        Assert.Single(c.PingsOf(Red, 1));
    }

    [Fact]
    public void Leaving_DropsEverything()
    {
        var c = new ServerCopies();
        c.Apply(Gerry, Blue, "Gerry", M(PingLine(Gerry, 1)), 0);
        c.Apply(Gerry, Blue, "Gerry", M(PingWire.WingmanList(Gerry, new[] { Seb })), 0);
        Assert.Single(c.Drop(Gerry));
        Assert.Empty(c.PingsOf(null, 1));
        Assert.Null(c.TeamOf(Gerry));
        Assert.Empty(c.Links(null));
    }

    [Fact]
    public void Copies_Stay_UntilTheirUnitIsGone()
    {
        // Phase 26: no timer; the clients drop a ping on a destroyed unit without a message, so the server does it itself.
        var c = new ServerCopies();
        c.Apply(Gerry, Blue, "Gerry", M(PingWire.Encode(new Ping(Gerry, 1, PingKind.Ground, 0, 0, 0, 0), 0)), 0);
        c.Apply(Gerry, Blue, "Gerry", M(PingWire.Encode(new Ping(Gerry, 2, PingKind.Target, 0, 0, 77, 0), 0)), 0);
        c.Apply(Gerry, Blue, "Gerry", M(PingWire.Encode(new Ping(Gerry, 3, PingKind.Target, 0, 0, 78, 0), 0)), 0);
        Assert.Empty(c.Sweep(100000));
        Assert.Equal(3, c.RelayFor(Blue, Seb, 100000).Count);
        Assert.Equal(2u, Assert.Single(c.DropTargets(u => u == 77, 100000)).Id);
        Assert.Equal(new uint[] { 1, 3 }, c.PingsOf(Blue, 100000).Select(p => p.Id).OrderBy(i => i));
    }

    [Fact]
    public void WingmanLinks_AreUniqueAndWithinATeam()
    {
        var c = new ServerCopies();
        c.Apply(Gerry, Blue, "Gerry", M(PingWire.WingmanList(Gerry, new[] { Seb, Ann })), 0);
        c.Apply(Seb, Blue, "Seb", M(PingWire.WingmanList(Seb, new[] { Gerry })), 0);
        c.Apply(Ann, Red, "Ann", M(PingWire.WingmanList(Ann, new[] { Gerry })), 0);
        List<(ulong a, ulong b, string team)> links = c.Links(null);
        Assert.Single(links);
        Assert.Equal((System.Math.Min(Gerry, Seb), System.Math.Max(Gerry, Seb), Blue), links[0]);
        Assert.Empty(c.Links(Red));
    }

    [Fact]
    public void ALateJoiner_GetsTheTeamsSharedPings_NotHisOwn()
    {
        var c = new ServerCopies();
        c.Apply(Gerry, Blue, "Gerry", M(PingLine(Gerry, 1)), 0);
        c.Apply(Seb, Blue, "Seb", M(PingLine(Seb, 1)), 0);
        c.Apply(Ann, Red, "Ann", M(PingLine(Ann, 1)), 0);
        Assert.Equal(new[] { Gerry }, c.RelayFor(Blue, Seb, 1).Select(p => p.Sender));
    }
}

public class ServerCopiesPhase89Tests
{
    private const ulong Gerry = 76561198103969658, Seb = 76561198127254055;
    private const string Blue = "Boscali";

    private static WireMessage M(string line)
    {
        Assert.True(PingWire.TryDecode(line, out WireMessage m, out string error), error);
        return m;
    }

    private static Ping Wp(uint id, double? alt = 9144) => new Ping(Gerry, id, PingKind.Waypoint, 100, 200, 0, 0, PingSource.Player, (int)id, alt);

    [Fact]
    public void AnOldFollowCopy_IsDropped()
    {
        var c = new ServerCopies();
        CopyResult r = c.Apply(Gerry, Blue, "Gerry", M("NOP1|W|76561198103969658|2|L|0|5.0|6.0|G|4711|0"), 0);
        Assert.NotNull(r.Rejected);
        Assert.Empty(r.Placed);
        Assert.Empty(c.WaypointsOf(null, 0));
    }

    [Fact]
    public void ARadius_IsKeptWithItsWaypoint_AndGoesWithIt()
    {
        var c = new ServerCopies();
        c.Apply(Gerry, Blue, "Gerry", M(PingWire.Encode(Wp(5), 0)), 0);
        CopyResult r = c.Apply(Gerry, Blue, "Gerry", M(PingWire.Radius(Gerry, 5, 1852)), 0);
        Assert.Null(r.Rejected);
        Assert.False(r.Relay);
        Ping copy = c.WaypointsOf(Blue, 0).Single();
        Assert.Equal(1852, c.RadiusOf(copy));
        // A new height (the same id again) keeps the radius.
        c.Apply(Gerry, Blue, "Gerry", M(PingWire.Encode(WaypointEdit.WithAltitude(Wp(5), null), 0)), 1);
        Ping changed = c.WaypointsOf(Blue, 1).Single();
        Assert.Null(changed.Altitude);
        Assert.Equal(1852, c.RadiusOf(changed));
        c.Apply(Gerry, Blue, "Gerry", M(PingWire.Remove(Gerry, 5)), 2);
        Assert.Null(c.RadiusOf(changed));
    }

    [Fact]
    public void ARadius_ForNoWaypoint_IsRejected()
    {
        var c = new ServerCopies();
        Assert.NotNull(c.Apply(Gerry, Blue, "Gerry", M(PingWire.Radius(Gerry, 5, 1852)), 0).Rejected);
        c.Apply(Gerry, Blue, "Gerry", M(PingWire.Encode(new Ping(Gerry, 6, PingKind.Ground, 0, 0, 0, 0), 0)), 0);
        Assert.NotNull(c.Apply(Gerry, Blue, "Gerry", M(PingWire.Radius(Gerry, 6, 1852)), 0).Rejected);
        // Someone else's radius, as any line for someone else.
        c.Apply(Seb, Blue, "Seb", M(PingWire.Encode(new Ping(Seb, 1, PingKind.Waypoint, 0, 0, 0, 0, PingSource.Player, 1), 0)), 0);
        Assert.NotNull(c.Apply(Gerry, Blue, "Gerry", M(PingWire.Radius(Seb, 1, 1852)), 0).Rejected);
    }

    [Fact]
    public void ARadius_GoesWhenThePlayerLeaves()
    {
        var c = new ServerCopies();
        c.Apply(Gerry, Blue, "Gerry", M(PingWire.Encode(Wp(5), 0)), 0);
        c.Apply(Gerry, Blue, "Gerry", M(PingWire.Radius(Gerry, 5, 926)), 0);
        Ping copy = c.WaypointsOf(Blue, 0).Single();
        c.Drop(Gerry);
        Assert.Null(c.RadiusOf(copy));
    }
}

public class ServerPingsTests
{
    [Fact]
    public void Markers_ArePerTeamWithIds()
    {
        var s = new ServerPings();
        uint a = s.Place("Boscali", PingSource.MissionTarget, 100, 200, 0, "Factory", 0, 0);
        uint b = s.Place("Primeva", PingSource.Objective, 1, 2, 77, "SAM", 60, 0);
        Assert.True(a > 0 && b > 0 && a != b);
        Assert.Single(s.Of("Boscali", 1));
        Assert.Equal(PingKind.Target, s.Of("Primeva", 1)[0].ping.Kind);
        Assert.Equal(PingKind.Ground, s.Of("Boscali", 1)[0].ping.Kind);
        Assert.Equal(2, s.Of(null, 1).Count);
    }

    [Fact]
    public void BadPlacements_GiveZero()
    {
        var s = new ServerPings();
        Assert.Equal(0u, s.Place(null, PingSource.Objective, 0, 0, 0, "", 0, 0));
        Assert.Equal(0u, s.Place("Boscali", PingSource.Player, 0, 0, 0, "", 0, 0));
        Assert.Equal(0u, s.Place("Boscali", PingSource.Objective, double.NaN, 0, 0, "", 0, 0));
        for (int i = 0; i < PingLimits.MaxServerPings; i++) Assert.True(s.Place("Boscali", PingSource.Objective, i, 0, 0, "", 0, 0) > 0);
        Assert.Equal(0u, s.Place("Boscali", PingSource.Objective, 0, 0, 0, "", 0, 0));
        Assert.True(s.Place("Primeva", PingSource.Objective, 0, 0, 0, "", 0, 0) > 0);
    }

    [Fact]
    public void RemoveClearAndExpiry()
    {
        var s = new ServerPings();
        uint a = s.Place("Boscali", PingSource.MissionTarget, 0, 0, 0, "", 0, 0);
        s.Place("Boscali", PingSource.MissionTarget, 1, 0, 0, "", 0, 0);
        s.Place("Boscali", PingSource.Objective, 2, 0, 0, "", 30, 0);
        Assert.Equal("Boscali", s.Remove(a));
        Assert.Null(s.Remove(a));
        Assert.Single(s.Clear("Boscali", PingSource.MissionTarget));
        Assert.Single(s.Sweep(31));
        Assert.Empty(s.Of(null, 31));
    }

    [Fact]
    public void Labels_AreCleanedWhenPlaced()
    {
        var s = new ServerPings();
        s.Place("Boscali", PingSource.Objective, 0, 0, 0, "Take|hold", 0, 0);
        Assert.Equal("Take?hold", s.Of("Boscali", 0)[0].ping.Label);
    }
}

public class ServerViewTests
{
    private const ulong Gerry = 76561198103969658;

    [Fact]
    public void APlayerPingView_CarriesSenderColourAndTimes()
    {
        var p = new Ping(Gerry, 3, PingKind.Target, 10, 20, 99, 100);
        PingView v = ServerViews.OfPlayerPing(p, "Boscali", "Gerry", 130, new PingLimits());
        Assert.Equal("player", v.Source);
        Assert.Equal("target", v.Kind);
        Assert.Equal(99u, v.UnitId);
        Assert.Equal(30, v.AgeSeconds, 6);
        // -1: until removed, as the API says for a server ping without a TTL (phase 26).
        Assert.Equal(-1, v.RemainingSeconds);
        Assert.Equal(PlayerColours.Palette[PlayerColours.DefaultIndex(Gerry)], v.Colour);
        Assert.Equal(Gerry, v.SenderSteamId);
    }

    [Fact]
    public void AServerPingView_HasNoSenderAndTheServerColour()
    {
        var p = new Ping(PingRules.ServerSender, 5, PingKind.Ground, 0, 0, 0, 0, PingSource.AcceptedRequest, label: "CAS", ttl: 0);
        PingView v = ServerViews.OfServerPing(p, "Primeva", 10);
        Assert.Equal("accepted_request", v.Source);
        Assert.Equal(-1, v.RemainingSeconds);
        Assert.Equal(0UL, v.SenderSteamId);
        Assert.Equal("CAS", v.Label);
        Assert.Equal(ServerViews.ServerColour, v.Colour);
        Assert.Equal(5, v.Id);
    }

    [Fact]
    public void WaypointViews_NameAndFollow()
    {
        var wp = new Ping(Gerry, 10, PingKind.Waypoint, 0, 0, 0, 0, PingSource.Player, 2, 6096);
        WaypointView v = ServerViews.OfWaypoint(wp, "Boscali", "Gerry", done: true, current: false);
        Assert.Equal("WP2", v.Name);
        Assert.Equal(6096, v.AltitudeMetres);
        Assert.True(v.Done);
        // Phase 9: follow waypoints are retired; PingApi v1 keeps the flag, always false.
        Assert.False(v.Follow);
    }

    [Fact]
    public void ApiIds_ArePositive() => Assert.Equal(1, ServerViews.ApiId(0x80000001));

    [Fact]
    public void Names_OfSourcesAndKinds()
    {
        Assert.Equal("mission_target", ServerViews.SourceName(PingSource.MissionTarget));
        Assert.Equal("objective", ServerViews.SourceName(PingSource.Objective));
        Assert.Equal("player", ServerViews.SourceName(PingSource.Player));
        Assert.Equal("ground", ServerViews.KindName(PingKind.Ground));
    }
}
