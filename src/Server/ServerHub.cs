using System;
using System.Collections.Generic;
using System.Linq;
using Mirage;
using NOPings.Api;
using NOPings.Core;
using NOPings.Game;
using NuclearOption.Networking;
using UnityEngine;
using Ping = NOPings.Core.Ping;

namespace NOPings.Server
{
    // The server half of NO-Pings (phase 4), on the dedicated server and on a host. Mirage carries one string message
    // (MirageLine, a NOP1 line). The server speaks first: a hello to every authenticated connection on a schedule
    // (Core.ServerPeers); a client with NO-Pings answers, and only then sends anything. A vanilla client that gets the
    // hello only logs it (its connection to the server has no error limit, 0.35 Mirage). Per linked client:
    //  - in: copies of his own player pings, waypoints, wingman list, Team switch, player colour and route state (Core.ServerCopies). The
    //    sender in each line must be the connection's player (PlayerHelper.TryGetPlayer), his team is the one the server
    //    knows (Player.HQ), and each connection is rate-limited.
    //  - out: the commander's server pings for his team (Core.ServerPings, placed through PingApi), and the team pings
    //    of teammates who share with the team and every teammate's player colour, relayed so they arrive even where Steam's peer-to-peer path does not.
    //  - on the answer, and when he changes sides: the full state for his team (resync).
    // PingApi reads the books; its events fire when a client's player-ping copy arrives or goes.
    internal static class ServerHub
    {
        private static readonly ServerPeers peers = new ServerPeers();
        private static readonly ServerCopies copies = new ServerCopies();
        private static readonly ServerPings serverPings = new ServerPings();
        private static readonly RateLimiter limiter = new RateLimiter(capacity: 120, perSecond: 10);
        private static readonly Dictionary<INetworkPlayer, int> keys = new Dictionary<INetworkPlayer, int>();
        private static readonly Dictionary<int, (INetworkPlayer conn, ulong steamId, string team)> byKey = new Dictionary<int, (INetworkPlayer, ulong, string)>();
        private static int nextKey = 1;
        private static MessageHandler registeredOn;
        private static NetworkServer boundServer;
        private static object boundMission;
        private static double nextPoll, nextSweep;
        private static int rejects;

        internal static double Now => Time.realtimeSinceStartupAsDouble;

        private static NetworkServer ServerOrNull()
        {
            NetworkManagerNuclearOption manager = NetworkManagerNuclearOption.i;
            NetworkServer server = manager != null ? manager.Server : null;
            return server != null && server.Active ? server : null;
        }

        internal static bool Active => ServerOrNull() != null && registeredOn != null;

        /// <summary>Each frame, on servers and hosts (also headless).</summary>
        internal static void Tick()
        {
            NetworkServer server = ServerOrNull();
            if (server == null)
            {
                if (boundServer != null) Reset("server stopped");
                return;
            }
            if (!MirageLine.EnsureRegistered()) return;
            if (server != boundServer || server.MessageHandler != registeredOn)
            {
                Reset(boundServer == null ? null : "server restarted");
                boundServer = server;
                server.MessageHandler.RegisterHandler<NOPingsLine>(OnLine, false);
                registeredOn = server.MessageHandler;
                Plugin.Log.LogInfo("Server path: listening for NO-Pings clients (NO-Pings " + MyPluginInfo.PLUGIN_VERSION + ").");
            }
            object mission = MissionManager.CurrentMission;
            if (!ReferenceEquals(mission, boundMission))
            {
                // A new mission: the old round's marks go, on both sides (clients clear their books on a new mission).
                if (boundMission != null) ClearRound();
                boundMission = mission;
            }
            double now = Now;
            if (now >= nextPoll)
            {
                nextPoll = now + 0.25;
                Poll(server, now);
            }
            if (now >= nextSweep)
            {
                nextSweep = now + 1;
                foreach (Ping p in copies.Sweep(now)) RaiseRemoved(p, now);
                foreach (Ping p in copies.DropTargets(UnitGone, now)) RaiseRemoved(p, now);
                serverPings.Sweep(now);
            }
        }

