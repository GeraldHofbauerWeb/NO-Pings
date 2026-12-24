using System.Collections.Generic;
using System.Linq;
using NOPings.Core;
using Ping = NOPings.Core.Ping;
using UnityEngine;

namespace NOPings.Game
{
    // The client's pings: the book with everyone's active pings, the own ping counter, and the glue between input,
    // transport and the views. Own pings show at once and go to the modded teammates; received ones were checked by
    // the transport (current teammate, sender matches) before they get here.
    internal static class PingService
    {
        internal static readonly PingBook Book = new PingBook();
        /// <summary>Pings unticked in the PNG list (phase 11): not drawn here, still listed.</summary>
        internal static readonly PingVisibility Hidden = new PingVisibility();
        private static int hiddenPrunedRevision = -1;

        // Seeded from the clock, so ids from before a game restart rarely collide with new ones on a teammate's book.
        private static uint nextId = (uint)(System.DateTime.UtcNow.Ticks / System.TimeSpan.TicksPerSecond % 1000000) + 1;
        private static (int, int, int)? missionKey;
        private static double nextSweep;

        /// <summary>The clock all pings are dated with: real time, so it runs on while the game is paused.</summary>
        internal static double Now => Time.realtimeSinceStartupAsDouble;

        internal static ulong Self => GameContext.LocalSteamId;

        /// <summary>Once per frame: notices a mission or side change and sweeps expired pings.</summary>
        internal static void Tick()
        {
            (int, int, int)? key = GameContext.MissionKey();
            if (!key.Equals(missionKey))
            {
                if (missionKey != null || Book.Count > 0)
                    Plugin.Debug("mission or side changed (" + (missionKey?.ToString() ?? "none") + " -> " + (key?.ToString() ?? "none") + "): pings cleared");
                missionKey = key;
                Book.ClearAll();
                Hidden.Clear();
                PingPositions.Clear();
                Waypoints.Clear();
                WaypointHud.ClearLabels();
                SteamTransport.Reset();
            }
            double now = Now;
            if (now >= nextSweep)
            {
                nextSweep = now + 0.5;
                foreach (Ping p in Book.Sweep(now)) Plugin.Debug("expired " + p);
                // Pings stay now, so one on a destroyed unit must go even while nothing draws it (phase 26).
                PingPositions.DropDestroyed();
            }
            if (hiddenPrunedRevision != Book.Revision)
            {
                hiddenPrunedRevision = Book.Revision;
                Hidden.Prune(Book.Snapshot(now, PingCategory.Ping));
            }
        }

        /// <summary>A fresh id for an own ping or waypoint.</summary>
        internal static uint NextId()
        {
            uint id = nextId++;
            if (nextId == 0) nextId = 1;
            return id;
        }

        /// <summary>
        /// Who gets an own entry (Core.ShareRules): pings the whole team while "Team" is on in the WP tab, else only the
        /// selected wingmen; waypoints only ever the selected wingmen.
        /// </summary>
        internal static List<ulong> Receivers(PingCategory category) =>
            ShareRules.Receivers(category, Plugin.ShareWithTeam.Value, SteamTransport.ModdedPeers, Wingmen.IsSelectedOnline);

        /// <summary>Places an own ping; true when it is in the book now.</summary>
        internal static bool PlaceOwn(PingKind kind, GlobalPosition at, uint unitId)
        {
            ulong self = Self;
            if (self == 0 || !PingRules.IsPing(kind)) return false;
            // Phase 21 (Seb, 2026-12-21: duplicates filled the list): a press on a unit that already has my active ping
            // refreshes it: the same id, dated now (the last to make room), the current point, to the top of the list and to everyone
            // again (they replace it by id and move it to the newest). Another sender's ping on it is taken over by the new
            // one (PingBook keeps one ping per unit, the newest).
            if (kind == PingKind.Target && unitId != 0)
            {
                // Phase 24 (Seb): no player ping on a commander target; the unit is marked for the whole side already.
                if (!CommanderLabels.AllowsPlayerPing(Book.CommanderOn(unitId, Now)))
                {
                    Plugin.Debug("no ping: unit " + unitId + " is the commander's target");
                    return false;
                }
                Ping mine = Book.OnUnit(self, unitId, Now);
                if (mine != null)
                {
                    Plugin.Debug("refreshing own ping " + mine + " (a press on the same unit)");
                    return AddOwn(new Ping(self, mine.Id, kind, at.x, at.z, unitId, Now));
                }
            }
            return AddOwn(new Ping(self, NextId(), kind, at.x, at.z, kind == PingKind.Target ? unitId : 0, Now));
        }

