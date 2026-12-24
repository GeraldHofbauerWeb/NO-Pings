using System.Collections.Generic;
using NOPings.Core;
using Ping = NOPings.Core.Ping;
using UnityEngine;

namespace NOPings.Game
{
    // Where a ping is right now, for the map and the cockpit view.
    // - Ground ping: the map point it was placed at; in 3D at terrain height, which the game itself finds with
    //   PathfindingAgent.RaycastTerrain (a ray down onto PhysicsLayers.StaticsMask, 0.35 IL). Without a hit (open sea,
    //   terrain not loaded yet) it tries again a few times and then takes sea level.
    // - Target: follows the unit's position as the own side knows it (FactionHQ.TryGetKnownPosition), the same for
    //   every teammate because the side shares one HQ. Until the unit is found, the position sent with the ping.
    //   When the unit is destroyed the designation is removed.
    internal static class PingPositions
    {
        private const float GroundOffset = 3f;
        private const int GroundTries = 5;

        private sealed class Entry
        {
            public uint UnitId;
            public double X, Z;
            public Unit Unit;
            public bool UnitFound;
            public double NextLookup;
            public float? GroundY;
            public int GroundFails;
            public double NextGroundTry;
        }

        private static readonly Dictionary<(ulong, uint), Entry> entries = new Dictionary<(ulong, uint), Entry>();
        private static int prunedRevision = -1;

        internal static void Clear() => entries.Clear();

        /// <summary>The ping's current position; y is only meaningful for <see cref="World"/>.</summary>
        internal static GlobalPosition Map(Ping ping)
        {
            if (Tracks(ping) && TryTargetPosition(ping, out GlobalPosition known)) return known;
            return new GlobalPosition((float)ping.X, 0, (float)ping.Z);
        }

        /// <summary>The ping in 3D: a tracked target where the side knows it, a ground ping just above the terrain.</summary>
        internal static GlobalPosition World(Ping ping)
        {
            if (Tracks(ping) && TryTargetPosition(ping, out GlobalPosition known)) return known;
            // A waypoint with a height sits there (the WP pane's GRD means the ground, below).
            if (ping.Kind == PingKind.Waypoint && ping.Altitude.HasValue) return new GlobalPosition((float)ping.X, (float)ping.Altitude.Value, (float)ping.Z);
            Entry e = EntryOf(ping);
            double now = PingService.Now;
            if (!e.GroundY.HasValue && now >= e.NextGroundTry)
            {
                var at = new GlobalPosition((float)ping.X, 0, (float)ping.Z);
                if (PathfindingAgent.RaycastTerrain(at, out RaycastHit hit)) e.GroundY = hit.point.ToGlobalPosition().y;
                else if (++e.GroundFails >= GroundTries) e.GroundY = 0;
                else e.NextGroundTry = now + 1;
            }
            return new GlobalPosition((float)ping.X, (e.GroundY ?? 0) + GroundOffset, (float)ping.Z);
        }

        /// <summary>
        /// The point a ping's range goes to (phase 15, the game's way): a unit ping's known position where the side knows
        /// it, a waypoint at its height, else the ping's point on the ground (no offset).
        /// </summary>
        internal static GlobalPosition RangePoint(Ping ping)
        {
            if (Tracks(ping) && TryTargetPosition(ping, out GlobalPosition known)) return known;
            if (ping.Kind == PingKind.Waypoint && ping.Altitude.HasValue) return new GlobalPosition((float)ping.X, (float)ping.Altitude.Value, (float)ping.Z);
            GlobalPosition at = World(ping);
            return new GlobalPosition(at.x, at.y - GroundOffset, at.z);
        }

        /// <summary>Drops the pings whose unit is destroyed, drawn or not.</summary>
        internal static void DropDestroyed()
        {
            foreach (Ping p in PingService.Book.Snapshot(PingService.Now))
                if (Tracks(p)) TryTargetPosition(p, out _);
        }

        /// <summary>Drops the cache of pings that are gone; cheap to call every frame.</summary>
        internal static void Prune()
        {
            if (prunedRevision == PingService.Book.Revision) return;
            prunedRevision = PingService.Book.Revision;
            var alive = new HashSet<(ulong, uint)>();
            foreach (Ping p in PingService.Book.Snapshot(PingService.Now)) alive.Add((p.Sender, p.Id));
            var dead = new List<(ulong, uint)>();
            foreach ((ulong, uint) key in entries.Keys)
            {
                if (!alive.Contains(key)) dead.Add(key);
            }
            foreach ((ulong, uint) key in dead) entries.Remove(key);
        }

        /// <summary>A target designation moves with its unit (the follow waypoint, which did too, is retired in 0.7.0).</summary>
        private static bool Tracks(Ping ping) => ping.Kind == PingKind.Target;

        private static bool TryTargetPosition(Ping ping, out GlobalPosition position)
        {
            position = default;
            Entry e = EntryOf(ping);
            double now = PingService.Now;
            if (!e.UnitFound && now >= e.NextLookup)
            {
                e.NextLookup = now + 1;
                if (UnitRegistry.TryGetUnit(new PersistentID { Id = ping.UnitId }, out Unit unit) && unit != null)
                {
                    e.Unit = unit;
                    e.UnitFound = true;
                }
            }
            if (!e.UnitFound) return false;
            if (e.Unit == null || e.Unit.disabled)
            {
                PingService.DropDestroyedTarget(ping);
                return false;
            }
            FactionHQ hq = GameContext.LocalHQ;
            return hq != null && hq.TryGetKnownPosition(e.Unit, out position);
        }

        /// <summary>
        /// A unit ping's unit on this client (phase 11: its definition gives the code and the NATO icons, its side the
        /// friend-or-foe look); looked up at most once a second until found, null while unknown.
        /// </summary>
        internal static Unit UnitOf(Ping ping)
        {
            if (ping == null || ping.Kind != PingKind.Target || ping.UnitId == 0) return null;
            Entry e = EntryOf(ping);
            double now = PingService.Now;
            if (!e.UnitFound && now >= e.NextLookup)
            {
                e.NextLookup = now + 1;
                if (UnitRegistry.TryGetUnit(new PersistentID { Id = ping.UnitId }, out Unit unit) && unit != null)
                {
                    e.Unit = unit;
                    e.UnitFound = true;
                }
            }
            return e.UnitFound && e.Unit != null ? e.Unit : null;
        }

        private static Entry EntryOf(Ping ping)
        {
            var key = (ping.Sender, ping.Id);
            // A ping that replaced an older one with the same id may mark something else.
            if (!entries.TryGetValue(key, out Entry e) || e.UnitId != ping.UnitId || e.X != ping.X || e.Z != ping.Z)
                entries[key] = e = new Entry { UnitId = ping.UnitId, X = ping.X, Z = ping.Z };
            return e;
        }
    }
}
