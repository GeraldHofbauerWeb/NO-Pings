using System.Collections.Generic;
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
        internal static readonly DisplaySettings Display = new DisplaySettings();

        // Seeded from the clock, so ids from before a game restart rarely collide with new ones on a teammate's book.
        private static uint nextId = (uint)(System.DateTime.UtcNow.Ticks / System.TimeSpan.TicksPerSecond % 1000000) + 1;
        private static (int, int, int)? missionKey;
        private static double nextSweep;

        /// <summary>The clock all pings are dated with: real time, so it runs on while the game is paused.</summary>
        internal static double Now => Time.realtimeSinceStartupAsDouble;

        internal static ulong Self => GameContext.LocalSteamId;

        internal static void ApplyConfig()
        {
            // One lifetime per kind for all pings, own ones included; a change applies to the pings already there.
            foreach (Ping p in Book.ApplyLimits(new PingLimits(Plugin.GroundLifetime.Value, Plugin.TargetLifetime.Value, Plugin.MaxPerPlayer.Value)))
                Plugin.Debug("dropped by the lower cap: " + p);
            Display.PlayerPings = Plugin.ShowPlayerPings.Value;
            Display.MissionTargets = Plugin.ShowMissionTargets.Value;
            Display.AcceptedRequests = Plugin.ShowAcceptedRequests.Value;
            Display.Objectives = Plugin.ShowObjectives.Value;
        }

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
                PingPositions.Clear();
                SteamTransport.Reset();
            }
            double now = Now;
            if (now >= nextSweep)
            {
                nextSweep = now + 0.5;
                foreach (Ping p in Book.Sweep(now)) Plugin.Debug("expired " + p);
            }
        }

        /// <summary>Places an own ping; true when it is in the book now.</summary>
        internal static bool PlaceOwn(PingKind kind, GlobalPosition at, uint unitId)
        {
            ulong self = Self;
            if (self == 0 || !PingRules.CarriedInPhase1(kind)) return false;
            var ping = new Ping(self, nextId++, kind, at.x, at.z, kind == PingKind.Target ? unitId : 0, Now);
            if (nextId == 0) nextId = 1;
            AddResult result = Book.Add(ping, Now, out Ping dropped);
            Plugin.Debug("own " + ping + ": " + result + (dropped != null ? ", dropped " + dropped : ""));
            if (result != AddResult.Added && result != AddResult.Replaced) return false;
            SteamTransport.Broadcast(PingWire.Encode(ping, Now));
            // Teammates apply their own cap, which may be larger: tell them which one went.
            if (dropped != null) SteamTransport.Broadcast(PingWire.Remove(self, dropped.Id));
            return true;
        }

        /// <summary>Removes the newest own ping; true when there was one.</summary>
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
            SteamTransport.Broadcast(PingWire.Remove(self, last.Id));
            return true;
        }

        /// <summary>Removes one own ping (the PNG tab's remove button); true when it was there.</summary>
        internal static bool RemoveOwn(uint id)
        {
            ulong self = Self;
            if (self == 0 || !Book.Remove(self, id)) return false;
            Plugin.Debug("own ping removed from the list: " + self + "/" + id);
            SteamTransport.Broadcast(PingWire.Remove(self, id));
            return true;
        }

        /// <summary>Removes all own pings; returns how many there were.</summary>
        internal static int ClearOwn()
        {
            ulong self = Self;
            if (self == 0) return 0;
            int n = Book.Clear(self);
            Plugin.Debug("own pings cleared: " + n);
            SteamTransport.Broadcast(PingWire.Clear(self));
            return n;
        }

        /// <summary>The own active pings, encoded for a teammate who just turned out to be modded.</summary>
        internal static List<string> OwnPingsForResend()
        {
            var lines = new List<string>();
            ulong self = Self;
            if (self == 0) return lines;
            double now = Now;
            foreach (Ping p in Book.Of(self))
            {
                if (!Book.IsExpired(p, now)) lines.Add(PingWire.Encode(p, now));
            }
            return lines;
        }

        /// <summary>A message from a teammate that passed the transport's checks.</summary>
        internal static void OnRemote(WireMessage m)
        {
            switch (m.Type)
            {
                case WireType.Ping:
                    Ping ping = m.ToPing(Now);
                    AddResult result = Book.Add(ping, Now, out Ping dropped);
                    Plugin.Debug("received " + ping + ": " + result + (dropped != null ? ", dropped " + dropped : ""));
                    break;
                case WireType.Remove:
                    Plugin.Debug("received remove " + m.Sender + "/" + m.Id + ": " + (Book.Remove(m.Sender, m.Id) ? "removed" : "not found"));
                    break;
                case WireType.Clear:
                    Plugin.Debug("received clear " + m.Sender + ": " + Book.Clear(m.Sender) + " removed");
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

        internal static bool Shows(Ping ping) => Display.Shows(ping.Source, IsOwn(ping));
    }
}
