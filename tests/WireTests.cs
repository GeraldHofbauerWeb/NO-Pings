using System.Text;
using NOPings.Core;
using Xunit;

public class WireTests
{
    private const ulong Gerry = 76561198103969658;

    [Fact]
    public void GroundPing_RoundTrips()
    {
        var ping = new Ping(Gerry, 7, PingKind.Ground, -12345.67, 8901.23, 0, created: 10);
        string text = PingWire.Encode(ping, now: 12.5);
        Assert.Equal("NOP1|P|76561198103969658|7|G|-12345.7|8901.2|0|2500", text);
        Assert.True(PingWire.TryDecode(text, out WireMessage m, out string error), error);
        Assert.Equal(WireType.Ping, m.Type);
        Assert.Equal(Gerry, m.Sender);
        Assert.Equal(7u, m.Id);
        Assert.Equal(PingKind.Ground, m.Kind);
        Assert.Equal(-12345.7, m.X, 6);
        Assert.Equal(8901.2, m.Z, 6);
        Assert.Equal(2500, m.AgeMs);
        Ping back = m.ToPing(now: 100);
        Assert.Equal(97.5, back.Created, 6);
    }

    [Fact]
    public void TargetPing_CarriesTheUnit()
    {
        string text = PingWire.Encode(new Ping(Gerry, 1, PingKind.Target, 1, 2, 4242, 0), 0);
        Assert.True(PingWire.TryDecode(text, out WireMessage m, out _));
        Assert.Equal(PingKind.Target, m.Kind);
        Assert.Equal(4242u, m.UnitId);
    }

    [Fact]
    public void HelloRemoveClear_RoundTrip()
    {
        Assert.True(PingWire.TryDecode(PingWire.Hello("0.2.0"), out WireMessage h, out _));
        Assert.Equal(WireType.Hello, h.Type);
        Assert.Equal("0.2.0", h.Version);
        Assert.True(PingWire.TryDecode(PingWire.HelloAck("0.2.0"), out WireMessage a, out _));
        Assert.Equal(WireType.HelloAck, a.Type);
        Assert.True(PingWire.TryDecode(PingWire.Remove(Gerry, 3), out WireMessage r, out _));
        Assert.Equal(WireType.Remove, r.Type);
        Assert.Equal(3u, r.Id);
        Assert.True(PingWire.TryDecode(PingWire.Clear(Gerry), out WireMessage c, out _));
        Assert.Equal(WireType.Clear, c.Type);
        Assert.Equal(Gerry, c.Sender);
    }

    [Fact]
    public void Hello_CleansTheVersion() => Assert.Equal("NOP1|H|0.2.0-betax", PingWire.Hello("0.2.0-beta|x"));

    [Fact]
    public void NegativeZero_IsWrittenAsZero() =>
        Assert.Contains("|0.0|0.0|", PingWire.Encode(new Ping(Gerry, 1, PingKind.Ground, -0.01, -0.0, 0, 0), 0));

    [Theory]
    [InlineData("", "empty")]
    [InlineData("hello", "not a NO-Pings message")]
    [InlineData("NOP2|P|1|1|G|0|0|0|0", "unknown version")]
    [InlineData("NOP1", "no type")]
    [InlineData("NOP1|Z|1", "unknown type")]
    [InlineData("NOP1|H", "expected 3 fields")]
    [InlineData("NOP1|H|", "bad version")]
    [InlineData("NOP1|H|1 2", "bad version")]
    [InlineData("NOP1|P|1|1|G|0|0|0", "expected 9 fields")]
    [InlineData("NOP1|P|1|1|G|0|0|0|0|0", "expected 9 fields")]
    [InlineData("NOP1|P|0|1|G|0|0|0|0", "bad sender")]
    [InlineData("NOP1|P|-1|1|G|0|0|0|0", "bad sender")]
    [InlineData("NOP1|P|18446744073709551616|1|G|0|0|0|0", "bad sender")]
    [InlineData("NOP1|P|1|0|G|0|0|0|0", "bad id")]
    [InlineData("NOP1|P|1|01|G|0|0|0|0", "bad id")]
    [InlineData("NOP1|P|1|4294967296|G|0|0|0|0", "bad id")]
    [InlineData("NOP1|P|1|1|W|0|0|0|0", "bad kind")]
    [InlineData("NOP1|P|1|1|G|1e5|0|0|0", "bad coordinate")]
    [InlineData("NOP1|P|1|1|G|NaN|0|0|0", "bad coordinate")]
    [InlineData("NOP1|P|1|1|G|1.|0|0|0", "bad coordinate")]
    [InlineData("NOP1|P|1|1|G|.5|0|0|0", "bad coordinate")]
    [InlineData("NOP1|P|1|1|G|1.2345|0|0|0", "bad coordinate")]
    [InlineData("NOP1|P|1|1|G|+5|0|0|0", "bad coordinate")]
    [InlineData("NOP1|P|1|1|G|1000001|0|0|0", "bad coordinate")]
    [InlineData("NOP1|P|1|1|G|0|0|x|0", "bad unit id")]
    [InlineData("NOP1|P|1|1|T|0|0|0|0", "target without a unit")]
    [InlineData("NOP1|P|1|1|G|0|0|5|0", "ground ping with a unit")]
    [InlineData("NOP1|P|1|1|G|0|0|0|86400001", "bad age")]
    [InlineData("NOP1|P|1|1|G|0|0|0|-5", "bad age")]
    [InlineData("NOP1|R|1", "expected 4 fields")]
    [InlineData("NOP1|R|1|0", "bad id")]
    [InlineData("NOP1|C|1|2", "expected 3 fields")]
    [InlineData("NOP1|C|abc", "bad sender")]
    public void Malformed_IsRejectedWithAReason(string text, string reason)
    {
        Assert.False(PingWire.TryDecode(text, out WireMessage m, out string error));
        Assert.Null(m);
        Assert.StartsWith(reason, error);
    }