        /// <summary>A pinged unit the server no longer has, or a destroyed one (the server knows every unit).</summary>
        private static bool UnitGone(uint id) =>
            !UnitRegistry.TryGetUnit(new PersistentID { Id = id }, out Unit unit) || unit == null || unit.disabled;

        private static void Reset(string why)
        {
            if (why != null) Plugin.Log.LogInfo("Server path: " + why + "; client state cleared.");
            foreach (ulong sender in copies.Senders) foreach (Ping p in copies.Drop(sender)) RaiseRemoved(p, Now);
            copies.ClearAll();
            serverPings.ClearAll();
            foreach (int key in peers.Keys) peers.OnDisconnected(key);
            keys.Clear();
            byKey.Clear();
            registeredOn = null;
            boundServer = null;
        }

        private static void ClearRound()
        {
            foreach (ulong sender in copies.Senders) foreach (Ping p in copies.Drop(sender)) RaiseRemoved(p, Now);
            copies.ClearAll();
            serverPings.ClearAll();
            Plugin.Debug("server path: new mission, marks cleared");
        }

        /// <summary>New and gone connections, side changes, and the hellos that are due.</summary>
        private static void Poll(NetworkServer server, double now)
        {
            var seen = new HashSet<INetworkPlayer>();
            foreach (INetworkPlayer conn in server.AuthenticatedPlayers)
            {
                if (conn == null) continue;
                seen.Add(conn);
                if (!keys.TryGetValue(conn, out int key))
                {
                    key = nextKey++;
                    keys[conn] = key;
                    byKey[key] = (conn, 0, null);
                    peers.OnConnected(key, now);
                }
                ulong steamId = 0;
                string team = null;
                if (PlayerHelper.TryGetPlayer(conn, out Player player) && player != null)
                {
                    steamId = player.SteamID;
                    team = TeamName(player.HQ);
                }
                (INetworkPlayer c, ulong oldId, string oldTeam) = byKey[key];
                byKey[key] = (conn, steamId, team);
                if (peers.IsLinked(key) && team != oldTeam)
                {
                    // A new side (or his first, after spectating): his copies for the old one go, and he gets the new
                    // side's state.
                    if (oldTeam != null) foreach (Ping p in copies.Drop(steamId)) RaiseRemoved(p, now);
                    if (team != null) Resync(key, now);
                }
            }
            foreach (INetworkPlayer gone in keys.Keys.Where(k => !seen.Contains(k)).ToList())
            {
                int key = keys[gone];
                ulong steamId = byKey[key].steamId;
                keys.Remove(gone);
                byKey.Remove(key);
                peers.OnDisconnected(key);
                if (steamId != 0) foreach (Ping p in copies.Drop(steamId)) RaiseRemoved(p, now);
            }
            foreach (int key in peers.DueHellos(now))
                if (byKey.TryGetValue(key, out (INetworkPlayer conn, ulong steamId, string team) v)) Send(v.conn, PingWire.Hello(MyPluginInfo.PLUGIN_VERSION));
        }

        internal static string TeamName(FactionHQ hq) => hq != null && hq.faction != null && !string.IsNullOrEmpty(hq.faction.factionName) ? hq.faction.factionName : null;

        private static void Send(INetworkPlayer conn, string line)
        {
            try
            {
                MirageLine.Send(conn, line);
            }
            catch (Exception e)
            {
                Plugin.Debug("server path: send failed: " + e.Message);
            }
        }

        /// <summary>The linked connections of a team, except one player.</summary>
        private static IEnumerable<INetworkPlayer> TeamPeers(string team, ulong except)
        {
            foreach (KeyValuePair<int, (INetworkPlayer conn, ulong steamId, string team)> kv in byKey.ToList())
                if (kv.Value.team == team && kv.Value.steamId != except && peers.IsLinked(kv.Key)) yield return kv.Value.conn;
        }

