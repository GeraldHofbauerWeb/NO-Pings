using System;
using System.Collections.Generic;
using System.Linq;

namespace NOPings.Core
{
    /// <summary>
    /// The server's hello to each client connection (phase 4): the server speaks first, a few times, and a client that
    /// runs NO-Pings answers. A vanilla server never sends a hello, so a client never speaks to one. A vanilla client
    /// that gets the hello only logs an unexpected message: Mirage counts errors on the server's side of a connection
    /// only (0.35 IL: NetworkClient creates its server connection without an error limit).
    /// </summary>
    public sealed class ServerPeers
    {
        /// <summary>Seconds after the connection when a hello goes out, until the client answers.</summary>
        public static readonly double[] HelloSchedule = { 0, 2, 5, 15, 45 };

        private sealed class Peer
        {
            public double Since;
            public int Sent;
            public bool Linked;
        }

        private readonly Dictionary<int, Peer> peers = new Dictionary<int, Peer>();

        public void OnConnected(int key, double now)
        {
            if (!peers.ContainsKey(key)) peers[key] = new Peer { Since = now };
        }

        public void OnDisconnected(int key) => peers.Remove(key);

        public bool Knows(int key) => peers.ContainsKey(key);

        public bool IsLinked(int key) => peers.TryGetValue(key, out Peer p) && p.Linked;

        public IEnumerable<int> Keys => peers.Keys.ToList();

        /// <summary>The connections that get a hello now; each counts as sent.</summary>
        public List<int> DueHellos(double now)
        {
            var due = new List<int>();
            foreach (KeyValuePair<int, Peer> kv in peers)
            {
                Peer p = kv.Value;
                if (p.Linked || p.Sent >= HelloSchedule.Length) continue;
                if (now - p.Since < HelloSchedule[p.Sent]) continue;
                p.Sent++;
                due.Add(kv.Key);
            }
            return due;
        }

        /// <summary>The client answered. True the first time: it needs the full state (resync).</summary>
        public bool OnAck(int key, double now)
        {
            if (!peers.TryGetValue(key, out Peer p))
            {
                peers[key] = p = new Peer { Since = now, Sent = HelloSchedule.Length };
            }
            if (p.Linked) return false;
            p.Linked = true;
            return true;
        }

        /// <summary>No answer to any hello: a vanilla client.</summary>
        public bool GaveUp(int key) => peers.TryGetValue(key, out Peer p) && !p.Linked && p.Sent >= HelloSchedule.Length;
    }

    /// <summary>
    /// A client's link to its server: it sends nothing over the game's network until the server said hello, because a
    /// vanilla server kicks, and then bans, a client for unknown messages.
    /// </summary>
    public sealed class ClientLink
    {
        public bool Linked { get; private set; }

        /// <summary>The server said hello. True the first time: answer, and send the full copy.</summary>
        public bool OnHello()
        {
            if (Linked) return false;
            Linked = true;
            return true;
        }

        /// <summary>Disconnected, or a new server: silent again until the next hello.</summary>
        public void Reset() => Linked = false;
    }

    /// <summary>
    /// The same player ping can reach a client twice: over Steam from the sender and relayed by the server. The book
    /// keys pings by (sender, id), so a second copy only replaces the first; this filter also keeps a late copy from
    /// bringing back a ping that was removed or cleared in the meantime.
    /// </summary>
    public sealed class Tombstones
    {
        /// <summary>How long a removal is remembered, in seconds.</summary>
        public const double Keep = 60;

        private readonly Dictionary<(ulong, uint), double> removed = new Dictionary<(ulong, uint), double>();
        private readonly Dictionary<ulong, double> cleared = new Dictionary<ulong, double>();

        public void Removed(ulong sender, uint id, double now) => removed[(sender, id)] = now;

        /// <summary>All of the sender's pings made before now are gone.</summary>
        public void Cleared(ulong sender, double now) => cleared[sender] = now;

        /// <summary>A ping that arrives after its removal, or was made before its sender's last clear.</summary>
        public bool IsStale(Ping p, double now)
        {
            if (p == null) return true;
            if (removed.TryGetValue((p.Sender, p.Id), out double at) && now - at < Keep) return true;
            return cleared.TryGetValue(p.Sender, out double clearedAt) && now - clearedAt < Keep && p.Created < clearedAt;
        }