    [Fact]
    public void Oversize_IsRejected()
    {
        string text = "NOP1|H|" + new string('a', 1000);
        Assert.False(PingWire.TryDecode(text, out _, out string error));
        Assert.StartsWith("oversize", error);
        byte[] bytes = Encoding.ASCII.GetBytes(text);
        Assert.False(PingWire.TryDecode(bytes, bytes.Length, out _, out error));
        Assert.StartsWith("oversize", error);
    }

    [Fact]
    public void Bytes_MustBePrintableAscii()
    {
        byte[] bytes = Encoding.UTF8.GetBytes("NOP1|H|0.2ü");
        Assert.False(PingWire.TryDecode(bytes, bytes.Length, out _, out string error));
        Assert.Equal("not printable ASCII", error);
        byte[] nul = { (byte)'N', 0, (byte)'P' };
        Assert.False(PingWire.TryDecode(nul, nul.Length, out _, out error));
        Assert.False(PingWire.TryDecode(new byte[0], 0, out _, out error));
        Assert.Equal("empty", error);
    }

    [Fact]
    public void Bytes_RoundTrip()
    {
        byte[] bytes = Encoding.ASCII.GetBytes(PingWire.Clear(Gerry));
        Assert.True(PingWire.TryDecode(bytes, bytes.Length, out WireMessage m, out _));
        Assert.Equal(WireType.Clear, m.Type);
    }

    [Fact]
    public void ALengthBeyondTheBuffer_IsRejected()
    {
        byte[] bytes = Encoding.ASCII.GetBytes("NOP1|C|1");
        Assert.False(PingWire.TryDecode(bytes, bytes.Length + 5, out _, out _));
    }

    [Fact]
    public void AnOldPing_HasItsAgeCapped()
    {
        string text = PingWire.Encode(new Ping(Gerry, 1, PingKind.Ground, 0, 0, 0, 0), now: 1e9);
        Assert.EndsWith("|86400000", text);
        Assert.True(PingWire.TryDecode(text, out _, out _));
    }
}

public class WaypointWireTests
{
    private const ulong Gerry = 76561198103969658;

    [Fact]
    public void AWaypoint_RoundTripsWithNumberAndHeight()
    {
        var wp = new Ping(Gerry, 9, PingKind.Waypoint, 1234.5, -678.9, 0, created: 0, PingSource.Player, number: 3, altitude: 9144);
        string text = PingWire.Encode(wp, now: 1);
        Assert.Equal("NOP1|W|76561198103969658|9|W|3|1234.5|-678.9|9144|0|1000", text);
        Assert.True(PingWire.TryDecode(text, out WireMessage m, out string error), error);
        Assert.Equal(WireType.Waypoint, m.Type);
        Ping back = m.ToPing(10);
        Assert.Equal(PingKind.Waypoint, back.Kind);
        Assert.Equal(3, back.Number);
        Assert.Equal(9144, back.Altitude.Value, 6);
        Assert.Equal(9, back.Created, 6);
    }

    [Fact]
    public void AGroundWaypoint_HasNoHeight()
    {
        string text = PingWire.Encode(new Ping(Gerry, 1, PingKind.Waypoint, 0, 0, 0, 0, PingSource.Player, 1, null), 0);
        Assert.Contains("|G|", text);
        Assert.True(PingWire.TryDecode(text, out WireMessage m, out _));
        Assert.Null(m.Altitude);
    }

    [Fact]
    public void AnOldFollowLine_StillDecodes()
    {
        // Phase 9: a 0.4-0.6 client's follow waypoint decodes without an error (receivers then drop it).
        Assert.True(PingWire.TryDecode("NOP1|W|76561198103969658|2|L|0|5.0|6.0|G|4711|0", out WireMessage m, out string error), error);
        Assert.Equal(WireType.Waypoint, m.Type);
        Assert.Equal(PingKind.Follow, m.Kind);
        Assert.True(PingRules.IsRetired(m.Kind));
        Assert.Equal(AddResult.Rejected, new PingBook().Add(m.ToPing(0), 0));
    }

    [Fact]
    public void AFollowWaypoint_IsNeverSent() =>
        Assert.Throws<System.ArgumentException>(() => PingWire.Encode(new Ping(Gerry, 2, PingKind.Follow, 5, 6, 4711, 0), 0));

