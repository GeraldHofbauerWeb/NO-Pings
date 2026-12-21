using System.Collections.Generic;
using System.Linq;
using NOPings.Core;
using UnityEngine;
using Ping = NOPings.Core.Ping;

namespace NOPings.Game
{
    // Phase 18 (Seb, 2026-12-21): numbers 1 to 10, reused (WaypointNumbers); the route follows placement, not the number.
    // Waypoints (phase 2, Gerry 2026-12-20): Mod + right click on the map places WP1, WP2 ... at the height chosen in
    // the WP tab. They go only to the selected wingmen, live in the same book as the pings (category Waypoint) and stay
    // until deleted or the mission ends. The follow waypoint on the own aircraft is retired (phase 9, 0.7.0).
    // Routes are local (Core.RouteState): one current waypoint per owner, completed when the own aircraft comes within
    // the waypoint's arrival radius (horizontal), the next becomes current. This holds for the own route and, on this
    // client, for a wingman's shared route as well: the receiver's aircraft drives completion on his side.
    // Phase 8 (Seb, 2026-12-21): a waypoint selected in the WP list can be changed: its height (the waypoint again with
    // the same id, which replaces it everywhere) and its own arrival radius (set at placing from "radius for new
    // waypoints", sent in a `D` line after the waypoint's, so wingmen complete it at the owner's radius).
    internal static class Waypoints
    {
        internal static readonly RouteState Route = new RouteState();
        /// <summary>The WP list's selected waypoint (phase 8).</summary>
        internal static readonly WaypointSelection Selection = new WaypointSelection();
        private static double nextTick;
        private static int prunedRevision = -1;
        private static bool followChecked;
        /// <summary>Phase 18: the number of the last own waypoint placed (0 before the first), where the search for a free one starts.</summary>
        private static int lastNumber;

        /// <summary>The radius for new waypoints (the config), also what a waypoint without its own completes at.</summary>
        internal static double NewRadius => Mathf.Clamp(Plugin.ArrivalRadius.Value, PingWire.MinRadius, PingWire.MaxRadius);

        /// <summary>The waypoints of the WP pane: own ones and those of selected wingmen, deselected (hidden) ones included.</summary>
        internal static List<Ping> Listed()
        {
            ulong self = PingService.Self;
            return PingService.Book.Snapshot(PingService.Now, PingCategory.Waypoint)
                .Where(p => ShareRules.ShowWaypointsOf(p.Sender, self, Wingmen.Book))
                .ToList();
        }

        /// <summary>What the map and the HUD draw: the listed ones without the deselected.</summary>
        internal static List<Ping> Drawn() => Listed().Where(p => !Route.IsHidden(p)).ToList();

        internal static IEnumerable<ulong> Owners(List<Ping> list) => list.Where(p => p.Kind == PingKind.Waypoint).Select(p => p.Sender).Distinct();

        internal static Ping CurrentOf(ulong owner, List<Ping> list) => Route.Current(list, owner);

        /// <summary>Places an own waypoint at the cursor's map position with the chosen height.</summary>
        internal static bool PlaceAt(GlobalPosition at)
        {
            ulong self = PingService.Self;
            if (self == 0) return false;
            // Phase 18 (Seb): WP1 to WP10, the first free number from the last placed; with all 10 taken the oldest goes first
            // (removed everywhere, as a delete) and the new one takes its number (Core.WaypointNumbers).
            List<Ping> own = PingService.Book.Of(self).Where(p => p.Kind == PingKind.Waypoint).ToList();
            if (own.Count == 0) lastNumber = 0;
            int number = WaypointNumbers.Next(own, lastNumber, out Ping replaced);
            if (replaced != null)
            {
                if (Selection.IsSelected(replaced)) Selection.Clear();
                PingService.RemoveOwn(replaced.Id);
                Plugin.Debug("waypoint " + replaced.Name + " makes room (all " + WaypointNumbers.Max + " taken)");
            }
            double? altitude = WaypointHeights.Metres(Plugin.WaypointHeight.Value, TabUi.Imperial);
            var wp = new Ping(self, PingService.NextId(), PingKind.Waypoint, at.x, at.z, 0, PingService.Now, PingSource.Player, number, altitude);
            // Its own radius from "radius for new waypoints", before it goes out, so the radius line can follow at once.
            Route.SetRadius(wp, NewRadius);
            bool ok = PingService.AddOwn(wp);
            if (!ok) return false;
            lastNumber = number;
            SendRadius(wp);
            // Seb (2026-12-21): after placing, the WP tab's rows show the values for new waypoints again.
            Selection.Clear();
            Plugin.Debug("waypoint placed: " + wp.Name + " " + WaypointHeights.ShortLabel(altitude, TabUi.Imperial) + ", radius " + NewRadius.ToString("0") + " m");
            return true;
        }