        private static void OnLine(INetworkPlayer conn, NOPingsLine message)
        {
            try
            {
                Handle(conn, message.Line);
            }
            catch (Exception e)
            {
                Plugin.Log.LogError("Server path: " + e);
            }
        }

        private static void Handle(INetworkPlayer conn, string line)
        {
            double now = Now;
            if (!keys.TryGetValue(conn, out int key))
            {
                // Authenticated just now, before the poll saw it.
                key = nextKey++;
                keys[conn] = key;
                byKey[key] = (conn, 0, null);
                peers.OnConnected(key, now);
            }
            if (!limiter.Allow((ulong)key, now))
            {
                Reject(key, "rate limit");
                return;
            }
            if (!PingWire.TryDecode(line, out WireMessage m, out string error))
            {
                Reject(key, error);
                return;
            }
            if (!PlayerHelper.TryGetPlayer(conn, out Player player) || player == null || player.SteamID == 0)
            {
                Reject(key, "no player on the connection");
                return;
            }
            string team = TeamName(player.HQ);
            byKey[key] = (conn, player.SteamID, team);
            if (m.Type == WireType.HelloAck)
            {
                bool first = peers.OnAck(key, now);
                Plugin.Debug("server path: " + (first ? "linked " : "again ") + player.SteamID + " (NO-Pings " + m.Version + ", " + (team ?? "no side") + ")");
                // The first answer, or a client that started a new mission: everything for his team.
                Resync(key, now);
                return;
            }
            if (!peers.IsLinked(key))
            {
                Reject(key, m.Type + " before the hello's answer");
                return;
            }
            if (team == null) return;
            CopyResult r = copies.Apply(player.SteamID, team, GameContext.NameOf(player.SteamID), m, now);
            if (r.Rejected != null)
            {
                Reject(key, r.Rejected);
                return;
            }
            foreach (Ping p in r.Removed) RaiseRemoved(p, now);
            foreach (Ping p in r.Placed) if (p.Category == PingCategory.Ping) PingApi.RaisePlaced(View(p, now));
            if (r.Placed.Count > 0 || r.Removed.Count > 0)
                Plugin.Debug("server path: copy from " + player.SteamID + " (" + team + "): " + m.Type + ", +" + r.Placed.Count
                    + " -" + r.Removed.Count + (r.Relay ? ", relayed" : ""));
            if (r.Relay)
                foreach (INetworkPlayer other in TeamPeers(team, player.SteamID)) Send(other, line);
        }

        private static void Reject(int key, string why)
        {
            if (++rejects <= 20) Plugin.Debug("server path: rejected from connection " + key + ": " + why);
        }

        /// <summary>The full state of the player's team: its server pings, the player colours and the team pings of the others.</summary>
        private static void Resync(int key, double now)
        {
            if (!byKey.TryGetValue(key, out (INetworkPlayer conn, ulong steamId, string team) v) || v.team == null) return;
            foreach ((string team, Ping ping) in serverPings.Of(v.team, now)) Send(v.conn, PingWire.ServerPing(ping, now));
            foreach ((ulong sender, int colour) in copies.ColoursFor(v.team, v.steamId)) Send(v.conn, PingWire.PlayerColour(sender, colour));
            foreach (Ping p in copies.RelayFor(v.team, v.steamId, now)) Send(v.conn, PingWire.Encode(p, now));
        }

        private static void RaiseRemoved(Ping p, double now)
        {
            if (p.Category == PingCategory.Ping) PingApi.RaiseRemoved(View(p, now));
        }

        private static PingInfo View(Ping p, double now)
        {
            PingView v = ServerViews.OfPlayerPing(p, copies.TeamOf(p.Sender), copies.NameOf(p.Sender) ?? GameContext.NameOf(p.Sender), now, copies.Limits,
                copies.ColourOf(p.Sender));
            return Info(v);
        }