    [Fact]
    public void ARadiusLine_RoundTrips()
    {
        string text = PingWire.Radius(Gerry, 7, 3704);
        Assert.Equal("NOP1|D|76561198103969658|7|3704", text);
        Assert.True(PingWire.TryDecode(text, out WireMessage m, out string error), error);
        Assert.Equal(WireType.Radius, m.Type);
        Assert.Equal(Gerry, m.Sender);
        Assert.Equal(7u, m.Id);
        Assert.Equal(3704, m.Radius);
    }

    [Theory]
    [InlineData(926.4, "926")]
    [InlineData(10, "200")]
    [InlineData(99999, "20000")]
    [InlineData(double.NaN, "200")]
    public void ARadius_IsWholeMetresInRange(double metres, string expected) =>
        Assert.EndsWith("|" + expected, PingWire.Radius(Gerry, 1, metres));

    [Theory]
    [InlineData("NOP1|D|76561198103969658|7|199")]
    [InlineData("NOP1|D|76561198103969658|7|20001")]
    [InlineData("NOP1|D|76561198103969658|7|-5")]
    [InlineData("NOP1|D|76561198103969658|7|3704.5")]
    [InlineData("NOP1|D|76561198103969658|0|3704")]
    [InlineData("NOP1|D|0|7|3704")]
    [InlineData("NOP1|D|76561198103969658|7")]
    [InlineData("NOP1|D|76561198103969658|7|3704|1")]
    public void BadRadiusLines_AreRejected(string line) => Assert.False(PingWire.TryDecode(line, out _, out _));

    [Fact]
    public void AnUnknownType_IsRejectedQuietly()
    {
        // What a 0.4-0.6 decoder does with the radius line: an error string, no exception (the receivers log it at debug).
        Assert.False(PingWire.TryDecode("NOP1|Y|76561198103969658|7|3704", out WireMessage m, out string error));
        Assert.Null(m);
        Assert.Equal("unknown type Y", error);
    }

    [Fact]
    public void FriendMessages_RoundTrip()
    {
        Assert.True(PingWire.TryDecode(PingWire.FriendRequest(Gerry), out WireMessage f, out _));
        Assert.Equal(WireType.FriendRequest, f.Type);
        Assert.True(PingWire.TryDecode(PingWire.FriendAnswer(Gerry, true), out WireMessage yes, out _));
        Assert.True(yes.Accept);
        Assert.True(PingWire.TryDecode(PingWire.FriendAnswer(Gerry, false), out WireMessage no, out _));
        Assert.False(no.Accept);
        Assert.True(PingWire.TryDecode(PingWire.Unfriend(Gerry), out WireMessage u, out _));
        Assert.Equal(WireType.Unfriend, u.Type);
        Assert.True(PingWire.TryDecode(PingWire.ClearWaypoints(Gerry), out WireMessage x, out _));
        Assert.Equal(WireType.ClearWaypoints, x.Type);
        Assert.Equal(Gerry, x.Sender);
    }

    [Fact]
    public void AHeightAboveTheCap_IsClampedWhenSending() =>
        Assert.Contains("|30000|", PingWire.Encode(new Ping(Gerry, 1, PingKind.Waypoint, 0, 0, 0, 0, PingSource.Player, 1, 99999), 0));

    [Theory]
    [InlineData("NOP1|W|1|1|W|3|0|0|G|0", "expected 11 fields")]
    [InlineData("NOP1|W|1|1|Q|3|0|0|G|0|0", "bad kind")]
    [InlineData("NOP1|W|1|1|W|0|0|0|G|0|0", "bad number")]
    [InlineData("NOP1|W|1|1|W|1000|0|0|G|0|0", "bad number")]
    [InlineData("NOP1|W|1|1|L|2|0|0|G|5|0", "bad number")]
    [InlineData("NOP1|W|1|1|W|1|0|0|30001|0|0", "bad altitude")]
    [InlineData("NOP1|W|1|1|W|1|0|0|-5|0|0", "bad altitude")]
    [InlineData("NOP1|W|1|1|L|0|0|0|9000|5|0", "bad altitude")]
    [InlineData("NOP1|W|1|1|L|0|0|0|G|0|0", "follow waypoint without a unit")]
    [InlineData("NOP1|W|1|1|W|1|0|0|G|5|0", "waypoint with a unit")]
    [InlineData("NOP1|W|1|1|W|1|x|0|G|0|0", "bad coordinate")]
    [InlineData("NOP1|K|1|2", "bad answer")]
    [InlineData("NOP1|K|1", "expected 4 fields")]
    [InlineData("NOP1|F|1|1", "expected 3 fields")]
    [InlineData("NOP1|U|0", "bad sender")]
    public void MalformedWaypointAndFriendMessages_AreRejected(string text, string reason)
    {
        Assert.False(PingWire.TryDecode(text, out WireMessage m, out string error));
        Assert.Null(m);
        Assert.StartsWith(reason, error);
    }
}