        /// <summary>
        /// A new height for an own waypoint (phase 8): the waypoint again with the same id, number and position, which
        /// replaces it in the book, at the wingmen's and on the server; its route state and radius stay.
        /// </summary>
        internal static bool SetHeight(Ping p, int index)
        {
            if (!WaypointEdit.CanEdit(p, PingService.Self)) return false;
            double? altitude = WaypointHeights.Metres(index, TabUi.Imperial);
            if (altitude.HasValue == p.Altitude.HasValue && (!altitude.HasValue || System.Math.Abs(altitude.Value - p.Altitude.Value) < 0.5)) return false;
            Ping changed = WaypointEdit.WithAltitude(p, altitude);
            bool ok = PingService.AddOwn(changed);
            Plugin.Debug("waypoint height: " + p.Name + " " + WaypointHeights.ShortLabel(altitude, TabUi.Imperial) + (ok ? "" : " (not taken)"));
            return ok;
        }

        /// <summary>A new arrival radius for an own waypoint (phase 8), sent to the wingmen and the server in a radius line.</summary>
        internal static bool SetRadius(Ping p, double metres)
        {
            if (!WaypointEdit.CanEdit(p, PingService.Self)) return false;
            Route.SetRadius(p, metres);
            SendRadius(p);
            Plugin.Debug("waypoint radius: " + p.Name + " " + metres.ToString("0") + " m");
            return true;
        }

        /// <summary>SET CURRENT (phase 8): the waypoint becomes its route's current one (routes are local, so a wingman's too).</summary>
        internal static void MakeCurrent(Ping p)
        {
            if (p == null || p.Kind != PingKind.Waypoint) return;
            Route.MakeCurrent(p);
        }

        /// <summary>NEXT (0.8.0): the owner's current waypoint done, the next one in order current; null when there is none.</summary>
        internal static Ping Next(ulong owner)
        {
            Ping next = Route.Next(Listed(), owner);
            if (next != null) Plugin.Debug("next waypoint: " + next.Name + (owner == PingService.Self ? "" : " (" + GameContext.NameOf(owner) + ")"));
            return next;
        }

        /// <summary>An own waypoint's radius line (it has one from placing), or null.</summary>
        internal static string RadiusLine(Ping p) =>
            p != null && p.Kind == PingKind.Waypoint && Route.HasRadius(p) ? PingWire.Radius(p.Sender, p.Id, Route.RadiusOf(p, NewRadius)) : null;

        private static void SendRadius(Ping p)
        {
            string line = RadiusLine(p);
            if (line == null) return;
            SteamTransport.SendTo(PingService.Receivers(PingCategory.Waypoint), line);
            ServerClient.Copy(line);
        }

        /// <summary>A wingman's radius line (phase 8): kept for one of his waypoints in the book; anything else is dropped.</summary>
        internal static void OnRadius(WireMessage m)
        {
            string why = ShareRules.RejectRadius(m.Sender, m.Id, PingService.Book, Wingmen.Book);
            if (why != null)
            {
                Plugin.Debug("radius from " + m.Sender + "/" + m.Id + " dropped: " + why);
                return;
            }
            Route.SetRadius(m.Sender, m.Id, m.Radius);
            Plugin.Debug("radius from " + m.Sender + "/" + m.Id + ": " + m.Radius.ToString("0") + " m");
        }

        /// <summary>Deletes an own waypoint (the WP pane's delete); the next one becomes current.</summary>
        internal static bool Delete(Ping p)
        {
            if (p == null || p.Sender != PingService.Self) return false;
            return PingService.RemoveOwn(p.Id);
        }

