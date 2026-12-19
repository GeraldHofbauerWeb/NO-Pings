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
    [InlineData("NOP1|X|1", "unknown type")]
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
