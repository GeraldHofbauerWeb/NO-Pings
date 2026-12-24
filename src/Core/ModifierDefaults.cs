namespace NOPings.Core
{
    /// <summary>What to do about the "Ping modifier" action's default keys at a given moment.</summary>
    public enum DefaultKeysDecision
    {
        /// <summary>Give it Left Alt and Right Alt now.</summary>
        Add,
        /// <summary>The player already has a binding for it; leave it.</summary>
        SkipBound,
        /// <summary>The mod gave it defaults before and the player removed them: respect that.</summary>
        SkipUnbound,
        /// <summary>The actions are not in Rewired: "Mod" means the Alt keys.</summary>
        Fallback,
    }

    /// <summary>How "Mod" in a binding is held, after the default keys were dealt with.</summary>
    public enum ModifierState
    {
        /// <summary>Not decided yet (Rewired not up).</summary>
        Unknown,
        /// <summary>The player's own binding.</summary>
        Bound,
        /// <summary>The mod added the defaults this session.</summary>
        Added,
        /// <summary>Deliberately unbound: "Mod" bindings do not fire until the player binds it again.</summary>
        Unbound,
        /// <summary>No action, or the defaults could not be added: the Alt keys count as "Mod" (and a binding, if any).</summary>
        Fallback,
    }

    /// <summary>
    /// The default keys of the "Ping modifier" (Gerry, 2026-12-20): Rewired cannot build keyboard bindings before it
    /// runs, so the mod adds Left and Right Alt once at run time, after the game's own data store has loaded the saved
    /// bindings. A flag remembers that it did, so a player who removes them on purpose does not get them back at every
    /// start; "Restore defaults" in the controls menu brings them back.
    /// </summary>
    public static class ModifierDefaults
    {
        /// <param name="actionsAvailable">Rewired knows the mod's actions.</param>
        /// <param name="bound">The modifier has a binding in any of the player's maps.</param>
        /// <param name="appliedBefore">The flag: the mod gave it its defaults in an earlier session.</param>
        /// <param name="restore">Called right after the controls menu's "Restore defaults".</param>
        public static DefaultKeysDecision Decide(bool actionsAvailable, bool bound, bool appliedBefore, bool restore)
        {
            if (!actionsAvailable) return DefaultKeysDecision.Fallback;
            if (bound) return DefaultKeysDecision.SkipBound;
            if (appliedBefore && !restore) return DefaultKeysDecision.SkipUnbound;
            return DefaultKeysDecision.Add;
        }

        /// <summary>
        /// Phase 26 (Seb): whether an action gets its default key (P for Set ping, O for Set waypoint): by the modifier's
        /// rules, so once and only while it has no binding, and only when nothing else is on that key.
        /// </summary>
        public static bool GivesKey(bool bound, bool appliedBefore, bool restore, bool keyTaken) =>
            !keyTaken && Decide(true, bound, appliedBefore, restore) == DefaultKeysDecision.Add;

        /// <summary>Whether "Mod" is held: the action itself, or in the fallback the Alt keys as well.</summary>
        public static bool ModHeld(ModifierState state, bool altHeld, bool actionHeld)
        {
            switch (state)
            {
                case ModifierState.Bound:
                case ModifierState.Added:
                case ModifierState.Unbound:
                    return actionHeld;
                default:
                    return altHeld || actionHeld;
            }
        }
    }
}