        /// <summary>The own waypoints and how many of them are done, for the clear button.</summary>
        internal static (int done, int total) OwnCounts()
        {
            int done = 0, total = 0;
            foreach (Ping p in OwnRoute())
            {
                total++;
                if (Route.IsDone(p)) done++;
            }
            return (done, total);
        }

        /// <summary>Removes the own done waypoints; each goes out as a remove, as a single delete does.</summary>
        internal static int RemoveDone() => RemoveOwn(OwnRoute().Where(p => Route.IsDone(p)).ToList());

        /// <summary>Removes all own waypoints; the wingmen's stay.</summary>
        internal static int RemoveAllOwn() => RemoveOwn(OwnRoute());

        private static List<Ping> OwnRoute()
        {
            ulong self = PingService.Self;
            return self == 0 ? new List<Ping>() : PingService.Book.Of(self).Where(p => p.Kind == PingKind.Waypoint).ToList();
        }

        private static int RemoveOwn(List<Ping> list)
        {
            int n = 0;
            foreach (Ping p in list)
                if (PingService.RemoveOwn(p.Id)) n++;
            if (n > 0) Plugin.Debug("own waypoints removed: " + n);
            return n;
        }

        /// <summary>A wingman was selected or became a wingman: he gets the own waypoints, each with its radius line.</summary>
        internal static void SendOwnTo(ulong id)
        {
            if (!Wingmen.IsSelectedOnline(id)) return;
            ulong self = PingService.Self;
            double now = PingService.Now;
            foreach (Ping p in PingService.Book.Of(self).Where(p => p.Kind == PingKind.Waypoint))
            {
                SteamTransport.SendTo(id, PingWire.Encode(p, now));
                string radius = RadiusLine(p);
                if (radius != null) SteamTransport.SendTo(id, radius);
            }
        }

        /// <summary>
        /// Phase 9: once per game start, an own follow waypoint left in the book goes, and its removal goes out. The book
        /// is not kept across game starts and takes no follow waypoint since 0.7.0, so this is a guard only.
        /// </summary>
        private static void RetireOwnFollow()
        {
            followChecked = true;
            ulong self = PingService.Self;
            foreach (Ping p in PingService.Book.Of(self).Where(p => PingRules.IsRetired(p.Kind)).ToList())
                if (PingService.RemoveOwn(p.Id)) Plugin.Log.LogInfo("Removed an old follow waypoint (retired in 0.7.0).");
        }

        /// <summary>Four times a second: completes waypoints the own aircraft has reached.</summary>
        internal static void Tick(double now)
        {
            if (now < nextTick) return;
            nextTick = now + 0.25;
            if (!followChecked && PingService.Self != 0) RetireOwnFollow();
            List<Ping> list = Listed();
            if (prunedRevision != PingService.Book.Revision)
            {
                prunedRevision = PingService.Book.Revision;
                Route.Prune(PingService.Book.Snapshot(now, PingCategory.Waypoint));
            }
            Aircraft own = GameContext.LocalAircraft;
            if (own == null || own.disabled) return;
            GlobalPosition at = own.GlobalPosition();
            // Each waypoint at its own radius (the owner's); one without at the radius for new waypoints (phase 8).
            double fallback = NewRadius;
            foreach (ulong owner in Owners(list).ToList())
            {
                Ping reached = Route.Advance(list, owner, at.x, at.z, fallback);
                if (reached == null) continue;
                Ping next = Route.Current(list, owner);
                string whose = owner == PingService.Self ? "" : " (" + GameContext.NameOf(owner) + ")";
                Plugin.Debug("waypoint reached: " + reached.Name + whose + ", next " + (next?.Name ?? "none"));
                Sounds.Play(PingSound.Ping);
            }
        }

        internal static void Clear()
        {
            Route.Clear();
            Selection.Clear();
            lastNumber = 0;
        }

        /// <summary>"WP2", a wingman's "WP2 Seb".</summary>
        internal static string Title(Ping p) => WaypointList.Title(p, PingService.Self, GameContext.NameOf);

        /// <summary>"30k ft", "GRD", or another height in the same short style ("3k m").</summary>
        internal static string HeightText(Ping p) =>
            WaypointHeights.ShortText(p.Altitude, TabUi.Imperial);
    }
}
