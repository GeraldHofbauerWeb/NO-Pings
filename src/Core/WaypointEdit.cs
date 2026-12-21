using System;
using System.Collections.Generic;
using System.Linq;

namespace NOPings.Core
{
    /// <summary>
    /// The WP tab's selected waypoint (phase 8, Seb 2026-12-21), apart from the route's current one. A row click selects
    /// it, a click on the selected row clears the selection; a deleted or cleared waypoint clears it (see
    /// <see cref="Resolve"/>), and the game side clears it when the WP tab closes and after a new waypoint is placed.
    /// </summary>
    public sealed class WaypointSelection
    {
        private (ulong sender, uint id)? selected;

        public bool Any => selected.HasValue;

        public bool IsSelected(Ping p) => p != null && selected.HasValue && selected.Value.sender == p.Sender && selected.Value.id == p.Id;

        /// <summary>A row click: selects the waypoint, or clears the selection when it was the selected one. True when selected now.</summary>
        public bool Click(Ping p)
        {
            if (p == null || p.Kind != PingKind.Waypoint) return false;
            if (IsSelected(p))
            {
                selected = null;
                return false;
            }
            selected = (p.Sender, p.Id);
            return true;
        }

        public void Clear() => selected = null;

        /// <summary>The selected waypoint among the listed ones; one that is gone (deleted, cleared) clears the selection.</summary>
        public Ping Resolve(IEnumerable<Ping> listed)
        {
            if (!selected.HasValue) return null;
            (ulong sender, uint id) key = selected.Value;
            Ping p = listed.FirstOrDefault(w => w.Sender == key.sender && w.Id == key.id && w.Kind == PingKind.Waypoint);
            if (p == null) selected = null;
            return p;
        }
    }

    /// <summary>What the WP tab's height and radius rows show: the selected waypoint's values, or those for new waypoints.</summary>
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
        public static WaypointEditView View(Ping selected, ulong self, Func<ulong, string> nameOf, bool imperial, int newHeightIndex,
            double newRadius, RouteState route)
        {
            if (selected == null)
                return new WaypointEditView
                {
                    Target = null,
                    Editable = true,
                    Caption = "New waypoints",
                    HeightIndex = WaypointHeights.Clamp(newHeightIndex),
                    RadiusIndex = PanelChoices.RadiusIndex(newRadius),
                };
            bool own = CanEdit(selected, self);
            return new WaypointEditView
            {
                Target = selected,
                Editable = own,
                Caption = WaypointList.Title(selected, self, nameOf) + (own ? "" : " (read only)"),
                HeightIndex = WaypointHeights.IndexOf(selected.Altitude, imperial),
                RadiusIndex = PanelChoices.RadiusIndex(route != null ? route.RadiusOf(selected, newRadius) : newRadius),
            };
        }

        /// <summary>
        /// The waypoint with another height: same sender, id, number, position and time, so the book replaces it
        /// (<see cref="AddResult.Replaced"/>) here, at the wingmen's and on the server; its route state stays (keyed by id).
        /// </summary>
        public static Ping WithAltitude(Ping p, double? altitude) =>
            new Ping(p.Sender, p.Id, p.Kind, p.X, p.Z, p.UnitId, p.Created, p.Source, p.Number, altitude, p.Label, p.Ttl);

        /// <summary>
        /// Whose route NEXT steps (0.8.0, Seb 2026-12-21: DELETE became NEXT): the selected waypoint's owner's, else the own
        /// route. Deleting is by unticking a row or by CLEAR.
        /// </summary>
        public static ulong NextOwner(Ping selected, ulong self) => selected != null ? selected.Sender : self;

        /// <summary>A row's checkmark (0.8.0, the PNG rule): an own waypoint is deleted for everyone, a wingman's hidden here only.</summary>
        public static PingCheck Check(Ping p, ulong self, bool hiddenNow) => PingVisibility.Click(p, self, hiddenNow);

        /// <summary>
        /// What SET CURRENT makes current: the selected waypoint, own or a wingman's (routes are local), unless it is its
        /// route's current one already.
        /// </summary>
        public static Ping SetCurrentTarget(Ping selected, Ping currentOfItsOwner)
        {
            if (selected == null) return null;
            bool already = currentOfItsOwner != null && currentOfItsOwner.Sender == selected.Sender && currentOfItsOwner.Id == selected.Id;
            return already ? null : selected;
        }
    }
}