        /// <summary>Adds an own ping or waypoint and sends it to its receivers.</summary>
        internal static bool AddOwn(Ping ping)
        {
            AddResult result = Book.Add(ping, Now, out Ping dropped);
            Plugin.Debug("own " + ping + ": " + result + (dropped != null ? ", dropped " + dropped : "") +
                         (Book.LastMerged.Count > 0 ? ", took over " + string.Join(", ", Book.LastMerged) : ""));
            if (result != AddResult.Added && result != AddResult.Replaced) return false;
            List<ulong> to = Receivers(ping.Category);
            string line = PingWire.Encode(ping, Now);
            SteamTransport.SendTo(to, line);
            // A copy for a server that runs NO-Pings (phase 4), once it has said hello.
            ServerClient.Copy(line);
            // Teammates apply their own cap, which may be larger: tell them which one went.
            if (dropped != null)
            {
                SteamTransport.SendTo(to, PingWire.Remove(ping.Sender, dropped.Id));
                ServerClient.Copy(PingWire.Remove(ping.Sender, dropped.Id));
            }
            return true;
        }

        /// <summary>Removes the newest own ping (not a waypoint); true when there was one.</summary>
        internal static bool UnpingLast()
        {
            ulong self = Self;
            Ping last = self != 0 ? Book.RemoveLast(self) : null;
            if (last == null)
            {
                Plugin.Debug("unping last: no own ping");
                return false;
            }
            Plugin.Debug("own ping removed: " + last);
            // To every modded teammate: who got it may have changed with the Team switch since.
            SteamTransport.Broadcast(PingWire.Remove(self, last.Id));
            ServerClient.Copy(PingWire.Remove(self, last.Id));
            return true;
        }

        /// <summary>Removes one own ping or waypoint (a list's remove button); true when it was there.</summary>
        internal static bool RemoveOwn(uint id)
        {
            ulong self = Self;
            if (self == 0 || !Book.Remove(self, id)) return false;
            Plugin.Debug("own entry removed from a list: " + self + "/" + id);
            SteamTransport.Broadcast(PingWire.Remove(self, id));
            ServerClient.Copy(PingWire.Remove(self, id));
            return true;
        }

        /// <summary>Removes all own pings (not the waypoints); returns how many there were.</summary>
        internal static int ClearOwn()
        {
            ulong self = Self;
            if (self == 0) return 0;
            int n = Book.Clear(self, PingCategory.Ping);
            Plugin.Debug("own pings cleared: " + n);
            SteamTransport.Broadcast(PingWire.Clear(self));
            ServerClient.Copy(PingWire.Clear(self));
            return n;
        }

        /// <summary>
        /// CLEAR PINGS, holding Remove ping, the modifier with the held unlock key (phase 27, Seb): the own pings go for
        /// everyone, the other players' are hidden on this client until their row is ticked. Returns how many of both.
        /// </summary>
        internal static int ClearAll()
        {
            int own = ClearOwn();
            int hidden = Hidden.HideOthers(Book.Snapshot(Now, PingCategory.Ping), Self);
            Plugin.Debug("clear pings: " + own + " own removed, " + hidden + " of others hidden");
            return own + hidden;
        }

        /// <summary>The own active pings, encoded for a teammate who just turned out to be modded (if he gets pings).</summary>
        internal static List<string> OwnPingsFor(ulong teammate)
        {
            var lines = new List<string>();
            ulong self = Self;
            if (self == 0) return lines;
            double now = Now;
            bool pings = Plugin.ShareWithTeam.Value || Wingmen.IsSelectedOnline(teammate);
            bool waypoints = Wingmen.IsSelectedOnline(teammate);
            foreach (Ping p in Book.Of(self))
            {
                if (Book.IsExpired(p, now) || !PingRules.Carried(p.Kind)) continue;
                if (!(p.Category == PingCategory.Ping ? pings : waypoints)) continue;
                lines.Add(PingWire.Encode(p, now));
                // Phase 8: a waypoint's radius right after it.
                string radius = Waypoints.RadiusLine(p);
                if (radius != null) lines.Add(radius);
            }
            return lines;
        }

