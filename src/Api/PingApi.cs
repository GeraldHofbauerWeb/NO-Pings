using System;
using System.Collections.Generic;

namespace NOPings.Api
{
    /// <summary>The server pings a commander can place for a team; each matches a client display toggle.</summary>
    public enum ServerPingKind
    {
        /// <summary>Shown under the client's "Mission targets" toggle.</summary>
        MissionTarget,
        /// <summary>Shown under the client's "Accepted requests" toggle.</summary>
        AcceptedRequest,
        /// <summary>Shown under the client's "Objectives" toggle.</summary>
        Objective,
    }

    /// <summary>A ping as the server knows it: a player ping (a client's copy) or a server ping. Immutable.</summary>
    public sealed class PingInfo
    {
        public PingInfo(int id, string faction, string source, string kind, double x, double z, uint unitId, string label,
            ulong senderSteamId, string senderName, double ageSeconds, double remainingSeconds, string colour)
        {
            Id = id;
            Faction = faction ?? "";
            Source = source ?? "";
            Kind = kind ?? "";
            X = x;
            Z = z;
            UnitId = unitId;
            Label = label ?? "";
            SenderSteamId = senderSteamId;
            SenderName = senderName ?? "";
            AgeSeconds = ageSeconds;
            RemainingSeconds = remainingSeconds;
            Colour = colour ?? "";
        }

        /// <summary>A server ping's id (as PlaceServerPing returned it), or the player ping's id within its sender.</summary>
        public int Id { get; }
        /// <summary>The team's faction name (Faction.factionName).</summary>
        public string Faction { get; }
        /// <summary>"player", "mission_target", "accepted_request" or "objective".</summary>
        public string Source { get; }
        /// <summary>"ground" or "target".</summary>
        public string Kind { get; }
        /// <summary>GlobalPosition x in metres.</summary>
        public double X { get; }
        /// <summary>GlobalPosition z in metres.</summary>
        public double Z { get; }
        /// <summary>The designated unit's persistent id; 0 for none.</summary>
        public uint UnitId { get; }
        /// <summary>A server ping's label; empty for player pings.</summary>
        public string Label { get; }
        /// <summary>The sending player's Steam ID; 0 for a server ping.</summary>
        public ulong SenderSteamId { get; }
        public string SenderName { get; }
        public double AgeSeconds { get; }
        /// <summary>Seconds until it expires; -1 when it does not expire.</summary>
        public double RemainingSeconds { get; }
        /// <summary>"#RRGGBB": the player colour the sender chose, in its default shade, or the server colour.</summary>
        public string Colour { get; }
    }

    /// <summary>A player's waypoint as the server knows it from his copy. Immutable.</summary>
    public sealed class WaypointInfo
    {
        public WaypointInfo(ulong ownerSteamId, string ownerName, string faction, string name, double x, double z, double? altitudeMetres,
            bool done, bool current, bool follow, string colour)
        {
            OwnerSteamId = ownerSteamId;
            OwnerName = ownerName ?? "";
            Faction = faction ?? "";
            Name = name ?? "";
            X = x;
            Z = z;
            AltitudeMetres = altitudeMetres;
            Done = done;
            Current = current;
            Follow = follow;
            Colour = colour ?? "";
        }

        public ulong OwnerSteamId { get; }
        public string OwnerName { get; }
        public string Faction { get; }
        /// <summary>"WP1", "WP2" ...</summary>
        public string Name { get; }
        public double X { get; }
        public double Z { get; }
        /// <summary>Metres above sea level; null for a ground waypoint (GRD).</summary>
        public double? AltitudeMetres { get; }
        /// <summary>Completed on the owner's side.</summary>
        public bool Done { get; }
        /// <summary>The owner's current waypoint.</summary>
        public bool Current { get; }
        /// <summary>Always false: follow waypoints are retired since NO-Pings 0.7.0 (kept so PingApi v1 does not break).</summary>
        public bool Follow { get; }
        public string Colour { get; }
    }