        public void Sweep(double now)
        {
            foreach ((ulong, uint) k in removed.Where(kv => now - kv.Value >= Keep).Select(kv => kv.Key).ToList()) removed.Remove(k);
            foreach (ulong k in cleared.Where(kv => now - kv.Value >= Keep).Select(kv => kv.Key).ToList()) cleared.Remove(k);
        }

        public void Clear()
        {
            removed.Clear();
            cleared.Clear();
        }
    }

    /// <summary>What one client message changed on the server.</summary>
    public sealed class CopyResult
    {
        public readonly List<Ping> Placed = new List<Ping>();
        public readonly List<Ping> Removed = new List<Ping>();
        /// <summary>Forward the line to the sender's modded teammates: a ping or its removal while he shares with the team, his colour always.</summary>
        public bool Relay;
        /// <summary>Why it was not taken, or null.</summary>
        public string Rejected;
    }

    /// <summary>
    /// The server's copies of its clients' own pings, waypoints, wingman lists and route states (phase 4), per team.
    /// A client sends only what is his: the sender in every line must be the connection's player, and his team is the
    /// one the server knows for him, not one he claims. Player pings stay until removed, as on the clients (phase 26);
    /// those on a destroyed unit go with <see cref="DropTargets"/>, because the clients drop them without a message.
    /// </summary>
    public sealed class ServerCopies
    {
        private sealed class Sender
        {
            public string Team;
            public string Name;
            public bool TeamShare = true;
            public HashSet<ulong> Wingmen = new HashSet<ulong>();
            public uint Current;
            public HashSet<uint> Done = new HashSet<uint>();
            /// <summary>Phase 29: his player colour; null until his client sent one (0.18.0 and later).</summary>
            public int? Colour;
        }

        private readonly PingBook book = new PingBook(new PingLimits(maxWaypoints: 50));
        private readonly Dictionary<ulong, Sender> senders = new Dictionary<ulong, Sender>();
        /// <summary>Phase 8: the owners' arrival radii of their waypoints, kept and dropped with the waypoint copies.</summary>
        private readonly Dictionary<(ulong, uint), double> radii = new Dictionary<(ulong, uint), double>();

        public PingLimits Limits => book.Limits;

        public int Revision => book.Revision;

        public string TeamOf(ulong sender) => senders.TryGetValue(sender, out Sender s) ? s.Team : null;

        public string NameOf(ulong sender) => senders.TryGetValue(sender, out Sender s) ? s.Name : null;

        public bool SharesWithTeam(ulong sender) => senders.TryGetValue(sender, out Sender s) && s.TeamShare;

        public bool IsCurrent(Ping p) => senders.TryGetValue(p.Sender, out Sender s) && s.Current != 0 && s.Current == p.Id;

        public bool IsDone(Ping p) => senders.TryGetValue(p.Sender, out Sender s) && s.Done.Contains(p.Id);

        /// <summary>The owner's arrival radius of a waypoint copy, if his client sent one (0.7.0 and later).</summary>
        public double? RadiusOf(Ping p) => p != null && radii.TryGetValue((p.Sender, p.Id), out double r) ? r : (double?)null;

        /// <summary>The index of a player's chosen colour; the default when his client sent none.</summary>
        public int ColourOf(ulong sender) =>
            senders.TryGetValue(sender, out Sender s) && s.Colour.HasValue ? s.Colour.Value : PlayerColours.DefaultIndex;

        /// <summary>The colours a new or late client of the team gets: those its teammates sent, not his own.</summary>
        public List<(ulong sender, int colour)> ColoursFor(string team, ulong except) =>
            senders.Where(kv => kv.Key != except && kv.Value.Team == team && kv.Value.Colour.HasValue).OrderBy(kv => kv.Key)
                .Select(kv => (kv.Key, kv.Value.Colour.Value)).ToList();

        public IEnumerable<ulong> Senders => senders.Keys.ToList();