        private static PingInfo Info(PingView v) =>
            new PingInfo(v.Id, v.Faction, v.Source, v.Kind, v.X, v.Z, v.UnitId, v.Label, v.SenderSteamId, v.SenderName, v.AgeSeconds,
                v.RemainingSeconds, v.Colour);

        private static PingSource SourceOf(ServerPingKind kind) =>
            kind == ServerPingKind.MissionTarget ? PingSource.MissionTarget : kind == ServerPingKind.AcceptedRequest ? PingSource.AcceptedRequest : PingSource.Objective;

        // PingApi's backend.

        internal static int PlaceServerPing(FactionHQ team, ServerPingKind kind, GlobalPosition at, Unit unit, string label, float ttlSeconds)
        {
            string t = TeamName(team);
            if (!Active || t == null) return 0;
            double now = Now;
            uint unitId = unit != null ? unit.persistentID.Id : 0;
            uint id = serverPings.Place(t, SourceOf(kind), at.x, at.z, unitId, label, ttlSeconds, now);
            if (id == 0) return 0;
            Ping p = serverPings.Of(t, now).First(v => v.ping.Id == id).ping;
            string line = PingWire.ServerPing(p, now);
            foreach (INetworkPlayer conn in TeamPeers(t, 0)) Send(conn, line);
            return ServerViews.ApiId(id);
        }

        internal static bool RemoveServerPing(int id)
        {
            if (id <= 0) return false;
            string t = serverPings.Remove((uint)id);
            if (t == null) return false;
            string line = PingWire.ServerRemove((uint)id);
            foreach (INetworkPlayer conn in TeamPeers(t, 0)) Send(conn, line);
            return true;
        }

        internal static void ClearServerPings(FactionHQ team, ServerPingKind kind)
        {
            string t = TeamName(team);
            if (t == null) return;
            List<uint> ids = serverPings.Clear(t, SourceOf(kind));
            if (ids.Count == 0) return;
            string line = PingWire.ServerClear(SourceOf(kind));
            foreach (INetworkPlayer conn in TeamPeers(t, 0)) Send(conn, line);
        }

        internal static IReadOnlyList<PingInfo> Pings(FactionHQ team)
        {
            double now = Now;
            string t = team != null ? TeamName(team) : null;
            if (team != null && t == null) return new List<PingInfo>();
            var list = new List<PingInfo>();
            foreach (Ping p in copies.PingsOf(t, now)) list.Add(View(p, now));
            foreach ((string pt, Ping p) in serverPings.Of(t, now)) list.Add(Info(ServerViews.OfServerPing(p, pt, now)));
            return list;
        }

        internal static IReadOnlyList<WaypointInfo> Waypoints(FactionHQ team)
        {
            double now = Now;
            string t = team != null ? TeamName(team) : null;
            if (team != null && t == null) return new List<WaypointInfo>();
            return copies.WaypointsOf(t, now).Select(p =>
            {
                WaypointView v = ServerViews.OfWaypoint(p, copies.TeamOf(p.Sender), copies.NameOf(p.Sender) ?? GameContext.NameOf(p.Sender), copies.IsDone(p),
                    copies.IsCurrent(p), copies.ColourOf(p.Sender));
                return new WaypointInfo(v.OwnerSteamId, v.OwnerName, v.Faction, v.Name, v.X, v.Z, v.AltitudeMetres, v.Done, v.Current, v.Follow, v.Colour);
            }).ToList();
        }

        internal static IReadOnlyList<WingmanLink> Wingmen(FactionHQ team)
        {
            string t = team != null ? TeamName(team) : null;
            if (team != null && t == null) return new List<WingmanLink>();
            return copies.Links(t).Select(l => new WingmanLink(l.a, copies.NameOf(l.a) ?? GameContext.NameOf(l.a), l.b, copies.NameOf(l.b) ?? GameContext.NameOf(l.b), l.team))
                .ToList();
        }
    }
}
