using System;
using System.Collections.Generic;
using System.Linq;

namespace NOPings.Core
{
    /// <summary>What the WP tab's height and radius rows show: the active waypoint's values, or without one those for new waypoints.</summary>
    public sealed class WaypointEditView
    {
        /// <summary>The waypoint the rows show and change; null for the values of new waypoints.</summary>
        public Ping Target;
        /// <summary>False for a wingman's waypoint: shown, greyed, not changed.</summary>
        public bool Editable;
        /// <summary>"New waypoints", "WP3", "WP3 Seb (read only)".</summary>
        public string Caption;
        /// <summary>The lit height button (0 GRD), or -1 when the height is none of the presets.</summary>
        public int HeightIndex;
        /// <summary>The lit radius button, or -1 when the radius is none of the offered ones.</summary>
        public int RadiusIndex;
    }

    /// <summary>The rules of editing a waypoint from the WP list (phase 8, Seb 2026-12-21): only own waypoints change.</summary>
    public static class WaypointEdit
    {
        public static bool CanEdit(Ping p, ulong self) => p != null && self != 0 && p.Sender == self && p.Kind == PingKind.Waypoint;

        /// <param name="newHeightIndex">The height preset for new waypoints (the config).</param>
        /// <param name="newRadius">The radius for new waypoints (the config), also what a waypoint without its own completes at.</param>
        public static WaypointEditView View(Ping active, ulong self, Func<ulong, string> nameOf, bool imperial, int newHeightIndex,
            double newRadius, RouteState route)
        {
            if (active == null)
                return new WaypointEditView
                {
                    Target = null,
                    Editable = true,
                    Caption = "New waypoints",
                    HeightIndex = WaypointHeights.Clamp(newHeightIndex),
                    RadiusIndex = PanelChoices.RadiusIndex(newRadius),
                };
            bool own = CanEdit(active, self);
            return new WaypointEditView
            {
                Target = active,
                Editable = own,
                Caption = WaypointList.Title(active, self, nameOf) + (own ? "" : " (read only)"),
                HeightIndex = WaypointHeights.IndexOf(active.Altitude, imperial),
                RadiusIndex = PanelChoices.RadiusIndex(route != null ? route.RadiusOf(active, newRadius) : newRadius),
            };
        }

        /// <summary>
        /// The waypoint with another height: same sender, id, number, position and time, so the book replaces it
        /// (<see cref="AddResult.Replaced"/>) here, at the wingmen's and on the server; its route state stays (keyed by id).
        /// </summary>
        public static Ping WithAltitude(Ping p, double? altitude) =>
            new Ping(p.Sender, p.Id, p.Kind, p.X, p.Z, p.UnitId, p.Created, p.Source, p.Number, altitude, p.Label, p.Ttl);

        /// <summary>A row's checkmark (0.8.0, the PNG rule): an own waypoint is deleted for everyone, a wingman's hidden here only.</summary>
        public static PingCheck Check(Ping p, ulong self, bool hiddenNow) => PingVisibility.Click(p, self, hiddenNow);

        /// <summary>
        /// Whether this is the own waypoint placed last (phase 26, Seb's option B): a new waypoint copies its height and radius,
        /// so a change to it also changes the values for new ones; a change to an earlier one does not.
        /// </summary>
        public static bool IsLastPlaced(Ping p, IEnumerable<Ping> waypoints) =>
            p != null && RouteState.Ordered(waypoints, p.Sender).LastOrDefault()?.Id == p.Id;
    }
}
