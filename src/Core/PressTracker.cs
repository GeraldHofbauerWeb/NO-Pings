using System;
using System.Collections.Generic;

namespace NOPings.Core
{
    /// <summary>What the mod does when a binding fires.</summary>
    public enum PingAction
    {
        Ping,
        UnpingLast,
        ClearAll,
        /// <summary>Places a waypoint at the cursor (map only).</summary>
        PlaceWaypoint,
        /// <summary>Adds the pinged enemy units to the target list (phase 25).</summary>
        LockPings,
        /// <summary>A ping on the ground under the cursor or in view, never on a unit (phase 26).</summary>
        GroundPing,
    }

    public enum PressEvent
    {
        None,
        /// <summary>A short press: on release when the chord also has a hold binding, otherwise on the press itself.</summary>
        Short,
        /// <summary>Held for the press delay; fires once per press.</summary>
        Hold,
    }

    /// <summary>
    /// The short-versus-hold state machine of one chord (modifiers plus trigger), fed once per frame.
    /// - A press counts only when the chord is armed at that moment (exact modifiers held, the map ready); the press is
    ///   then owned until release, even if the modifier is let go first.
    /// - With a hold binding, "short" fires on release and only if the hold did not fire; the hold fires once when the
    ///   press delay is reached (the game's own Cancel does the same: deselect last on release, deselect all on a hold).
    /// - Without a hold binding, "short" fires on the press, like the game's Select.
    /// <see cref="Owned"/> tells the game patches to skip the game's own reaction to the same input.
    /// </summary>
    public sealed class ChordTracker
    {
        private bool wasDown;
        private bool holdFired;
        private double pressTime;

        public ChordTracker(bool hasShort, bool hasHold)
        {
            HasShort = hasShort;
            HasHold = hasHold;
        }

        public bool HasShort { get; }
        public bool HasHold { get; }
        /// <summary>A press that belongs to the mod is in progress.</summary>
        public bool Active { get; private set; }
        /// <summary>The owned press ended in the last update; true until the next one, so game code that runs later in
        /// the same frame and reacts to the release (GetButtonUp) is still suppressed.</summary>
        public bool ReleasedThisUpdate { get; private set; }
        public bool Owned => Active || ReleasedThisUpdate;
        /// <summary>The trigger was down at the last update; a press edge is down now and not down then.</summary>
        public bool WasDown => wasDown;

        public PressEvent Update(bool down, bool armed, double now, double holdDelay)
        {
            var result = PressEvent.None;
            ReleasedThisUpdate = false;
            if (!Active)
            {
                if (down && !wasDown && armed)
                {
                    Active = true;
                    pressTime = now;
                    holdFired = false;
                    if (HasShort && !HasHold) result = PressEvent.Short;
                }
            }
            else if (down)
            {
                if (HasHold && !holdFired && now - pressTime >= Math.Max(0.05, holdDelay))
                {
                    holdFired = true;
                    result = PressEvent.Hold;
                }
            }
            else
            {
                Active = false;
                ReleasedThisUpdate = true;
                if (HasShort && HasHold && !holdFired) result = PressEvent.Short;
            }
            wasDown = down;
            return result;
        }

        /// <summary>Forgets a press in progress (mission change, bindings reloaded).</summary>
        public void Reset()
        {
            Active = false;
            ReleasedThisUpdate = false;
            holdFired = false;
        }
    }

    /// <summary>The bindings that share one chord: at most one short and one hold action, and their tracker.</summary>
    public sealed class BindingGroup
    {
        internal BindingGroup(Binding chord)
        {
            Chord = chord;
        }

        /// <summary>Modifiers and trigger of the group; its <see cref="Binding.Hold"/> is meaningless.</summary>
        public Binding Chord { get; }
        public PingAction? ShortAction { get; internal set; }
        public PingAction? HoldAction { get; internal set; }
        public ChordTracker Tracker { get; internal set; }

        /// <summary>Where a press counts: <see cref="Binding.WorksIn"/>, and waypoints on the map only (phase 26, Seb).</summary>
        public bool WorksIn(InputContext context) =>
            Chord.WorksIn(context) && !(context == InputContext.Cockpit &&
                                        (ShortAction ?? PingAction.PlaceWaypoint) == PingAction.PlaceWaypoint &&
                                        (HoldAction ?? PingAction.PlaceWaypoint) == PingAction.PlaceWaypoint);

        public PingAction? ActionFor(PressEvent e) =>
            e == PressEvent.Short ? ShortAction : e == PressEvent.Hold ? HoldAction : null;
    }

    public static class BindingSet
    {
        /// <summary>
        /// Groups the bindings by chord, so "Alt+Cancel" and "Alt+Cancel:hold" share one tracker. Null bindings
        /// (unparsable config text) are skipped. Two actions on the same chord and press type: the first wins, and a
        /// warning says so.
        /// </summary>
        public static List<BindingGroup> Build(IEnumerable<KeyValuePair<PingAction, Binding>> bindings, List<string> warnings)
        {
            var groups = new List<BindingGroup>();
            var byKey = new Dictionary<string, BindingGroup>();
            foreach (KeyValuePair<PingAction, Binding> kv in bindings)
            {
                Binding b = kv.Value;
                if (b == null) continue;
                string key = ChordKey(b);
                if (!byKey.TryGetValue(key, out BindingGroup g))
                {
                    g = new BindingGroup(b);
                    byKey[key] = g;
                    groups.Add(g);
                }
                if (b.Hold)
                {
                    if (g.HoldAction.HasValue) { warnings?.Add($"{kv.Key} ({b}) is already bound to {g.HoldAction}; ignored."); continue; }
                    g.HoldAction = kv.Key;
                }
                else
                {
                    if (g.ShortAction.HasValue) { warnings?.Add($"{kv.Key} ({b}) is already bound to {g.ShortAction}; ignored."); continue; }
                    g.ShortAction = kv.Key;
                }
            }
            foreach (BindingGroup g in groups) g.Tracker = new ChordTracker(g.ShortAction.HasValue, g.HoldAction.HasValue);
            return groups;
        }

        /// <summary>Modifiers, kind and trigger, case-insensitive; the hold suffix is not part of the chord.</summary>
        public static string ChordKey(Binding b) => (int)b.Modifiers + "|" + b.Kind + "|" + b.Trigger.ToLowerInvariant();
    }
}