        /// <summary>
        /// Takes one message from <paramref name="connectionPlayer"/>, whose team is <paramref name="team"/>. A message
        /// for someone else, or a type a client may not send, is rejected.
        /// </summary>
        public CopyResult Apply(ulong connectionPlayer, string team, string name, WireMessage m, double now)
        {
            var r = new CopyResult();
            if (m == null) { r.Rejected = "no message"; return r; }
            if (connectionPlayer == 0 || string.IsNullOrEmpty(team)) { r.Rejected = "no player or no team"; return r; }
            if (m.Sender != connectionPlayer) { r.Rejected = "sender " + m.Sender + " is not the connection's player " + connectionPlayer; return r; }
            Sender s = SenderFor(connectionPlayer, team, name, now, r);
            switch (m.Type)
            {
                case WireType.Ping:
                case WireType.Waypoint:
                {
                    if (PingRules.IsRetired(m.Kind))
                    {
                        // A 0.4-0.6 client's follow waypoint: retired in 0.7.0, no copy.
                        r.Rejected = "follow waypoints are retired";
                        break;
                    }
                    Ping p = m.ToPing(now);
                    AddResult added = book.Add(p, now, out Ping dropped);
                    if (added == AddResult.Added || added == AddResult.Replaced)
                    {
                        r.Placed.Add(p);
                        r.Relay = m.Type == WireType.Ping && s.TeamShare;
                    }
                    else r.Rejected = "not added: " + added;
                    if (dropped != null) r.Removed.Add(dropped);
                    break;
                }
                case WireType.Remove:
                {
                    Ping p = book.Get(m.Sender, m.Id);
                    if (p != null && book.Remove(m.Sender, m.Id))
                    {
                        r.Removed.Add(p);
                        r.Relay = p.Category == PingCategory.Ping && s.TeamShare;
                    }
                    break;
                }
                case WireType.Clear:
                    r.Removed.AddRange(book.Of(m.Sender).Where(p => p.Category == PingCategory.Ping).ToList());
                    book.Clear(m.Sender, PingCategory.Ping);
                    r.Relay = s.TeamShare;
                    break;
                case WireType.ClearWaypoints:
                    // Toward one wingman only; the waypoints stay on the server's map.
                    break;
                case WireType.WingmanList:
                    s.Wingmen = new HashSet<ulong>(m.Wingmen);
                    break;
                case WireType.TeamShare:
                    s.TeamShare = m.Accept;
                    break;
                case WireType.PlayerColour:
                    // To the whole team whatever the Team switch says: his waypoints show it too.
                    s.Colour = m.ColourIndex;
                    r.Relay = true;
                    break;
                case WireType.RouteState:
                    s.Current = m.Current;
                    s.Done = new HashSet<uint>(m.Done);
                    break;
                case WireType.Radius:
                {
                    // Kept with the waypoint copy, like the waypoint not relayed (waypoints go to wingmen over Steam).
                    Ping wp = book.Get(m.Sender, m.Id);
                    if (wp == null || wp.Kind != PingKind.Waypoint) r.Rejected = "radius for no waypoint " + m.Sender + "/" + m.Id;
                    else radii[(m.Sender, m.Id)] = m.Radius;
                    break;
                }
                case WireType.HelloAck:
                    break;
                default:
                    r.Rejected = "a client may not send " + m.Type;
                    break;
            }
            if (r.Removed.Count > 0) PruneRadii();
            return r;
        }

        /// <summary>A radius goes with its waypoint.</summary>
        private void PruneRadii()
        {
            foreach ((ulong sender, uint id) key in radii.Keys.ToList())
            {
                Ping p = book.Get(key.sender, key.id);
                if (p == null || p.Kind != PingKind.Waypoint) radii.Remove(key);
            }
        }

        private Sender SenderFor(ulong id, string team, string name, double now, CopyResult r)
        {
            if (!senders.TryGetValue(id, out Sender s)) senders[id] = s = new Sender();
            if (s.Team != null && s.Team != team)
            {
                // A new side: what he marked for the old one goes.
                r.Removed.AddRange(book.Of(id).ToList());
                book.Clear(id);
                s.Wingmen.Clear();
                s.Done.Clear();
                s.Current = 0;
            }
            s.Team = team;
            if (!string.IsNullOrEmpty(name)) s.Name = name;
            return s;
        }

        /// <summary>The player left, or changed sides: everything of his goes. Returns his pings and waypoints.</summary>
        public List<Ping> Drop(ulong sender)
        {
            List<Ping> gone = book.Of(sender).ToList();
            book.Clear(sender);
            senders.Remove(sender);
            PruneRadii();
            return gone;
        }

        public List<Ping> Sweep(double now)
        {
            List<Ping> gone = book.Sweep(now);
            if (gone.Count > 0) PruneRadii();
            return gone;
        }

        /// <summary>Phase 26: takes out the player pings on units that are gone (destroyed or despawned); returns them.</summary>
        public List<Ping> DropTargets(Func<uint, bool> gone, double now)
        {
            List<Ping> dead = PingsOf(null, now).Where(p => p.Kind == PingKind.Target && p.UnitId != 0 && gone(p.UnitId)).ToList();
            foreach (Ping p in dead) book.Remove(p.Sender, p.Id);
            return dead;
        }

