using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace NOPings.Core
{
    public enum WireType
    {
        Hello,
        HelloAck,
        Ping,
        Remove,
        Clear,
        /// <summary>
        /// A waypoint, to the selected wingmen only. A follow waypoint of a 0.4-0.6 client (kind `L`) decodes as one with
        /// <see cref="PingKind.Follow"/>; receivers drop it (retired in 0.7.0).
        /// </summary>
        Waypoint,
        /// <summary>"Be my wingman?"</summary>
        FriendRequest,
        /// <summary>The answer to a request: <see cref="WireMessage.Accept"/>.</summary>
        FriendAnswer,
        /// <summary>No longer wingmen (sent by the one who removes the other).</summary>
        Unfriend,
        /// <summary>Removes all of the sender's waypoints on the receiver (he stopped sharing with him).</summary>
        ClearWaypoints,
        /// <summary>Server to client (phase 4): a commander marker for the receiver's team.</summary>
        ServerPing,
        /// <summary>Server to client: one server ping is gone.</summary>
        ServerRemove,
        /// <summary>Server to client: all server pings of one source are gone.</summary>
        ServerClear,
        /// <summary>Client to server: the sender's wingmen, for the server's map.</summary>
        WingmanList,
        /// <summary>Client to server: whether the sender's pings go to the whole team ("Team" on the WP tab).</summary>
        TeamShare,
        /// <summary>Client to server: the sender's current waypoint and the done ones.</summary>
        RouteState,
        /// <summary>
        /// Phase 8 (0.7.0): a waypoint's arrival radius, after its waypoint line, to the same receivers and the server.
        /// 0.4-0.6 decoders do not know the type and drop the line ("unknown type D", a debug line only).
        /// </summary>
        Radius,
        /// <summary>
        /// Phase 29 (0.18.0): which of the four player colours the sender chose, to every modded teammate and the server,
        /// which relays it. Older decoders drop the line ("unknown type O", a debug line only).
        /// </summary>
        PlayerColour,
    }

    /// <summary>A decoded message. Which fields are set depends on <see cref="Type"/>.</summary>
    public sealed class WireMessage
    {
        public WireType Type { get; internal set; }
        /// <summary>Hello and hello-ack: the sender's mod version, for the log.</summary>
        public string Version { get; internal set; }
        /// <summary>Ping, remove and clear: whose ping it is. The Steam receiver checks it against the transport's
        /// sender; a server relay (phase 4) uses it to forward other players' pings.</summary>
        public ulong Sender { get; internal set; }
        public uint Id { get; internal set; }
        public PingKind Kind { get; internal set; }
        public double X { get; internal set; }
        public double Z { get; internal set; }
        public uint UnitId { get; internal set; }
        /// <summary>The ping's age when it was sent, in milliseconds: clocks differ between clients, ages do not.</summary>
        public int AgeMs { get; internal set; }
        /// <summary>Waypoint: its number in the owner's route.</summary>
        public int Number { get; internal set; }
        /// <summary>Waypoint: metres above sea level, null for "on the ground".</summary>
        public double? Altitude { get; internal set; }
        /// <summary>Friend answer: accepted or declined. Team share: on or off.</summary>
        public bool Accept { get; internal set; }
        /// <summary>Server ping and server clear: which client toggle it belongs to.</summary>
        public PingSource Source { get; internal set; }
        /// <summary>Server ping: the commander's label (may be empty).</summary>
        public string Label { get; internal set; }
        /// <summary>Server ping: its lifetime in milliseconds, 0 = until removed.</summary>
        public int TtlMs { get; internal set; }
        /// <summary>Wingman list: the sender's wingmen.</summary>
        public IReadOnlyList<ulong> Wingmen { get; internal set; } = Array.Empty<ulong>();
        /// <summary>Route state: the current waypoint's id (0 none) and the done ones.</summary>
        public uint Current { get; internal set; }
        public IReadOnlyList<uint> Done { get; internal set; } = Array.Empty<uint>();
        /// <summary>Radius: the waypoint's arrival radius in metres.</summary>
        public double Radius { get; internal set; }
        /// <summary>Player colour: the index of the chosen one (the wire carries 1 to 4).</summary>
        public int ColourIndex { get; internal set; }

        /// <summary>The ping or waypoint this message carries, dated on the receiver's clock.</summary>
        public Ping ToPing(double now) => Type == WireType.ServerPing
            ? new Ping(PingRules.ServerSender, Id, Kind, X, Z, UnitId, now - AgeMs / 1000.0, Source, 0, null, Label, TtlMs / 1000.0)
            : new Ping(Sender, Id, Kind, X, Z, UnitId, now - AgeMs / 1000.0, PingSource.Player, Number, Altitude);
    }

    /// <summary>
    /// The wire format: one line of printable ASCII, fields joined by '|', with a version prefix.
    /// <code>
    /// NOP1|H|0.2.0                               hello (mod version)
    /// NOP1|A|0.2.0                               hello-ack
    /// NOP1|P|sender|id|G|x|z|0|ageMs             ground ping
    /// NOP1|P|sender|id|T|x|z|unitId|ageMs        target designation
    /// NOP1|R|sender|id                           remove one ping or waypoint
    /// NOP1|C|sender                              clear all pings of a sender (not his waypoints)
    /// NOP1|W|sender|id|W|num|x|z|alt|0|ageMs     waypoint WPnum, alt metres or G (ground)
    /// NOP1|W|sender|id|L|0|x|z|G|unitId|ageMs    follow waypoint of a 0.4-0.6 client: decoded, then dropped (0.7.0)
    /// NOP1|D|sender|id|metres                    a waypoint's arrival radius (0.7.0; 'R' is the remove line)
    /// NOP1|O|sender|3                            the sender's player colour, 1 to 4 (0.18.0)
    /// NOP1|F|sender                              friend (wingman) request
    /// NOP1|K|sender|1                            answer: 1 accepted, 0 declined
    /// NOP1|U|sender                              no longer wingmen
    /// NOP1|X|sender                              clear the sender's waypoints on the receiver
    /// Over Mirage, only with a server that runs NO-Pings (phase 4; the server says hello first):
    /// NOP1|S|id|M|G|x|z|0|ttlMs|ageMs|label      server ping: source M/A/O (mission target, accepted request,
    ///                                            objective), kind G/T as for P, ttl 0 = until removed
    /// NOP1|Q|id                                  server ping removed
    /// NOP1|E|M                                   all server pings of a source removed
    /// NOP1|M|sender|id,id                        the sender's wingmen (client to server; empty for none)
    /// NOP1|T|sender|1                            pings to the whole team on (1) or off (0) (client to server)
    /// NOP1|V|sender|current|id,id                current waypoint (0 none) and the done ones (client to server)
    /// </code>
    /// Decoding is strict and never throws: unknown versions, unknown types, wrong field counts, bad numbers and
    /// anything over <see cref="MaxBytes"/> are rejected with a reason.
    /// </summary>
    public static class PingWire
    {
        public const string Prefix = "NOP1";
        /// <summary>Well under Steam's and Mirage's limits; a ping line is about 60 bytes.</summary>
        public const int MaxBytes = 1000;
        /// <summary>Map coordinates beyond this are no map position (the game's maps are well under 100 km).</summary>
        public const double MaxCoordinate = 1000000;
        public const int MaxAgeMs = 24 * 3600 * 1000;
        private const int MaxVersionLength = 32;

        public static string Hello(string modVersion) => Prefix + "|H|" + CleanVersion(modVersion);

        public static string HelloAck(string modVersion) => Prefix + "|A|" + CleanVersion(modVersion);

        public static string Encode(Ping ping, double now)
        {
            if (ping == null) throw new ArgumentNullException(nameof(ping));
            if (PingRules.IsWaypoint(ping.Kind)) return EncodeWaypoint(ping, now);
            if (!PingRules.IsPing(ping.Kind)) throw new ArgumentException("not a wire ping kind: " + ping.Kind);
            long age = (long)Math.Round(ping.Age(now) * 1000);
            return string.Join("|", Prefix, "P", ping.Sender.ToString(CultureInfo.InvariantCulture),
                ping.Id.ToString(CultureInfo.InvariantCulture), ping.Kind == PingKind.Target ? "T" : "G",
                Coordinate(ping.X), Coordinate(ping.Z), ping.UnitId.ToString(CultureInfo.InvariantCulture),
                Math.Min(age, MaxAgeMs).ToString(CultureInfo.InvariantCulture));
        }

        public static string Remove(ulong sender, uint id) =>
            Prefix + "|R|" + sender.ToString(CultureInfo.InvariantCulture) + "|" + id.ToString(CultureInfo.InvariantCulture);

        public static string Clear(ulong sender) => Prefix + "|C|" + sender.ToString(CultureInfo.InvariantCulture);

        /// <summary>Highest waypoint height on the wire, in metres (about 98,000 ft).</summary>
        public const int MaxAltitude = 30000;

        /// <summary>A waypoint line. The follow waypoint's `L` is never sent since 0.7.0 (it is no wire kind any more).</summary>
        private static string EncodeWaypoint(Ping ping, double now)
        {
            long age = (long)Math.Round(ping.Age(now) * 1000);
            string alt = !ping.Altitude.HasValue
                ? "G"
                : ((int)Math.Round(Math.Max(0, Math.Min(MaxAltitude, ping.Altitude.Value)))).ToString(CultureInfo.InvariantCulture);
            return string.Join("|", Prefix, "W", ping.Sender.ToString(CultureInfo.InvariantCulture), ping.Id.ToString(CultureInfo.InvariantCulture),
                "W", Math.Max(1, Math.Min(999, ping.Number)).ToString(CultureInfo.InvariantCulture),
                Coordinate(ping.X), Coordinate(ping.Z), alt, "0", Math.Min(age, MaxAgeMs).ToString(CultureInfo.InvariantCulture));
        }

        /// <summary>Smallest and largest arrival radius on the wire, in metres (the WP tab offers 926 to 5556).</summary>
        public const int MinRadius = 200;
        public const int MaxRadius = 20000;

        /// <summary>A waypoint's arrival radius (phase 8), whole metres within <see cref="MinRadius"/> and <see cref="MaxRadius"/>.</summary>
        public static string Radius(ulong sender, uint id, double metres)
        {
            if (double.IsNaN(metres)) metres = MinRadius;
            int r = (int)Math.Round(Math.Max(MinRadius, Math.Min(MaxRadius, metres)));
            return Prefix + "|D|" + sender.ToString(CultureInfo.InvariantCulture) + "|" + id.ToString(CultureInfo.InvariantCulture) + "|" +
                   r.ToString(CultureInfo.InvariantCulture);
        }

        /// <summary>The sender's player colour (phase 29), by its index; the number on the wire is 1 to 4.</summary>
        public static string PlayerColour(ulong sender, int index) =>
            Prefix + "|O|" + sender.ToString(CultureInfo.InvariantCulture) + "|" +
            ((PlayerColours.IsIndex(index) ? index : PlayerColours.DefaultIndex) + 1).ToString(CultureInfo.InvariantCulture);

        public static string FriendRequest(ulong sender) => Prefix + "|F|" + sender.ToString(CultureInfo.InvariantCulture);

        public static string FriendAnswer(ulong sender, bool accept) =>
            Prefix + "|K|" + sender.ToString(CultureInfo.InvariantCulture) + "|" + (accept ? "1" : "0");

        public static string Unfriend(ulong sender) => Prefix + "|U|" + sender.ToString(CultureInfo.InvariantCulture);

        public static string ClearWaypoints(ulong sender) => Prefix + "|X|" + sender.ToString(CultureInfo.InvariantCulture);

        /// <summary>The longest server ping label on the wire.</summary>
        public const int MaxLabel = 48;
        /// <summary>At most this many wingmen or done waypoints in one line.</summary>
        public const int MaxListEntries = 32;

        /// <summary>A server ping (sender <see cref="PingRules.ServerSender"/>, source not Player).</summary>
        public static string ServerPing(Ping ping, double now)
        {
            if (ping == null) throw new ArgumentNullException(nameof(ping));
            if (!ping.IsServer || !PingRules.IsPing(ping.Kind)) throw new ArgumentException("not a server ping: " + ping);
            long age = (long)Math.Round(ping.Age(now) * 1000);
            long ttl = (long)Math.Round(ping.Ttl * 1000);
            return string.Join("|", Prefix, "S", ping.Id.ToString(CultureInfo.InvariantCulture), SourceCode(ping.Source),
                ping.Kind == PingKind.Target ? "T" : "G", Coordinate(ping.X), Coordinate(ping.Z),
                (ping.Kind == PingKind.Target ? ping.UnitId : 0).ToString(CultureInfo.InvariantCulture),
                Math.Max(0, Math.Min(ttl, MaxAgeMs)).ToString(CultureInfo.InvariantCulture),
                Math.Min(age, MaxAgeMs).ToString(CultureInfo.InvariantCulture), CleanLabel(ping.Label));
        }

        public static string ServerRemove(uint id) => Prefix + "|Q|" + id.ToString(CultureInfo.InvariantCulture);

        public static string ServerClear(PingSource source) => Prefix + "|E|" + SourceCode(source);

        public static string WingmanList(ulong sender, IEnumerable<ulong> wingmen) =>
            Prefix + "|M|" + sender.ToString(CultureInfo.InvariantCulture) + "|" +
            string.Join(",", (wingmen ?? Enumerable.Empty<ulong>()).Where(w => w != 0 && w != sender).Distinct().Take(MaxListEntries)
                .Select(w => w.ToString(CultureInfo.InvariantCulture)));

        public static string TeamShare(ulong sender, bool on) => Prefix + "|T|" + sender.ToString(CultureInfo.InvariantCulture) + "|" + (on ? "1" : "0");

        public static string RouteState(ulong sender, uint current, IEnumerable<uint> done) =>
            Prefix + "|V|" + sender.ToString(CultureInfo.InvariantCulture) + "|" + current.ToString(CultureInfo.InvariantCulture) + "|" +
            string.Join(",", (done ?? Enumerable.Empty<uint>()).Where(d => d != 0).Distinct().Take(MaxListEntries)
                .Select(d => d.ToString(CultureInfo.InvariantCulture)));

        /// <summary>Printable ASCII without '|', at most <see cref="MaxLabel"/> characters; anything else becomes '?'.</summary>
        public static string CleanLabel(string label)
        {
            if (string.IsNullOrEmpty(label)) return "";
            var sb = new StringBuilder();
            foreach (char c in label.Trim())
            {
                if (sb.Length == MaxLabel) break;
                sb.Append(c >= 0x20 && c <= 0x7E && c != '|' ? c : '?');
            }
            return sb.ToString();
        }

        private static string SourceCode(PingSource s) => s == PingSource.MissionTarget ? "M" : s == PingSource.AcceptedRequest ? "A" : s == PingSource.Objective ? "O" : "?";

        private static bool TrySource(string s, out PingSource source)
        {
            source = PingSource.Player;
            if (s == "M") source = PingSource.MissionTarget;
            else if (s == "A") source = PingSource.AcceptedRequest;
            else if (s == "O") source = PingSource.Objective;
            else return false;
            return true;
        }

        /// <summary>A comma-separated list of plain numbers (or empty), at most <see cref="MaxListEntries"/>.</summary>
        private static bool TryList<T>(string s, Func<string, (bool ok, T value)> parse, out List<T> values)
        {
            values = new List<T>();
            if (s.Length == 0) return true;
            string[] parts = s.Split(',');
            if (parts.Length > MaxListEntries) return false;
            foreach (string part in parts)
            {
                (bool ok, T value) = parse(part);
                if (!ok) return false;
                values.Add(value);
            }
            return true;
        }

        /// <summary>Decodes raw bytes from the network: at most <see cref="MaxBytes"/>, printable ASCII only.</summary>
        public static bool TryDecode(byte[] data, int length, out WireMessage message, out string error)
        {
            message = null;
            if (data == null || length <= 0) { error = "empty"; return false; }
            if (length > MaxBytes || length > data.Length) { error = "oversize (" + length + " bytes)"; return false; }
            for (int i = 0; i < length; i++)
            {
                if (data[i] < 0x20 || data[i] > 0x7E) { error = "not printable ASCII"; return false; }
            }
            return TryDecode(Encoding.ASCII.GetString(data, 0, length), out message, out error);
        }

        public static bool TryDecode(string text, out WireMessage message, out string error)
        {
            message = null;
            if (string.IsNullOrEmpty(text)) { error = "empty"; return false; }
            if (text.Length > MaxBytes) { error = "oversize (" + text.Length + " chars)"; return false; }
            string[] f = text.Split('|');
            if (f[0] != Prefix)
            {
                error = f[0].StartsWith("NOP", StringComparison.Ordinal) ? "unknown version " + Short(f[0]) : "not a NO-Pings message";
                return false;
            }
            if (f.Length < 2) { error = "no type"; return false; }
            var m = new WireMessage();
            switch (f[1])
            {
                case "H":
                case "A":
                    if (!Count(f, 3, out error)) return false;
                    if (!IsVersion(f[2])) { error = "bad version"; return false; }
                    m.Type = f[1] == "H" ? WireType.Hello : WireType.HelloAck;
                    m.Version = f[2];
                    break;
                case "P":
                    if (!Count(f, 9, out error)) return false;
                    if (!TrySender(f[2], out ulong sender, out error) || !TryId(f[3], out uint id, out error)) return false;
                    PingKind kind;
                    if (f[4] == "G") kind = PingKind.Ground;
                    else if (f[4] == "T") kind = PingKind.Target;
                    else { error = "bad kind"; return false; }
                    if (!TryCoordinate(f[5], out double x) || !TryCoordinate(f[6], out double z)) { error = "bad coordinate"; return false; }
                    if (!TryUInt(f[7], out uint unit)) { error = "bad unit id"; return false; }
                    if (kind == PingKind.Target && unit == 0) { error = "target without a unit"; return false; }
                    if (kind == PingKind.Ground && unit != 0) { error = "ground ping with a unit"; return false; }
                    if (!TryUInt(f[8], out uint age) || age > MaxAgeMs) { error = "bad age"; return false; }
                    m.Type = WireType.Ping;
                    m.Sender = sender;
                    m.Id = id;
                    m.Kind = kind;
                    m.X = x;
                    m.Z = z;
                    m.UnitId = unit;
                    m.AgeMs = (int)age;
                    break;
                case "R":
                    if (!Count(f, 4, out error)) return false;
                    if (!TrySender(f[2], out ulong rSender, out error) || !TryId(f[3], out uint rId, out error)) return false;
                    m.Type = WireType.Remove;
                    m.Sender = rSender;
                    m.Id = rId;
                    break;
                case "C":
                case "F":
                case "U":
                case "X":
                    if (!Count(f, 3, out error)) return false;
                    if (!TrySender(f[2], out ulong cSender, out error)) return false;
                    m.Type = f[1] == "C" ? WireType.Clear : f[1] == "F" ? WireType.FriendRequest : f[1] == "U" ? WireType.Unfriend : WireType.ClearWaypoints;
                    m.Sender = cSender;
                    break;
                case "K":
                    if (!Count(f, 4, out error)) return false;
                    if (!TrySender(f[2], out ulong kSender, out error)) return false;
                    if (f[3] != "0" && f[3] != "1") { error = "bad answer"; return false; }
                    m.Type = WireType.FriendAnswer;
                    m.Sender = kSender;
                    m.Accept = f[3] == "1";
                    break;
                case "W":
                    if (!Count(f, 11, out error)) return false;
                    if (!TrySender(f[2], out ulong wSender, out error) || !TryId(f[3], out uint wId, out error)) return false;
                    bool isFollow;
                    if (f[4] == "W") isFollow = false;
                    else if (f[4] == "L") isFollow = true;
                    else { error = "bad kind"; return false; }
                    if (!TryUInt(f[5], out uint number)) { error = "bad number"; return false; }
                    if (isFollow ? number != 0 : number < 1 || number > 999) { error = "bad number"; return false; }
                    if (!TryCoordinate(f[6], out double wx) || !TryCoordinate(f[7], out double wz)) { error = "bad coordinate"; return false; }
                    double? altitude = null;
                    if (f[8] != "G")
                    {
                        if (isFollow || !TryUInt(f[8], out uint alt) || alt > MaxAltitude) { error = "bad altitude"; return false; }
                        altitude = alt;
                    }
                    if (!TryUInt(f[9], out uint wUnit)) { error = "bad unit id"; return false; }
                    if (isFollow && wUnit == 0) { error = "follow waypoint without a unit"; return false; }
                    if (!isFollow && wUnit != 0) { error = "waypoint with a unit"; return false; }
                    if (!TryUInt(f[10], out uint wAge) || wAge > MaxAgeMs) { error = "bad age"; return false; }
                    m.Type = WireType.Waypoint;
                    m.Sender = wSender;
                    m.Id = wId;
                    m.Kind = isFollow ? PingKind.Follow : PingKind.Waypoint;
                    m.Number = (int)number;
                    m.X = wx;
                    m.Z = wz;
                    m.Altitude = altitude;
                    m.UnitId = wUnit;
                    m.AgeMs = (int)wAge;
                    break;
                case "D":
                    if (!Count(f, 5, out error)) return false;
                    if (!TrySender(f[2], out ulong dSender, out error) || !TryId(f[3], out uint dId, out error)) return false;
                    if (!TryUInt(f[4], out uint radius) || radius < MinRadius || radius > MaxRadius) { error = "bad radius"; return false; }
                    m.Type = WireType.Radius;
                    m.Sender = dSender;
                    m.Id = dId;
                    m.Radius = radius;
                    break;
                case "S":
                    if (!Count(f, 11, out error)) return false;
                    if (!TryId(f[2], out uint sId, out error)) return false;
                    if (!TrySource(f[3], out PingSource sSource)) { error = "bad source"; return false; }
                    PingKind sKind;
                    if (f[4] == "G") sKind = PingKind.Ground;
                    else if (f[4] == "T") sKind = PingKind.Target;
                    else { error = "bad kind"; return false; }
                    if (!TryCoordinate(f[5], out double sx) || !TryCoordinate(f[6], out double sz)) { error = "bad coordinate"; return false; }
                    if (!TryUInt(f[7], out uint sUnit)) { error = "bad unit id"; return false; }
                    if (sKind == PingKind.Target && sUnit == 0) { error = "target without a unit"; return false; }
                    if (sKind == PingKind.Ground && sUnit != 0) { error = "ground ping with a unit"; return false; }
                    if (!TryUInt(f[8], out uint ttlMs) || ttlMs > MaxAgeMs) { error = "bad ttl"; return false; }
                    if (!TryUInt(f[9], out uint sAge) || sAge > MaxAgeMs) { error = "bad age"; return false; }
                    if (f[10].Length > MaxLabel) { error = "label too long"; return false; }
                    m.Type = WireType.ServerPing;
                    m.Sender = PingRules.ServerSender;
                    m.Id = sId;
                    m.Source = sSource;
                    m.Kind = sKind;
                    m.X = sx;
                    m.Z = sz;
                    m.UnitId = sUnit;
                    m.TtlMs = (int)ttlMs;
                    m.AgeMs = (int)sAge;
                    m.Label = f[10];
                    break;
                case "Q":
                    if (!Count(f, 3, out error)) return false;
                    if (!TryId(f[2], out uint qId, out error)) return false;
                    m.Type = WireType.ServerRemove;
                    m.Sender = PingRules.ServerSender;
                    m.Id = qId;
                    break;
                case "E":
                    if (!Count(f, 3, out error)) return false;
                    if (!TrySource(f[2], out PingSource eSource)) { error = "bad source"; return false; }
                    m.Type = WireType.ServerClear;
                    m.Sender = PingRules.ServerSender;
                    m.Source = eSource;
                    break;
                case "M":
                    if (!Count(f, 4, out error)) return false;
                    if (!TrySender(f[2], out ulong mSender, out error)) return false;
                    if (!TryList(f[3], p => (TryULong(p, out ulong v) && v != 0, v), out List<ulong> wingmen)) { error = "bad wingman list"; return false; }
                    m.Type = WireType.WingmanList;
                    m.Sender = mSender;
                    m.Wingmen = wingmen.Where(w => w != mSender).Distinct().ToList();
                    break;
                case "T":
                    if (!Count(f, 4, out error)) return false;
                    if (!TrySender(f[2], out ulong tSender, out error)) return false;
                    if (f[3] != "0" && f[3] != "1") { error = "bad switch"; return false; }
                    m.Type = WireType.TeamShare;
                    m.Sender = tSender;
                    m.Accept = f[3] == "1";
                    break;
                case "O":
                    if (!Count(f, 4, out error)) return false;
                    if (!TrySender(f[2], out ulong oSender, out error)) return false;
                    if (!TryUInt(f[3], out uint colourNumber) || colourNumber < 1 || colourNumber > PlayerColours.Palette.Length) { error = "bad colour"; return false; }
                    m.Type = WireType.PlayerColour;
                    m.Sender = oSender;
                    m.ColourIndex = (int)colourNumber - 1;
                    break;
                case "V":
                    if (!Count(f, 5, out error)) return false;
                    if (!TrySender(f[2], out ulong vSender, out error)) return false;
                    if (!TryUInt(f[3], out uint current)) { error = "bad current"; return false; }
                    if (!TryList(f[4], p => (TryUInt(p, out uint v) && v != 0, v), out List<uint> done)) { error = "bad done list"; return false; }
                    m.Type = WireType.RouteState;
                    m.Sender = vSender;
                    m.Current = current;
                    m.Done = done.Distinct().ToList();
                    break;
                default:
                    error = "unknown type " + Short(f[1]);
                    return false;
            }
            message = m;
            error = null;
            return true;
        }

        private static bool Count(string[] fields, int expected, out string error)
        {
            error = fields.Length == expected ? null : "expected " + expected + " fields, got " + fields.Length;
            return error == null;
        }

        private static bool TrySender(string s, out ulong sender, out string error)
        {
            error = null;
            if (TryULong(s, out sender) && sender != 0) return true;
            error = "bad sender";
            return false;
        }

        private static bool TryId(string s, out uint id, out string error)
        {
            error = null;
            if (TryUInt(s, out id) && id != 0) return true;
            error = "bad id";
            return false;
        }

        /// <summary>Digits only, no sign, no leading zeros ("0" itself is fine).</summary>
        private static bool IsPlainDigits(string s, int maxLength)
        {
            if (s.Length == 0 || s.Length > maxLength) return false;
            if (s.Length > 1 && s[0] == '0') return false;
            foreach (char c in s) if (c < '0' || c > '9') return false;
            return true;
        }

        private static bool TryUInt(string s, out uint value)
        {
            value = 0;
            return IsPlainDigits(s, 10) && uint.TryParse(s, NumberStyles.None, CultureInfo.InvariantCulture, out value);
        }

        private static bool TryULong(string s, out ulong value)
        {
            value = 0;
            return IsPlainDigits(s, 20) && ulong.TryParse(s, NumberStyles.None, CultureInfo.InvariantCulture, out value);
        }

        /// <summary>"-123.4": an optional minus, up to 7 digits, an optional fraction of 1 to 3 digits.</summary>
        private static bool TryCoordinate(string s, out double value)
        {
            value = 0;
            int i = 0, n = s.Length;
            if (i < n && s[i] == '-') i++;
            int intStart = i;
            while (i < n && s[i] >= '0' && s[i] <= '9') i++;
            int intDigits = i - intStart;
            if (intDigits == 0 || intDigits > 7) return false;
            if (i < n)
            {
                if (s[i] != '.') return false;
                i++;
                int fracStart = i;
                while (i < n && s[i] >= '0' && s[i] <= '9') i++;
                int fracDigits = i - fracStart;
                if (fracDigits == 0 || fracDigits > 3 || i != n) return false;
            }
            if (!double.TryParse(s, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out value))
                return false;
            return Math.Abs(value) <= MaxCoordinate;
        }

        private static string Coordinate(double v)
        {
            if (double.IsNaN(v) || double.IsInfinity(v)) v = 0;
            v = Math.Max(-MaxCoordinate, Math.Min(MaxCoordinate, v));
            string s = v.ToString("0.0", CultureInfo.InvariantCulture);
            return s == "-0.0" ? "0.0" : s;
        }

        private static bool IsVersion(string s)
        {
            if (s.Length == 0 || s.Length > MaxVersionLength) return false;
            foreach (char c in s)
            {
                bool ok = (c >= '0' && c <= '9') || (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || c == '.' || c == '-' || c == '+' || c == '_';
                if (!ok) return false;
            }
            return true;
        }

        private static string CleanVersion(string version)
        {
            var sb = new StringBuilder();
            foreach (char c in version ?? "")
            {
                if (sb.Length == MaxVersionLength) break;
                bool ok = (c >= '0' && c <= '9') || (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || c == '.' || c == '-' || c == '+' || c == '_';
                if (ok) sb.Append(c);
            }
            return sb.Length > 0 ? sb.ToString() : "0";
        }

        private static string Short(string s) => s.Length > 12 ? s.Substring(0, 12) + "..." : s;
    }
}
