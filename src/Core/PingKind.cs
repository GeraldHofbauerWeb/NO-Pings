namespace NOPings.Core
{
    /// <summary>What a press of the ping key does, decided by what is under the cursor on the map.</summary>
    public enum PingKind
    {
        /// <summary>Nothing pingable under the cursor.</summary>
        None,
        /// <summary>Empty ground: a ping for the team.</summary>
        Ground,
        /// <summary>An enemy unit: designates it as a target for the team.</summary>
        Target,
        /// <summary>A friendly player: asks him to become a wingman (both sides confirm).</summary>
        Wingman,
        /// <summary>
        /// Retired in 0.7.0 (phase 9, Seb 2026-12-21): what the follow waypoint of a 0.4-0.6 client (its `L` line) decodes
        /// to. It is dropped on arrival, never placed, kept in no book and never sent.
        /// </summary>
        Follow,
        /// <summary>A waypoint of a route (Mod + right click on the map), shared with the selected wingmen.</summary>
        Waypoint,
    }

    /// <summary>The two families in the book: pings (team, short-lived) and waypoints (wingmen, kept until deleted).</summary>
    public enum PingCategory
    {
        Ping,
        Waypoint,
    }

    /// <summary>What the map reports under the cursor, reduced to what the ping rule needs.</summary>
    public enum HoverTarget
    {
        Nothing,
        Ground,
        EnemyUnit,
        FriendlyPlayer,
        FriendlyAiUnit,
        Self,
    }

    /// <summary>
    /// The hover rule from Seb's spec (2026-12-19): ground pings the team, an enemy is designated, a friendly player
    /// becomes a wingman. The own aircraft gave a follow waypoint until 0.7.0; since then a ping there is a ground ping at
    /// that spot, like anywhere else (Seb, 2026-12-21).
    /// </summary>
    public static class PingRules
    {
        /// <summary>
        /// The sender of server pings (phase 4): no Steam account has this id (individual Steam IDs start at
        /// 76561197960265728), so the server's markers never mix with a player's.
        /// </summary>
        public const ulong ServerSender = 0x4E4F50;

        public static PingKind KindFor(HoverTarget hover)
        {
            switch (hover)
            {
                case HoverTarget.Ground: return PingKind.Ground;
                case HoverTarget.EnemyUnit: return PingKind.Target;
                case HoverTarget.FriendlyPlayer: return PingKind.Wingman;
                // Phase 9 (Seb, 2026-12-21): the own aircraft is no ping target; the press marks the ground below it.
                case HoverTarget.Self: return PingKind.Ground;
                // A friendly AI unit is no wingman; the press marks the ground under it instead.
                case HoverTarget.FriendlyAiUnit: return PingKind.Ground;
                default: return PingKind.None;
            }
        }

        /// <summary>Ground pings and target designations: short-lived, for the team.</summary>
        public static bool IsPing(PingKind kind) => kind == PingKind.Ground || kind == PingKind.Target;

        /// <summary>Waypoints: kept until deleted, for the selected wingmen only.</summary>
        public static bool IsWaypoint(PingKind kind) => kind == PingKind.Waypoint;

        /// <summary>A kind that only an older client still sends (the follow waypoint): decoded, then dropped.</summary>
        public static bool IsRetired(PingKind kind) => kind == PingKind.Follow;

        /// <summary>The kinds that live in the ping book and go over the wire. A wingman request is a message of its own.</summary>
        public static bool Carried(PingKind kind) => IsPing(kind) || IsWaypoint(kind);

        public static PingCategory CategoryOf(PingKind kind) => IsWaypoint(kind) || IsRetired(kind) ? PingCategory.Waypoint : PingCategory.Ping;
    }

    /// <summary>Which ping types the player wants to see (the settings tab on the map).</summary>
    public sealed class DisplaySettings
    {
        public bool PlayerPings { get; set; } = true;
        public bool MissionTargets { get; set; } = true;
        public bool AcceptedRequests { get; set; } = true;
        public bool Objectives { get; set; } = true;

        /// <summary>
        /// Own pings always show: switching player pings off hides the teammates' ones, and the player still sees
        /// what he placed (and can remove it).
        /// </summary>
        public bool Shows(PingSource source, bool own)
        {
            switch (source)
            {
                case PingSource.Player: return own || PlayerPings;
                case PingSource.MissionTarget: return MissionTargets;
                case PingSource.AcceptedRequest: return AcceptedRequests;
                case PingSource.Objective: return Objectives;
                default: return false;
            }
        }
    }
}
