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

        public Ping(ulong sender, uint id, PingKind kind, double x, double z, uint unitId, double created,
            PingSource source = PingSource.Player)
        {
            Sender = sender;
            Id = id;
            Kind = kind;
            X = x;
            Z = z;
            UnitId = unitId;
            Created = created;
            Source = source;
        }

        public double Age(double now) => Math.Max(0, now - Created);

        public override string ToString() =>
            $"{Kind} {Sender}/{Id} at {X:0},{Z:0}" + (UnitId != 0 ? $" unit {UnitId}" : "");
    }

    /// <summary>
    /// How long pings live and how many one player may have. Defaults are assumptions for Gerry and Seb to confirm
    /// (2026-12-19): ground pings 90 s, target designations 300 s, at most 5 per player.
    /// </summary>
    public sealed class PingLimits
    {
        public const double DefaultGroundLifetime = 90;
        public const double DefaultTargetLifetime = 300;
        public const int DefaultMaxPerSender = 5;

        public double GroundLifetime { get; }
        public double TargetLifetime { get; }
        public int MaxPerSender { get; }

        /// <summary>Out-of-range config values are clamped: lifetimes to 5 s to 1 h, the cap to 1 to 20.</summary>
        public PingLimits(double groundLifetime = DefaultGroundLifetime, double targetLifetime = DefaultTargetLifetime,
            int maxPerSender = DefaultMaxPerSender)
        {
            GroundLifetime = ClampLifetime(groundLifetime);
            TargetLifetime = ClampLifetime(targetLifetime);
            MaxPerSender = Math.Max(1, Math.Min(20, maxPerSender));
        }

        public double LifetimeOf(PingKind kind) => kind == PingKind.Target ? TargetLifetime : GroundLifetime;

        private static double ClampLifetime(double seconds) =>
            double.IsNaN(seconds) ? 5 : Math.Max(5, Math.Min(3600, seconds));
    }
}
