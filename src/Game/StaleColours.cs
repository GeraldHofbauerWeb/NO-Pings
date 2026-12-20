using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using HarmonyLib;
using UnityEngine;

namespace NOPings.Game
{
    // Phase 3, stale contacts (Gerry 2026-12-20): an enemy map icon whose contact is no longer observed
    // (TrackingInfo.Observed() false, more than 4 s unseen in 0.35) takes its faction's own colour, the one the game's
    // spectator view uses (Faction.color: Boscali violet #A76BFF, Primeva orange #FFB800), so it reads as "last known
    // position". UnitMapIcon.GetColor (0.35 IL) picks MapIconHostile for FactionMode.Enemy; the postfix swaps it for
    // stale contacts. The game sets an icon's colour only on events (select, faction change, theme), so a postfix on
    // UpdateIcon, which runs every map frame, repaints an icon when its observed state flips. Switch: Display.StaleContacts.
    internal static class StaleColours
    {
        private static readonly AccessTools.FieldRef<UnitMapIcon, TrackingInfo> trackingInfo = AccessTools.FieldRefAccess<UnitMapIcon, TrackingInfo>("trackingInfo");
        private static readonly AccessTools.FieldRef<MapIcon, bool> isSelected = AccessTools.FieldRefAccess<MapIcon, bool>("isSelected");
        private static readonly Func<MapIcon, FactionHQ> getHQ = AccessTools.MethodDelegate<Func<MapIcon, FactionHQ>>(AccessTools.Method(typeof(MapIcon), "GetHQ"));

        private sealed class Seen
        {
            public bool Observed = true;
        }

        private static readonly ConditionalWeakTable<UnitMapIcon, Seen> seen = new ConditionalWeakTable<UnitMapIcon, Seen>();
        private static bool warned;

        private static bool Stale(UnitMapIcon icon, out FactionHQ hq)
        {
            hq = null;
            if (!Plugin.StaleContacts.Value) return false;
            TrackingInfo info = trackingInfo(icon);
            if (info == null) return false;
            hq = getHQ(icon);
            if (hq == null || hq.faction == null) return false;
            bool enemy = DynamicMap.GetFactionMode(hq, true) == FactionMode.Enemy;
            return Core.StaleContacts.UseFactionColour(true, enemy, isSelected(icon), tracked: true, observed: info.Observed());
        }

        [HarmonyPatch(typeof(UnitMapIcon), "GetColor")]
        internal static class GetColorPatch
        {
            private static void Postfix(UnitMapIcon __instance, ref Color __result)
            {
                try
                {
                    if (!Stale(__instance, out FactionHQ hq)) return;
                    __result = hq.faction.color;
                }
                catch (Exception e)
                {
                    if (warned) return;
                    warned = true;
                    Plugin.Log.LogWarning("Stale contacts: colour lookup failed, left as the game has it: " + e.Message);
                }
            }
        }

        [HarmonyPatch(typeof(UnitMapIcon), nameof(UnitMapIcon.UpdateIcon))]
        internal static class UpdateIconPatch
        {
            private static void Postfix(UnitMapIcon __instance)
            {
                try
                {
                    TrackingInfo info = trackingInfo(__instance);
                    if (info == null) return;
                    bool observed = info.Observed();
                    Seen s = seen.GetOrCreateValue(__instance);
                    if (s.Observed == observed) return;
                    s.Observed = observed;
                    if (__instance.unit != null) __instance.UpdateColor();
                }
                catch (Exception e)
                {
                    if (warned) return;
                    warned = true;
                    Plugin.Log.LogWarning("Stale contacts: repaint failed, left as the game has it: " + e.Message);
                }
            }
        }

        /// <summary>The switch changed: every unit icon takes its colour again.</summary>
        internal static void RepaintAll()
        {
            DynamicMap map = DynamicMap.i;
            if (map == null) return;
            try
            {
                List<MapIcon> icons = map.mapIcons;
                if (icons == null) return;
                foreach (MapIcon icon in icons)
                    if (icon is UnitMapIcon u && u != null && u.unit != null) u.UpdateColor();
            }
            catch (Exception e)
            {
                Plugin.Debug("stale contacts repaint failed: " + e.Message);
            }
        }
    }
}
