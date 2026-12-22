namespace NOPings.Core
{
    /// <summary>What a press of the ping key does, decided by what is under the cursor on the map.</summary>
    public enum PingKind
    {
        /// <summary>Nothing pingable under the cursor.</summary>
        None,
        /// <summary>Empty ground: a ping for the team.</summary>
        Ground,
        /// <summary>
        /// A unit ping (the `T` line with the unit's id): an enemy designated as a target, or since 0.8.0 a friendly unit,
        /// players included. Each viewer decides friend or foe from the unit's side.
        /// </summary>
        Target,
        /// <summary>No ping kind since 0.8.0: a ping on a friendly player asked him to be a wingman until then.</summary>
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
    /// The hover rule: ground pings the team; a unit is pinged as a unit (phase 11, Seb 2026-12-21): an enemy, and any
    /// friendly unit, players included, so a ping on a friendly player asks him nothing any more (requests go through ASK
    /// on the WING tab). Each viewer tells friend from foe by the unit's side (<see cref="PingStyle.SideOf"/>). The own
    /// aircraft gives a ground ping at that spot (phase 9).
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
                // Phase 11: a friendly unit ping, the same wire line as an enemy's.
                case HoverTarget.FriendlyPlayer: return PingKind.Target;
                // Phase 9 (Seb, 2026-12-21): the own aircraft is no ping target; the press marks the ground below it.
                case HoverTarget.Self: return PingKind.Ground;
                case HoverTarget.FriendlyAiUnit: return PingKind.Target;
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
        /// <remarks>
        /// Phase 24 (Seb, 2026-12-22: commander pings are for mission targets): a client never shows the sources
        /// AcceptedRequest and Objective, whoever sends them (an older NO-Commander still may); the server half keeps
        /// accepting them for PingApi v1. Their switches are kept for old configs and no longer used.
        /// </remarks>
        public bool Shows(PingSource source, bool own)
        {
            switch (source)
            {
                case PingSource.Player: return own || PlayerPings;
                case PingSource.MissionTarget: return MissionTargets;
                default: return false;
            }
        }

        /// <summary>The sources a client shows at all (phase 24): the players' and the commander's mission targets.</summary>
        public static bool ShownOnClients(PingSource source) => source == PingSource.Player || source == PingSource.MissionTarget;
    }
}
