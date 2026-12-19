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
        /// <summary>Your own aircraft: a follow waypoint for your wingmen.</summary>
        Follow,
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
    /// The hover rule from Seb's spec (2026-12-19): ground pings the team, an enemy is designated,
    /// a friendly player becomes a wingman, your own aircraft gets a follow waypoint.
    /// </summary>
    public static class PingRules
    {
        public static PingKind KindFor(HoverTarget hover)
        {
            switch (hover)
            {
                case HoverTarget.Ground: return PingKind.Ground;
                case HoverTarget.EnemyUnit: return PingKind.Target;
                case HoverTarget.FriendlyPlayer: return PingKind.Wingman;
                case HoverTarget.Self: return PingKind.Follow;
                // A friendly AI unit is no wingman; the press marks the ground under it instead.
                case HoverTarget.FriendlyAiUnit: return PingKind.Ground;
                default: return PingKind.None;
            }
        }

        /// <summary>
        /// The kinds that live in the ping book and go over the wire in phase 1: ground pings and target designations.
        /// Wingman requests and follow waypoints come with friends in phase 2.
        /// </summary>
        public static bool CarriedInPhase1(PingKind kind) => kind == PingKind.Ground || kind == PingKind.Target;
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
