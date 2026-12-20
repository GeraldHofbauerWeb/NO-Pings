using System;
using System.Collections.Generic;
using System.Linq;

namespace NOPings.Core
{
    /// <summary>One row of the WP tab's waypoint list: "[x] WP1  30k ft  12.4km  [delete]".</summary>
    public sealed class WaypointRow
    {
        public Ping Waypoint;
        public string Title;
        public string Height;
        public string Range;
        public bool Own;
        public bool Current;
        public bool Done;
        public bool Hidden;
    }

    /// <summary>The WP tab's waypoint list (Gerry, 2026-12-20: rows like the target tab's, the current one highlighted).</summary>
    public static class WaypointList
    {
        /// <summary>"WP1" for an own waypoint, "WP1 Seb" for a wingman's, "Follow Seb" / "Follow you" for a follow waypoint.</summary>
        public static string Title(Ping p, ulong self, Func<ulong, string> nameOf)
        {
            if (p.Kind == PingKind.Follow) return "Follow " + (p.Sender == self ? "you" : nameOf(p.Sender));
            return p.Sender == self ? p.Name : p.Name + " " + nameOf(p.Sender);
        }

        /// <summary>
        /// The rows: the own route first, then the follow waypoints, then each wingman's route (by his name); a route in
        /// its order. Range is horizontal from <paramref name="viewer"/> to <paramref name="positionOf"/> (a follow
        /// waypoint moves with its aircraft), empty without a viewer.
        /// </summary>
        public static List<WaypointRow> Rows(IEnumerable<Ping> listed, RouteState route, ulong self, Func<ulong, string> nameOf,
            (double x, double z)? viewer, Func<double, string> formatDistance, Func<double?, string> formatHeight,
            Func<Ping, (double x, double z)> positionOf = null)
        {
            positionOf = positionOf ?? (p => (p.X, p.Z));
            List<Ping> all = listed.Where(p => PingRules.IsWaypoint(p.Kind)).ToList();
            var rows = new List<WaypointRow>();
            var owners = all.Where(p => p.Kind == PingKind.Waypoint).Select(p => p.Sender).Distinct()
                .OrderBy(o => o == self ? 0 : 1).ThenBy(o => o == self ? "" : nameOf(o), StringComparer.OrdinalIgnoreCase).ToList();
            var currents = new HashSet<(ulong, uint)>();
            foreach (ulong owner in owners)
            {
                Ping c = route.Current(all, owner);
                if (c != null) currents.Add((c.Sender, c.Id));
            }
            IEnumerable<Ping> ordered = RouteState.Ordered(all, self)
                .Concat(all.Where(p => p.Kind == PingKind.Follow).OrderBy(p => p.Sender == self ? 0 : 1).ThenBy(p => nameOf(p.Sender), StringComparer.OrdinalIgnoreCase))
                .Concat(owners.Where(o => o != self).SelectMany(o => RouteState.Ordered(all, o)));
            foreach (Ping p in ordered)
            {
                (double x, double z) at = positionOf(p);
                rows.Add(new WaypointRow
                {
                    Waypoint = p,
                    Title = Title(p, self, nameOf),
                    Height = p.Kind == PingKind.Follow ? "" : formatHeight(p.Altitude),
                    Range = viewer.HasValue ? formatDistance(Distance.Metres(viewer.Value.x, viewer.Value.z, at.x, at.z)) : "",
                    Own = p.Sender == self,
                    Current = currents.Contains((p.Sender, p.Id)),
                    Done = route.IsDone(p),
                    Hidden = route.IsHidden(p),
                });
            }
            return rows;
        }
    }
}
