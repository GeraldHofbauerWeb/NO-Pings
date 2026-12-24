using System;

namespace NOPings.Core
{
    /// <summary>Where a ping comes from. Phase 1 carries player pings only; the other sources come from a server that
    /// runs NO-Pings (phase 4) and are already switchable in the settings.</summary>
    public enum PingSource
    {
        Player,
        MissionTarget,
        AcceptedRequest,
        Objective,
    }

    /// <summary>
    /// One active ping: who placed it, which of his pings it is, what it marks and when it was made.
    /// Immutable; a ping with the same sender and id replaces the old one in the <see cref="PingBook"/>.
    /// </summary>
    public sealed class Ping
    {
        /// <summary>The sender's Steam ID (64 bit).</summary>
        public ulong Sender { get; }
        /// <summary>Counts up per sender, so (Sender, Id) names one ping on every client.</summary>
        public uint Id { get; }
        public PingKind Kind { get; }
        /// <summary>Map position: the game's GlobalPosition x and z, in metres.</summary>
        public double X { get; }
        public double Z { get; }
        /// <summary>For a <see cref="PingKind.Target"/>: the designated unit's PersistentID; 0 for none.</summary>
        public uint UnitId { get; }
        /// <summary>Creation time on the local clock, in seconds. A received ping is back-dated by its age.</summary>
        public double Created { get; }
        public PingSource Source { get; }
        /// <summary>A waypoint's number within its owner's route: WP1, WP2 ... (0 for everything else).</summary>
        public int Number { get; }
        /// <summary>A waypoint's height above sea level in metres; null means on the ground there.</summary>
        public double? Altitude { get; }
        /// <summary>A server ping's label (the commander's text); null for player pings.</summary>
        public string Label { get; }
        /// <summary>A server ping's lifetime in seconds, 0 = until removed; player pings have none (phase 26).</summary>
        public double Ttl { get; }

        public Ping(ulong sender, uint id, PingKind kind, double x, double z, uint unitId, double created,
            PingSource source = PingSource.Player, int number = 0, double? altitude = null, string label = null, double ttl = 0)
        {
            Label = label;
            Ttl = double.IsNaN(ttl) || ttl < 0 ? 0 : ttl;
            Sender = sender;
            Id = id;
            Kind = kind;
            X = x;
            Z = z;
            UnitId = unitId;
            Created = created;
            Source = source;
            Number = number;
            Altitude = altitude;
        }

        public PingCategory Category => PingRules.CategoryOf(Kind);

        /// <summary>A server ping (the commander's marker), not a player's.</summary>
        public bool IsServer => Source != PingSource.Player;

        /// <summary>"WP3" for a waypoint, else empty.</summary>
        public string Name => Kind == PingKind.Waypoint ? "WP" + Number : "";

        public double Age(double now) => Math.Max(0, now - Created);

        public override string ToString() =>
            $"{Kind} {Sender}/{Id} at {X:0},{Z:0}" + (UnitId != 0 ? $" unit {UnitId}" : "") + (Number != 0 ? " " + Name : "") +
            (Altitude.HasValue ? $" alt {Altitude.Value:0}" : "");
    }

    /// <summary>
    /// How many pings and waypoints one player may have. Phase 26 (Seb, 2026-12-24): player pings have no timer, they stay
    /// until removed (or their unit is destroyed, the player leaves or changes side, the mission ends); the only limit is 10
    /// per player, fixed, the 11th drops the oldest as the waypoints do. Only a server ping can carry a TTL.
    /// </summary>
    public sealed class PingLimits
    {
        public const int DefaultMaxPerSender = 10;
        /// <summary>Phase 18 (Seb): waypoints WP1 to WP10; the server half keeps a wider cap of its own.</summary>
        public const int DefaultMaxWaypoints = 10;

        public int MaxPerSender { get; }
        /// <summary>Waypoints per player; an 11th drops his oldest (the placing side frees its number first, WaypointNumbers).</summary>
        public int MaxWaypoints { get; }

        public PingLimits(int maxPerSender = DefaultMaxPerSender, int maxWaypoints = DefaultMaxWaypoints)
        {
            MaxPerSender = Math.Max(1, Math.Min(20, maxPerSender));
            MaxWaypoints = Math.Max(1, Math.Min(50, maxWaypoints));
        }

        /// <summary>How many of this kind one sender may have: pings and waypoints have their own caps.</summary>
        public int CapFor(PingKind kind) => kind == PingKind.Waypoint ? MaxWaypoints : MaxPerSender;

        /// <summary>The server's pings for one team: many more than a player's, still bounded.</summary>
        public const int MaxServerPings = 200;

        /// <summary>A ping's lifetime: a server ping's TTL (0 = until removed); a player's ping or waypoint never expires.</summary>
        public double LifetimeOf(Ping ping) => ping.IsServer && ping.Ttl > 0 ? ping.Ttl : double.PositiveInfinity;
    }
}
