using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using NuclearOption.PhysicalHUD;
using UnityEngine;

namespace NOPings.Game
{
    // A wingman's aircraft in the wingman colour on the HUD (phase 6, 4b; 0.35 IL):
    // - Legacy HUD: HUDUnitMarker.SetFactionColor writes the side's theme colour into its private `color` (from the
    //   constructor through SetNew, on a theme change and a faction change); UpdateColor puts it on the image, or the
    //   theme's HudUnitSelected while selected, at half alpha while outdated. The postfix sets `color` to the wingman
    //   colour, so the game's own UpdateColor applies it and a selected marker keeps the game's colour. A change of the
    //   wingman list calls SetFactionColor and UpdateColor again for the markers concerned (CombatHUD.markerLookup).
    // - Physical HUD: PhysicalHUDMarkerManager.SetupMarkerForUnit builds each unit's MarkerInput every frame, with a
    //   per-marker colour (the selected colour, else the side's, linear, half alpha when not observed) that the
    //   FindMarkersJob copies into the GPU buffer (mixing in the warning colour while flashing). The postfix gives a
    //   wingman's unselected marker the wingman colour, linear, with the game's alpha.
    internal static class WingmanHud
    {
        private static readonly AccessTools.FieldRef<HUDUnitMarker, Color> markerColour = AccessTools.FieldRefAccess<HUDUnitMarker, Color>("color");
        private static readonly AccessTools.FieldRef<CombatHUD, Dictionary<Unit, HUDUnitMarker>> markerLookup =
            AccessTools.FieldRefAccess<CombatHUD, Dictionary<Unit, HUDUnitMarker>>("markerLookup");
        private static readonly MethodInfo setFactionColor = AccessTools.Method(typeof(HUDUnitMarker), "SetFactionColor");
        private static readonly MethodInfo updateColor = AccessTools.Method(typeof(HUDUnitMarker), "UpdateColor");
        private static bool warned;

        [HarmonyPatch(typeof(HUDUnitMarker), "SetFactionColor")]
        internal static class LegacyMarker
        {
            private static void Postfix(HUDUnitMarker __instance)
            {
                try
                {
                    if (!WingmanUnits.Contains(__instance.unit)) return;
                    Color w = WingmanUnits.Colour;
                    Color game = markerColour(__instance);
                    markerColour(__instance) = new Color(w.r, w.g, w.b, game.a);
                }
                catch (Exception e)
                {
                    Warn(e);
                }
            }
        }

        [HarmonyPatch(typeof(PhysicalHUDMarkerManager), "SetupMarkerForUnit")]
        internal static class PhysicalMarker
        {
            private static void Postfix(Unit unit, FactionMode mode, ref PhysicalHUDMarkerManager.MarkerInput __result)
            {
                try
                {
                    if (__result.isSelected == 0 && WingmanUnits.Contains(unit))
                    {
                        Color w = WingmanUnits.Colour.linear;
                        __result.color = new Vector4(w.r, w.g, w.b, __result.color.w);
                    }
                    // Phase 12: a pinged unit in the lock look (the player's own lock wins).
                    PingLocks.Physical(unit, mode, ref __result);
                }
                catch (Exception e)
                {
                    Warn(e);
                }
            }
        }

        /// <summary>The legacy HUD markers of these units take their colour again; the physical HUD does every frame.</summary>
        internal static void Repaint(IEnumerable<Unit> units)
        {
            try
            {
                CombatHUD hud = CombatHUD.i;
                Dictionary<Unit, HUDUnitMarker> markers = hud != null ? markerLookup(hud) : null;
                if (markers == null || setFactionColor == null || updateColor == null) return;
                foreach (Unit u in units)
                {
                    if (u == null || !markers.TryGetValue(u, out HUDUnitMarker m) || m == null) continue;
                    setFactionColor.Invoke(m, null);
                    updateColor.Invoke(m, null);
                }
            }
            catch (Exception e)
            {
                Warn(e);
            }
        }

        private static void Warn(Exception e)
        {
            if (warned) return;
            warned = true;
            Plugin.Log.LogWarning("Wingman colour on the HUD failed, left as the game has it: " + e.Message);
        }
    }
}
