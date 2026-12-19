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
    }
}