        /// <summary>Sends a modded teammate the own pings and waypoints he is entitled to; ones he has stay as they are.</summary>
        internal static void SendOwnTo(ulong teammate)
        {
            foreach (string line in OwnPingsFor(teammate)) SteamTransport.SendTo(teammate, line);
        }

        /// <summary>Team sharing was switched on: the pings already placed go to everyone (phase 26: they no longer expire).</summary>
        internal static void SendOwnToTeam()
        {
            foreach (ulong id in SteamTransport.ModdedPeers.ToList()) SendOwnTo(id);
        }

        /// <summary>A message from a teammate that passed the transport's checks.</summary>
        internal static void OnRemote(WireMessage m)
        {
            switch (m.Type)
            {
                case WireType.Ping:
                    Ping ping = m.ToPing(Now);
                    if (ServerClient.Tombstones.IsStale(ping, Now)) break;
                    AddResult result = Book.Add(ping, Now, out Ping dropped);
                    Plugin.Debug("received " + ping + ": " + result + (dropped != null ? ", dropped " + dropped : ""));
                    break;
                case WireType.Waypoint:
                    if (PingRules.IsRetired(m.Kind))
                    {
                        // Phase 9: a 0.4-0.6 wingman's follow waypoint ("L"): decoded, and dropped here.
                        Plugin.Debug("dropped a follow waypoint from " + m.Sender + " (retired in 0.7.0)");
                        break;
                    }
                    // Waypoints only from wingmen (pairing is mutual, so we are his too).
                    if (!ShareRules.AcceptWaypointFrom(m.Sender, Wingmen.Book))
                    {
                        Plugin.Debug("rejected waypoint from " + m.Sender + ": not a wingman");
                        break;
                    }
                    Ping wp = m.ToPing(Now);
                    AddResult wpResult = Book.Add(wp, Now, out Ping wpDropped);
                    Plugin.Debug("received " + wp + ": " + wpResult + (wpDropped != null ? ", dropped " + wpDropped : ""));
                    break;
                case WireType.Remove:
                    // Remembered, so a late copy relayed by the server does not bring it back.
                    ServerClient.Tombstones.Removed(m.Sender, m.Id, Now);
                    Plugin.Debug("received remove " + m.Sender + "/" + m.Id + ": " + (Book.Remove(m.Sender, m.Id) ? "removed" : "not found"));
                    break;
                case WireType.Clear:
                    ServerClient.Tombstones.Cleared(m.Sender, Now);
                    Plugin.Debug("received clear " + m.Sender + ": " + Book.Clear(m.Sender, PingCategory.Ping) + " removed");
                    break;
                case WireType.ClearWaypoints:
                    Plugin.Debug("received clear waypoints " + m.Sender + ": " + Book.Clear(m.Sender, PingCategory.Waypoint) + " removed");
                    break;
                case WireType.Radius:
                    Waypoints.OnRadius(m);
                    break;
            }
        }

        /// <summary>A teammate left or changed sides: his pings go.</summary>
        internal static void DropSender(ulong sender)
        {
            int n = Book.Clear(sender);
            if (n > 0) Plugin.Debug("dropped " + n + " pings of " + sender + " (left the team)");
        }

        /// <summary>A designated unit was destroyed: its designation is done, on every client by itself.</summary>
        internal static void DropDestroyedTarget(Ping ping)
        {
            if (Book.Remove(ping.Sender, ping.Id)) Plugin.Debug("target destroyed, designation removed: " + ping);
        }

        internal static bool IsOwn(Ping ping) => ping.Sender == Self;

        internal static bool Shows(Ping ping) => DisplaySettings.ShownOnClients(ping.Source);

        /// <summary>What the map and the HUD draw: what the display switches show, without the pings unticked in the list.</summary>
        internal static bool Drawn(Ping ping) => Shows(ping) && !Hidden.IsHidden(ping);
    }
}
