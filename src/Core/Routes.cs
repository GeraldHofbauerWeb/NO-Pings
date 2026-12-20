using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace NOPings.Core
{
    /// <summary>
    /// The route of one owner as this client sees it (Gerry, 2026-12-20): his waypoints in placement order (WP1, WP2 ...),
    /// one of them current, those flown past done. The state is local: for a wingman's shared route the receiver's own
    /// aircraft decides what is done. Deselected waypoints (hidden on map and HUD) are skipped as current.
    /// The vanilla mission waypoints (ReachWaypointsObjective.CheckComplete) complete inside a 3D range around the point;
    /// here the range is horizontal and the height is ignored, as Gerry chose.
    /// </summary>
    public sealed class RouteState
    {
        public const double DefaultArrivalRadius = 1500;

        private readonly HashSet<(ulong, uint)> done = new HashSet<(ulong, uint)>();
        private readonly HashSet<(ulong, uint)> hidden = new HashSet<(ulong, uint)>();
        private readonly Dictionary<ulong, (uint id, int number)> current = new Dictionary<ulong, (uint, int)>();

        public bool IsDone(Ping p) => done.Contains((p.Sender, p.Id));

        public bool IsHidden(Ping p) => hidden.Contains((p.Sender, p.Id));

        /// <summary>The owner's waypoints in route order (by number, then placement).</summary>
        public static List<Ping> Ordered(IEnumerable<Ping> waypoints, ulong owner) =>
            waypoints.Where(p => p.Sender == owner && p.Kind == PingKind.Waypoint).OrderBy(p => p.Number).ThenBy(p => p.Created).ToList();

        /// <summary>
        /// The owner's current waypoint: the one chosen before while it is still there, not done and not hidden; else the
        /// next one after it in the route; else the first open one. Null when the route is finished or empty.
        /// </summary>
        public Ping Current(IEnumerable<Ping> waypoints, ulong owner)
        {
            List<Ping> route = Ordered(waypoints, owner);
            if (route.Count == 0)
            {
                current.Remove(owner);
                return null;
            }
            if (current.TryGetValue(owner, out (uint id, int number) was))
            {
                Ping same = route.Find(p => p.Id == was.id);
                if (same != null && Open(same)) return same;
                // Gone, done or hidden: the next open one after where it was.
                Ping next = route.FirstOrDefault(p => p.Number > was.number && Open(p)) ?? route.FirstOrDefault(Open);
                Remember(owner, next);
                return next;
            }
            Ping first = route.FirstOrDefault(Open);
            Remember(owner, first);
            return first;
        }

        /// <summary>Makes a waypoint current (a click in the list); a done one opens again.</summary>
        public void MakeCurrent(Ping p)
        {
            done.Remove((p.Sender, p.Id));
            hidden.Remove((p.Sender, p.Id));
            current[p.Sender] = (p.Id, p.Number);
        }

        /// <summary>
        /// Completes the owner's current waypoint when the aircraft is within <paramref name="radius"/> metres of it
        /// horizontally; the next open one becomes current. Returns the completed waypoint, or null.
        /// </summary>
        public Ping Advance(IEnumerable<Ping> waypoints, ulong owner, double x, double z, double radius)
        {
            List<Ping> all = waypoints as List<Ping> ?? waypoints.ToList();
            Ping now = Current(all, owner);
            if (now == null || Distance.Metres(x, z, now.X, now.Z) > radius) return null;
            done.Add((now.Sender, now.Id));
            Current(all, owner);
            return now;
        }

        /// <summary>Shows or hides a waypoint (the checkbox); a hidden one is skipped as current.</summary>
        public void SetVisible(Ping p, bool visible)
        {
            if (visible) hidden.Remove((p.Sender, p.Id));
            else hidden.Add((p.Sender, p.Id));
        }

        /// <summary>Forgets the state of waypoints that are gone.</summary>
        public void Prune(IEnumerable<Ping> alive)
        {
            var keys = new HashSet<(ulong, uint)>(alive.Select(p => (p.Sender, p.Id)));
            done.RemoveWhere(k => !keys.Contains(k));
            hidden.RemoveWhere(k => !keys.Contains(k));
        }

        public void Clear()
        {
            done.Clear();
            hidden.Clear();
            current.Clear();
        }

        private bool Open(Ping p) => !IsDone(p) && !IsHidden(p);

        private void Remember(ulong owner, Ping p)
        {
            if (p == null) current.Remove(owner);
            else current[owner] = (p.Id, p.Number);
        }

        /// <summary>
        /// The number for a new waypoint: one more than the highest the owner has now, so WP1, WP2, WP3 in placement
        /// order, and after all are deleted the route starts again at WP1.
        /// </summary>
        public static int NextNumber(IEnumerable<Ping> ownWaypoints)
        {
            int max = 0;
            foreach (Ping p in ownWaypoints) if (p.Kind == PingKind.Waypoint && p.Number > max) max = p.Number;
            return Math.Min(999, max + 1);
        }
    }

    /// <summary>
    /// The placement heights of the WP pane: GRD and five steps, in the player's unit system (Gerry, 2026-12-20).
    /// Imperial: 10k to 50k ft; metric: 3k to 15k m, round numbers as the game's metric readings are. The height is
    /// stored in metres; GRD means on the ground at the spot.
    /// </summary>
    public static class WaypointHeights
    {
        public const double MetresPerFoot = 0.3048;
        public const int DefaultIndex = 3;
        public static readonly string[] Labels = { "GRD", "10k", "20k", "30k", "40k", "50k" };
        public static readonly string[] MetricLabels = { "GRD", "3k", "6k", "9k", "12k", "15k" };

        public static int Count => Labels.Length;

        public static string Label(int index, bool imperial) => (imperial ? Labels : MetricLabels)[Clamp(index)];

        /// <summary>Metres above sea level for a preset, or null for GRD.</summary>
        public static double? Metres(int index, bool imperial)
        {
            index = Clamp(index);
            if (index == 0) return null;
            return imperial ? index * 10000 * MetresPerFoot : index * 3000;
        }

        /// <summary>
        /// A waypoint's height as a short label: "GRD", or "30k ft" / "9k m" when it is one of the presets of the player's
        /// system; null for any other height (the game side then uses its own altitude reading).
        /// </summary>
        public static string ShortLabel(double? metres, bool imperial)
        {
            if (!metres.HasValue) return "GRD";
            for (int i = 1; i < Count; i++)
            {
                if (Math.Abs(Metres(i, imperial).Value - metres.Value) < 1) return Label(i, imperial) + (imperial ? " ft" : " m");
            }
            return null;
        }

        public static int Clamp(int index) => Math.Max(0, Math.Min(Count - 1, index));
    }

    /// <summary>Phase 3: an enemy contact that is no longer observed shows in its faction's colour on the map.</summary>
    public static class StaleContacts
    {
        /// <summary>
        /// True when the game would paint the icon hostile (enemy, not selected) and its tracking says it is not seen any
        /// more (TrackingInfo.Observed() false: more than 4 s); the selected colour stays as it is.
        /// </summary>
        public static bool UseFactionColour(bool enabled, bool enemy, bool selected, bool tracked, bool observed) =>
            enabled && enemy && !selected && tracked && !observed;
    }

    /// <summary>The names of the mod's click actions in the game's controls settings, which act on the map only.</summary>
    public static class ClickActions
    {
        /// <summary>"Map ping (click)": with the Ping modifier, pings on the map (default left mouse button).</summary>
        public const string MapPing = "NOPingsMapClick";
        /// <summary>"Place waypoint (click)": with the Ping modifier, places a waypoint on the map (default right mouse button).</summary>
        public const string Waypoint = "NOPingsWaypointClick";

        public static bool IsMapOnly(string actionName) =>
            string.Equals(actionName, MapPing, StringComparison.OrdinalIgnoreCase) || string.Equals(actionName, Waypoint, StringComparison.OrdinalIgnoreCase);

        /// <summary>The mouse button an action stands in for when the actions are not in the game's controls (fallback).</summary>
        public static int FallbackMouseButton(string actionName) =>
            string.Equals(actionName, MapPing, StringComparison.OrdinalIgnoreCase) ? 0 : string.Equals(actionName, Waypoint, StringComparison.OrdinalIgnoreCase) ? 1 : -1;
    }
}
