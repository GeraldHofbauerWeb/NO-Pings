using System.Collections.Generic;
using HarmonyLib;
using NOPings.Core;
using UnityEngine;

namespace NOPings.Game
{
    // What is under the cursor on the maximized map, the way the game's own map click decides it.
    // DynamicMap.SelectFromMap (0.35 IL): of all unit icons (private iconLookup) it takes the nearest whose screen
    // position is within 100 px of the mouse (squared distance below 10000) and whose image is a raycast target, and
    // clicks it if its GameObject is active. The game also skips units the target tab filters out
    // (TargetListSelector.CheckExclusions); a ping does not, the tab's filters are about selecting, not pinging.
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
            if (unit == null) return HoverTarget.Ground;
            if (unit == GameContext.LocalAircraft) return HoverTarget.Self;
            FactionMode mode = DynamicMap.GetFactionMode(unit.NetworkHQ);
            if (mode == FactionMode.Enemy) return HoverTarget.EnemyUnit;
            if (mode == FactionMode.Friendly)
                return unit is Aircraft aircraft && aircraft.Player != null ? HoverTarget.FriendlyPlayer : HoverTarget.FriendlyAiUnit;
            // A neutral unit (no side): mark the ground there.
            unit = null;
            return HoverTarget.Ground;
        }

        private static Unit NearestUnit(DynamicMap map)
        {
            Dictionary<Unit, UnitMapIcon> icons = iconLookup(map);
            if (icons == null) return null;
            Vector3 mouse = Input.mousePosition;
            float best = PickRadiusSquared;
            Unit nearest = null;
            foreach (UnitMapIcon icon in icons.Values)
            {
                if (icon == null || !icon.gameObject.activeSelf || icon.iconImage == null || !icon.iconImage.raycastTarget) continue;
                Unit u = icon.unit;
                if (u == null || u.disabled) continue;
                Vector3 p = icon.transform.position;
                float dx = p.x - mouse.x, dy = p.y - mouse.y;
                float d = dx * dx + dy * dy;
                if (d >= best) continue;
                best = d;
                nearest = u;
            }
            return nearest;
        }
    }
}