        /// <summary>A team's player pings (all teams for null).</summary>
        public List<Ping> PingsOf(string team, double now) =>
            book.Snapshot(now, PingCategory.Ping).Where(p => team == null || TeamOf(p.Sender) == team).ToList();

        public List<Ping> WaypointsOf(string team, double now) =>
            book.Snapshot(now, PingCategory.Waypoint).Where(p => team == null || TeamOf(p.Sender) == team).ToList();

        /// <summary>The pings a new or late client of the team gets relayed: those of team-sharing senders, not his own.</summary>
        public List<Ping> RelayFor(string team, ulong except, double now) =>
            PingsOf(team, now).Where(p => p.Sender != except && SharesWithTeam(p.Sender)).ToList();

        /// <summary>
        /// The wingman pairs of a team: pairs either side reports (pairing is mutual and so is its end), each once,
        /// both on that team.
        /// </summary>
        public List<(ulong a, ulong b, string team)> Links(string team)
        {
            var seen = new HashSet<(ulong, ulong)>();
            var links = new List<(ulong, ulong, string)>();
            foreach (KeyValuePair<ulong, Sender> kv in senders.OrderBy(kv => kv.Key))
            {
                foreach (ulong other in kv.Value.Wingmen.OrderBy(w => w))
                {
                    string t = kv.Value.Team;
                    if (TeamOf(other) != t) continue;
                    if (team != null && t != team) continue;
                    ulong a = Math.Min(kv.Key, other), b = Math.Max(kv.Key, other);
                    if (seen.Add((a, b))) links.Add((a, b, t));
                }
            }
            return links;
        }

        public void ClearAll()
        {
            book.ClearAll();
            senders.Clear();
            radii.Clear();
        }
    }

    /// <summary>The commander's markers per team (phase 4), sent to that team's NO-Pings clients.</summary>
    public sealed class ServerPings
    {
        private readonly Dictionary<uint, (string team, Ping ping)> pings = new Dictionary<uint, (string, Ping)>();
        private uint nextId = 1;
        private static readonly PingLimits limits = new PingLimits();

        public int Revision { get; private set; }

        /// <summary>
        /// A new marker; a unit makes it a target designation. Returns its id, or 0: no team, a player source, or the
        /// team already has <see cref="PingLimits.MaxServerPings"/>.
        /// </summary>
        public uint Place(string team, PingSource source, double x, double z, uint unitId, string label, double ttlSeconds, double now)
        {
            if (string.IsNullOrEmpty(team) || source == PingSource.Player) return 0;
            if (double.IsNaN(x) || double.IsNaN(z) || Math.Abs(x) > PingWire.MaxCoordinate || Math.Abs(z) > PingWire.MaxCoordinate) return 0;
            if (pings.Values.Count(v => v.team == team) >= PingLimits.MaxServerPings) return 0;
            uint id = nextId++;
            if (nextId == 0) nextId = 1;
            PingKind kind = unitId != 0 ? PingKind.Target : PingKind.Ground;
            double ttl = double.IsNaN(ttlSeconds) || ttlSeconds < 0 ? 0 : Math.Min(ttlSeconds, PingWire.MaxAgeMs / 1000.0);
            pings[id] = (team, new Ping(PingRules.ServerSender, id, kind, x, z, unitId, now, source, 0, null, PingWire.CleanLabel(label), ttl));
            Revision++;
            return id;
        }

        /// <summary>Removes one marker; returns its team, or null if there was none.</summary>
        public string Remove(uint id)
        {
            if (!pings.TryGetValue(id, out (string team, Ping ping) v)) return null;
            pings.Remove(id);
            Revision++;
            return v.team;
        }

        /// <summary>Removes a team's markers of one source; returns their ids.</summary>
        public List<uint> Clear(string team, PingSource source)
        {
            List<uint> ids = pings.Where(kv => kv.Value.team == team && kv.Value.ping.Source == source).Select(kv => kv.Key).ToList();
            foreach (uint id in ids) pings.Remove(id);
            if (ids.Count > 0) Revision++;
            return ids;
        }

        /// <summary>Removes the expired ones (clients expire them on their own by the same TTL).</summary>
        public List<(string team, Ping ping)> Sweep(double now)
        {
            List<uint> gone = pings.Where(kv => IsExpired(kv.Value.ping, now)).Select(kv => kv.Key).ToList();
            var result = gone.Select(id => pings[id]).ToList();
            foreach (uint id in gone) pings.Remove(id);
            if (gone.Count > 0) Revision++;
            return result;
        }

