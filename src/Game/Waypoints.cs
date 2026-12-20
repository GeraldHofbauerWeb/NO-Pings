using System.Collections.Generic;
using System.Linq;
using NOPings.Core;
using UnityEngine;
using Ping = NOPings.Core.Ping;

namespace NOPings.Game
{
    // Waypoints (phase 2, Gerry 2026-12-20): Mod + right click on the map places WP1, WP2 ... at the height chosen in
    // the WP tab; Mod+Select on the own aircraft toggles a follow waypoint. They go only to the selected wingmen, live
    // in the same book as the pings (category Waypoint) and stay until deleted or the mission ends.
    // Routes are local (Core.RouteState): one current waypoint per owner, completed when the own aircraft comes within
    // the arrival radius (horizontal, 1.5 km by default), the next becomes current. This holds for the own route and,
    // on this client, for a wingman's shared route as well: the receiver's aircraft drives completion on his side.
    internal static class Waypoints
    {
        internal static readonly RouteState Route = new RouteState();
        private static double nextTick;
        private static int prunedRevision = -1;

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
            int number = RouteState.NextNumber(PingService.Book.Of(self));
            double? altitude = WaypointHeights.Metres(Plugin.WaypointHeight.Value, TabUi.Imperial);
            var wp = new Ping(self, PingService.NextId(), PingKind.Waypoint, at.x, at.z, 0, PingService.Now, PingSource.Player, number, altitude);
            bool ok = PingService.AddOwn(wp);
            if (ok) Plugin.Debug("waypoint placed: " + wp.Name + " " + WaypointHeights.ShortLabel(altitude, TabUi.Imperial));
            return ok;
        }

        /// <summary>Mod+Select on the own aircraft: a follow waypoint for the selected wingmen, or off again.</summary>
        internal static bool ToggleFollow()
        {
            ulong self = PingService.Self;
            Aircraft own = GameContext.LocalAircraft;
            if (self == 0 || own == null) return false;
            Ping existing = PingService.Book.Of(self).FirstOrDefault(p => p.Kind == PingKind.Follow);
            if (existing != null)
            {
                PingService.RemoveOwn(existing.Id);
                Wingmen.Message("Follow waypoint removed.");
                return true;
            }
            GlobalPosition at = own.GlobalPosition();
            var follow = new Ping(self, PingService.NextId(), PingKind.Follow, at.x, at.z, own.persistentID.Id, PingService.Now);
            bool ok = PingService.AddOwn(follow);
            if (ok)
            {
                int n = PingService.Receivers(PingCategory.Waypoint).Count;
                Wingmen.Message(n > 0 ? "Follow waypoint set for " + n + " wingman" + (n == 1 ? "" : "en") + "." : "Follow waypoint set (no wingman selected).");
            }
            return ok;
        }

        /// <summary>Deletes an own waypoint (the WP pane's delete); the next one becomes current.</summary>
        internal static bool Delete(Ping p)
        {
            if (p == null || p.Sender != PingService.Self) return false;
            return PingService.RemoveOwn(p.Id);
        }

        /// <summary>The own waypoints (not the follow waypoint) and how many of them are done, for the clear button.</summary>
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

        /// <summary>Removes all own waypoints; the follow waypoint and the wingmen's stay.</summary>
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

        /// <summary>A wingman was selected or became a wingman: he gets the own waypoints and the follow waypoint.</summary>
        internal static void SendOwnTo(ulong id)
        {
            if (!Wingmen.IsSelectedOnline(id)) return;
            ulong self = PingService.Self;
            double now = PingService.Now;
            foreach (Ping p in PingService.Book.Of(self).Where(p => p.Category == PingCategory.Waypoint))
                SteamTransport.SendTo(id, PingWire.Encode(p, now));
        }

        /// <summary>Four times a second: completes waypoints the own aircraft has reached.</summary>
        internal static void Tick(double now)
        {
            if (now < nextTick) return;
            nextTick = now + 0.25;
            List<Ping> list = Listed();
            if (prunedRevision != PingService.Book.Revision)
            {
                prunedRevision = PingService.Book.Revision;
                Route.Prune(PingService.Book.Snapshot(now, PingCategory.Waypoint));
            }
            Aircraft own = GameContext.LocalAircraft;
            if (own == null || own.disabled) return;
            GlobalPosition at = own.GlobalPosition();
            double radius = Mathf.Clamp(Plugin.ArrivalRadius.Value, 200, 20000);
            foreach (ulong owner in Owners(list).ToList())
            {
                Ping reached = Route.Advance(list, owner, at.x, at.z, radius);
                if (reached == null) continue;
                Ping next = Route.Current(list, owner);
                string whose = owner == PingService.Self ? "" : " (" + GameContext.NameOf(owner) + ")";
                Plugin.Debug("waypoint reached: " + reached.Name + whose + ", next " + (next?.Name ?? "none"));
                Sounds.Play(PingSound.Ping);
            }
        }

        internal static void Clear() => Route.Clear();

        /// <summary>"WP2", a wingman's "WP2 Seb", "Follow Seb".</summary>
        internal static string Title(Ping p) => WaypointList.Title(p, PingService.Self, GameContext.NameOf);

        /// <summary>"30k ft", "GRD", or the game's altitude reading for other heights.</summary>
        internal static string HeightText(Ping p)
        {
            if (p.Kind == PingKind.Follow) return "";
            return WaypointHeights.ShortLabel(p.Altitude, TabUi.Imperial) ?? TabUi.AltitudeText(p.Altitude ?? 0);
        }
    }
}
