using System.Collections.Generic;
using System.Linq;

namespace NOPings.Core
{
    /// <summary>A pinged unit as LOCK PINGS sees it (phase 25).</summary>
    public struct LockCandidate
    {
        public uint UnitId;
        /// <summary>On another side than the player's (own-side and sideless units are never locked).</summary>
        public bool Enemy;
        public bool Alive;
        /// <summary>The game has a HUD marker or a map icon for it: the player's side knows the unit.</summary>
        public bool Known;
        /// <summary>The TGT tab's filters leave it out; the game's own target select and map click skip it too.</summary>
        public bool Filtered;
        /// <summary>Already in the target list; the game would add it a second time.</summary>
        public bool Locked;
        /// <summary>Pinged by the commander, not by a player (phase 28).</summary>
        public bool Commander;
        /// <summary>Metres from the player's aircraft.</summary>
        public double Distance;
    }

    /// <summary>
    /// LOCK PINGS (phase 25, Gerry 2026-12-23): which pinged units become targets, added to the ones already locked.
    /// Phase 28 (Seb, 2026-12-25): the players' pings first; the commander's only while no player ping has a target.
    /// </summary>
    public static class LockPings
    {
        /// <summary>The most targets the game sends for a weapon station (WeaponManager.TargetListChanged).</summary>
        public const int MaxTargets = 128;

        /// <summary>A target for this player, locked already or not.</summary>
        public static bool IsTarget(LockCandidate c) => c.UnitId != 0 && c.Enemy && c.Alive && c.Known && !c.Filtered;

        public static bool Lockable(LockCandidate c) => IsTarget(c) && !c.Locked;

        /// <summary>
        /// The units to lock in the order to add them, each once: the farthest first, since the game puts every new target
        /// at the top of its list, so the nearest ends up there. Over the game's limit the nearest ones are kept.
        /// </summary>
        public static List<uint> Order(IEnumerable<LockCandidate> candidates, int alreadyLocked)
        {
            int room = MaxTargets - alreadyLocked;
            if (candidates == null || room <= 0) return new List<uint>();
            List<LockCandidate> targets = candidates.Where(IsTarget).ToList();
            // A player's target counts even when it is locked already, so a second press does not add the commander's.
            if (targets.Any(c => !c.Commander)) targets.RemoveAll(c => c.Commander);
            List<uint> nearestFirst = targets.Where(Lockable).OrderBy(c => c.Distance).Select(c => c.UnitId).Distinct().Take(room).ToList();
            nearestFirst.Reverse();
            return nearestFirst;
        }
    }
}