        public static bool IsExpired(Ping p, double now) => now >= p.Created + limits.LifetimeOf(p);

        public static double Remaining(Ping p, double now)
        {
            double life = limits.LifetimeOf(p);
            return double.IsInfinity(life) ? -1 : Math.Max(0, p.Created + life - now);
        }

        /// <summary>A team's markers (all teams for null), oldest first.</summary>
        public List<(string team, Ping ping)> Of(string team, double now) =>
            pings.Values.Where(v => (team == null || v.team == team) && !IsExpired(v.ping, now)).OrderBy(v => v.ping.Id).ToList();

        public void ClearAll()
        {
            pings.Clear();
            Revision++;
        }
    }

    /// <summary>A ping as PingApi reports it, built Unity-free (the Api records copy these fields).</summary>
    public sealed class PingView
    {
        public int Id;
        public string Faction;
        public string Source;
        public string Kind;
        public double X, Z;
        public uint UnitId;
        public string Label;
        public ulong SenderSteamId;
        public string SenderName;
        public double AgeSeconds;
        public double RemainingSeconds;
        public string Colour;
    }

    /// <summary>A waypoint as PingApi reports it.</summary>
    public sealed class WaypointView
    {
        public ulong OwnerSteamId;
        public string OwnerName;
        public string Faction;
        public string Name;
        public double X, Z;
        public double? AltitudeMetres;
        /// <summary>Follow waypoints are retired (0.7.0): always false, kept for PingApi v1.</summary>
        public bool Done, Current, Follow;
        public string Colour;
    }

    /// <summary>The fields of PingApi's records, from the server's books.</summary>
    public static class ServerViews
    {
        /// <summary>The colour of server pings on the clients: the HUD's objective green (as reported since 0.4.0; PingApi v1 keeps it).</summary>
        public const string ServerColour = "#00FF00";

        public static string SourceName(PingSource s) =>
            s == PingSource.MissionTarget ? "mission_target" : s == PingSource.AcceptedRequest ? "accepted_request" : s == PingSource.Objective ? "objective" : "player";

        public static string KindName(PingKind k) => k == PingKind.Target ? "target" : "ground";

        /// <summary>Ids as the API's int: a player ping's id within its sender may use the top bit, which is masked.</summary>
        public static int ApiId(uint id) => (int)(id & 0x7FFFFFFF);

        public static PingView OfPlayerPing(Ping p, string faction, string senderName, double now, PingLimits limits, int colour = PlayerColours.DefaultIndex)
        {
            double life = (limits ?? new PingLimits()).LifetimeOf(p);
            return new PingView
            {
                Id = ApiId(p.Id),
                Faction = faction ?? "",
                Source = "player",
                Kind = KindName(p.Kind),
                X = p.X,
                Z = p.Z,
                UnitId = p.Kind == PingKind.Target ? p.UnitId : 0,
                Label = "",
                SenderSteamId = p.Sender,
                SenderName = senderName ?? "",
                AgeSeconds = p.Age(now),
                RemainingSeconds = double.IsInfinity(life) ? -1 : Math.Max(0, p.Created + life - now),
                Colour = PlayerColours.Palette[colour],
            };
        }

        public static PingView OfServerPing(Ping p, string faction, double now) => new PingView
        {
            Id = ApiId(p.Id),
            Faction = faction ?? "",
            Source = SourceName(p.Source),
            Kind = KindName(p.Kind),
            X = p.X,
            Z = p.Z,
            UnitId = p.Kind == PingKind.Target ? p.UnitId : 0,
            Label = p.Label ?? "",
            SenderSteamId = 0,
            SenderName = "",
            AgeSeconds = p.Age(now),
            RemainingSeconds = ServerPings.Remaining(p, now),
            Colour = ServerColour,
        };

        public static WaypointView OfWaypoint(Ping p, string faction, string ownerName, bool done, bool current,
            int colour = PlayerColours.DefaultIndex) => new WaypointView
        {
            OwnerSteamId = p.Sender,
            OwnerName = ownerName ?? "",
            Faction = faction ?? "",
            Name = p.Name,
            X = p.X,
            Z = p.Z,
            AltitudeMetres = p.Altitude,
            Done = done,
            Current = current,
            Follow = false,
            Colour = PlayerColours.Palette[colour],
        };
    }
}