    /// <summary>Two players who are wingmen. Immutable.</summary>
    public sealed class WingmanLink
    {
        public WingmanLink(ulong a, string aName, ulong b, string bName, string faction)
        {
            A = a;
            AName = aName ?? "";
            B = b;
            BName = bName ?? "";
            Faction = faction ?? "";
        }

        public ulong A { get; }
        public string AName { get; }
        public ulong B { get; }
        public string BName { get; }
        public string Faction { get; }
    }

    /// <summary>
    /// NO-Pings on the server, for NO-Commander (phase 4). Server side, main thread only. Nothing here throws into the
    /// caller: unknown or empty states give empty lists, failed calls 0 or false.
    /// </summary>
    public static class PingApi
    {
        public const int ApiVersion = 1;

        /// <summary>True while the server transport runs: this process is the dedicated server or host and has NO-Pings.</summary>
        public static bool ServerActive => Safe(() => Server.ServerHub.Active, false);

        /// <summary>
        /// A commander marker for one team's NO-Pings clients. <paramref name="unit"/> may be null (a ground marker);
        /// <paramref name="ttlSeconds"/> 0 keeps it until removed. Returns its id (&gt; 0), or 0 when not possible.
        /// </summary>
        public static int PlaceServerPing(FactionHQ team, ServerPingKind kind, GlobalPosition at, Unit unit, string label, float ttlSeconds) =>
            Safe(() => Server.ServerHub.PlaceServerPing(team, kind, at, unit, label, ttlSeconds), 0);

        public static bool RemoveServerPing(int id) => Safe(() => Server.ServerHub.RemoveServerPing(id), false);

        public static void ClearServerPings(FactionHQ team, ServerPingKind kind) => Safe(() =>
        {
            Server.ServerHub.ClearServerPings(team, kind);
            return 0;
        }, 0);

        /// <summary>Player pings (clients' copies) and server pings of a team; null = all teams.</summary>
        public static IReadOnlyList<PingInfo> Pings(FactionHQ team) => Safe(() => Server.ServerHub.Pings(team), Empty<PingInfo>());

        /// <summary>The players' waypoints of a team (from their copies); null = all teams.</summary>
        public static IReadOnlyList<WaypointInfo> Waypoints(FactionHQ team) => Safe(() => Server.ServerHub.Waypoints(team), Empty<WaypointInfo>());

        /// <summary>The wingman pairs of a team (from the players' reports); null = all teams.</summary>
        public static IReadOnlyList<WingmanLink> Wingmen(FactionHQ team) => Safe(() => Server.ServerHub.Wingmen(team), Empty<WingmanLink>());

        /// <summary>A client's player-ping copy arrived on the server.</summary>
        public static event Action<PingInfo> PlayerPingPlaced;

        /// <summary>A client's player-ping copy went (removed, cleared, expired, or its sender left).</summary>
        public static event Action<PingInfo> PlayerPingRemoved;

        internal static void RaisePlaced(PingInfo p) => Raise(PlayerPingPlaced, p);

        internal static void RaiseRemoved(PingInfo p) => Raise(PlayerPingRemoved, p);

        private static void Raise(Action<PingInfo> handlers, PingInfo p)
        {
            if (handlers == null || p == null) return;
            foreach (Delegate d in handlers.GetInvocationList())
            {
                try { ((Action<PingInfo>)d)(p); }
                catch (Exception e) { Plugin.Log.LogWarning("PingApi: an event handler threw: " + e.Message); }
            }
        }

        private static IReadOnlyList<T> Empty<T>() => Array.Empty<T>();

        private static T Safe<T>(Func<T> f, T fallback)
        {
            try
            {
                T r = f();
                return r == null ? fallback : r;
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("PingApi: " + e.Message);
                return fallback;
            }
        }
    }
}
