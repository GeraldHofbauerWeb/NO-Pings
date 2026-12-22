using System.Collections.Generic;
using HarmonyLib;
using NOPings.Core;
using UnityEngine;

namespace NOPings.Game
{
    // What is under the cursor on the maximized map, close to the way the game's own map click decides it.
    // DynamicMap.SelectFromMap (0.35 IL): of all unit icons (private iconLookup) it takes the nearest whose screen
    // position is within 100 px of the mouse (squared distance below 10000) and whose image is a raycast target, and
    // clicks it if its GameObject is active. The raycast condition is the game's way of not clicking an icon twice:
    // MapIcon.SelectIcon turns it off for a selected icon (DeselectIcon on again), and HighlightIcon too, which
    // UpdateColor calls for the local player's own aircraft. A ping must hit those (Seb's bug, 0.10.0: a locked target
    // could not be pinged, the ping went to its neighbour, and the own aircraft never gave its ground ping), so the
    // ping pick counts every active icon with an image and a living unit (Core.MapPickRules). The game also skips units
    // the target tab filters out (TargetListSelector.CheckExclusions); a ping does not, the tab's filters are about
    // selecting, not pinging.
    // Classify sorts the picked unit by the local player's side (own aircraft, enemy, friendly player, friendly AI,
    // ground); the cockpit pick uses it too.
    internal static class HoverPick
    {
        private const float PickRadiusSquared = 10000f;

        private static readonly AccessTools.FieldRef<DynamicMap, Dictionary<Unit, UnitMapIcon>> iconLookup =
            AccessTools.FieldRefAccess<DynamicMap, Dictionary<Unit, UnitMapIcon>>("iconLookup");

        /// <param name="unit">The unit under the cursor, if any.</param>
        /// <param name="ground">The map position under the cursor (y is 0).</param>
        internal static HoverTarget Pick(DynamicMap map, out Unit unit, out GlobalPosition ground)
        {
            unit = null;
            if (!map.TryGetCursorCoordinates(out ground)) return HoverTarget.Nothing;
            FactionHQ localHq = GameContext.LocalHQ;
            if (localHq == null) return HoverTarget.Nothing;
            unit = NearestUnit(map);
            HoverTarget hover = Classify(unit, localHq);
            if (hover == HoverTarget.Ground) unit = null;
            return hover;
        }

        /// <summary>
        /// What a unit is to the local player, for <see cref="PingRules.KindFor"/>: his own aircraft, an enemy, a friendly
        /// player (an aircraft with a player), friendly AI; no unit or a unit without a side counts as ground. Shared by
        /// the map pick and the cockpit pick.
        /// </summary>
        internal static HoverTarget Classify(Unit unit, FactionHQ localHq)
        {
            if (unit == null || localHq == null) return HoverTarget.Ground;
            if (unit == GameContext.LocalAircraft) return HoverTarget.Self;
            FactionHQ hq = unit.NetworkHQ;
            if (hq == null) return HoverTarget.Ground;
            if (hq != localHq) return HoverTarget.EnemyUnit;
            return unit is Aircraft aircraft && aircraft.Player != null ? HoverTarget.FriendlyPlayer : HoverTarget.FriendlyAiUnit;
        }

        private static Unit NearestUnit(DynamicMap map)
        {
            Dictionary<Unit, UnitMapIcon> icons = iconLookup(map);
            if (icons == null) return null;
            Vector3 mouse = Input.mousePosition;
            // Phase 21 (Seb, 2026-12-21): like the game's map lock, which skips an icon already selected, a press prefers
            // the nearest unit WITHOUT an active ping; when every unit in range has one, the nearest of them (the press
            // refreshes it or takes it over). Locked units still count (decision 104).
            HashSet<uint> pinged = PingService.Book.PingedUnits(PingService.Now);
            // Phase 24 (Seb): a commander target counts as taken too.
            pinged.UnionWith(PingService.Book.CommanderUnits(PingService.Now));
            var units = new List<Unit>();
            var candidates = new List<(double, bool)>();
            foreach (UnitMapIcon icon in icons.Values)
            {
                if (icon == null) continue;
                Unit u = icon.unit;
                if (u == null || !MapPickRules.Pickable(icon.gameObject.activeSelf, icon.iconImage != null, u.disabled)) continue;
                Vector3 p = icon.transform.position;
                float dx = p.x - mouse.x, dy = p.y - mouse.y;
                float d = dx * dx + dy * dy;
                if (d >= PickRadiusSquared) continue;
                units.Add(u);
                candidates.Add((d, pinged.Contains(u.persistentID.Id)));
            }
            int chosen = MapPickRules.Choose(candidates, PickRadiusSquared);
            return chosen >= 0 ? units[chosen] : null;
        }
    }
}
