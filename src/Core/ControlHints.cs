namespace NOPings.Core
{
    /// <summary>
    /// The empty lists' hints (phase 27, Seb 2026-12-24): how to place a ping or a waypoint with the keys the player has
    /// set, by the names the controls menu shows; an action without a key is named as such. Null or blank = no key.
    /// </summary>
    public static class ControlHints
    {
        public const string KeysAt = "Controls > Edit bindings > NO-Pings";
        public const string ColoursAt = "Settings > Accessibility > NO-PINGS (at the bottom)";

        /// <summary>The WP list: the Set waypoint key on the map, or the Ping modifier with a right click.</summary>
        public static string Waypoints(string key, string modifier)
        {
            const string none = "No waypoints. ";
            if (Has(key))
                return none + (Has(modifier)
                    ? "Press " + key + " or hold " + modifier + " and right-click the map."
                    : "Press " + key + " on the map. The Ping modifier has no key.");
            return none + (Has(modifier)
                ? "Set waypoint has no key. Hold " + modifier + " and right-click the map."
                : "No keys set for waypoints: " + KeysAt + ".");
        }

        /// <summary>The PNG list: the Set ping key, or the Ping modifier with the game's lock key (Target Select).</summary>
        public static string Pings(string key, string modifier, string lockKey)
        {
            const string none = "No active pings. ";
            bool chord = Has(modifier) && Has(lockKey);
            if (Has(key))
                return none + "Press " + key + (chord ? " or hold " + modifier + " and press " + lockKey + "."
                    : ". " + (Has(modifier) ? "Target Select has no key." : "The Ping modifier has no key."));
            return none + (chord
                ? "Set ping has no key. Hold " + modifier + " and press " + lockKey + "."
                : "No keys set for pings: " + KeysAt + ".");
        }

        private static bool Has(string key) => !string.IsNullOrWhiteSpace(key);
    }
}
