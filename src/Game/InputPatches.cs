using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using NOPings.Core;
using UnityEngine;

namespace NOPings.Game
{
    // While a NO-Pings binding owns a press, the game's own reaction to the same input must not fire. From the 0.35 IL:
    // - "Select" on the map: DynamicMap.MapControls -> SelectFromMap -> MapIcon.ClickIcon(Controller); a left click on
    //   an icon: MapIcon.OnPointerClick -> ClickIcon(Mouse). The overrides UnitMapIcon.ClickIcon and
    //   AirbaseMapIcon.ClickIcon are the only targets, so the prefixes sit there and MapControls stays untouched.
    // - "Select" in the cockpit: CombatHUD.LateUpdate -> TargetSelect(true) on a timed press (map closed),
    //   TargetSelect(false) on release, also with the map open. Skipping TargetSelect covers both, so Alt+Select in the
    //   cockpit pings without also selecting the target (Gerry, 2026-12-20).
    // - "Cancel": ExtraUiInput.Update -> on release CombatHUD.DeselectLast and TargetCam.CancelTarget, on a timed press
    //   CombatHUD.DeselectAll(true), DynamicMap.DeselectAllIcons and TargetCam.CancelTarget. These methods have other
    //   callers (aircraft removal, the target tab, spectator switch), so they are skipped only while
    //   ExtraUiInput.Update runs. ExtraUiInput reacts to Cancel in the cockpit and on the map alike, and so does this.
    // - The right click on the map: DynamicMap.MapControls reads Input.GetMouseButtonDown(1) and, with friendly units
    //   selected, gives them move orders (DynamicMap.waypoints, UnitCommand.SetDestination). Its only call of
    //   GetMouseButtonDown is swapped for MapButtonDown, which says "not pressed" for the right button while the Ping
    //   modifier is held or a NO-Pings binding owns the press (Mod + right click places a waypoint, Gerry 2026-12-20).
    internal static class InputPatches
    {
        /// <summary>True while ExtraUiInput.Update runs.</summary>
        internal static bool InExtraUiInput;

        private static bool SkipCancel() => InExtraUiInput && PingInput.OwnsAction("Cancel");

        [HarmonyPatch(typeof(ExtraUiInput), "Update")]
        internal static class ExtraUiInputScope
        {
            private static void Prefix() => InExtraUiInput = true;

            // A finalizer runs even when the original throws, so the flag never sticks.
            private static void Finalizer() => InExtraUiInput = false;
        }

        [HarmonyPatch(typeof(CombatHUD), nameof(CombatHUD.DeselectLast))]
        internal static class DeselectLastPatch
        {
            private static bool Prefix()
            {
                if (!SkipCancel()) return true;
                Plugin.Debug("game's DeselectLast skipped (NO-Pings owns Cancel)");
                return false;
            }
        }

        [HarmonyPatch(typeof(CombatHUD), nameof(CombatHUD.DeselectAll), typeof(bool))]
        internal static class DeselectAllPatch
        {
            private static bool Prefix()
            {
                if (!SkipCancel()) return true;
                Plugin.Debug("game's DeselectAll skipped (NO-Pings owns Cancel)");
                return false;
            }
        }

        [HarmonyPatch(typeof(DynamicMap), nameof(DynamicMap.DeselectAllIcons))]
        internal static class DeselectAllIconsPatch
        {
            private static bool Prefix() => !SkipCancel();
        }

        [HarmonyPatch(typeof(TargetCam), nameof(TargetCam.CancelTarget))]
        internal static class CancelTargetPatch
        {
            private static bool Prefix() => !SkipCancel();
        }

        [HarmonyPatch(typeof(CombatHUD), "TargetSelect")]
        internal static class TargetSelectPatch
        {
            private static bool Prefix() => !PingInput.OwnsAction("Select");
        }

        private static bool SkipClick(MapIcon.ClickSource source)
        {
            bool skip = PingInput.OwnsAction("Select") ||
                        (source == MapIcon.ClickSource.Mouse && (PingInput.OwnsMouse(0) || PingInput.OwnsAction(ClickActions.MapPing)));
            if (skip) Plugin.Debug("game's map click skipped (" + source + ", NO-Pings owns it)");
            return skip;
        }

        [HarmonyPatch(typeof(UnitMapIcon), nameof(UnitMapIcon.ClickIcon))]
        internal static class UnitClickPatch
        {
            private static bool Prefix(MapIcon.ClickSource clickSource) => !SkipClick(clickSource);
        }

        [HarmonyPatch(typeof(AirbaseMapIcon), nameof(AirbaseMapIcon.ClickIcon))]
        internal static class AirbaseClickPatch
        {
            private static bool Prefix(MapIcon.ClickSource clickSource) => !SkipClick(clickSource);
        }

        /// <summary>Input.GetMouseButtonDown for DynamicMap.MapControls: the right button counts as not pressed while the
        /// mod takes it (Ping modifier held, or a waypoint binding owns the press).</summary>
        public static bool MapButtonDown(int button)
        {
            bool down = Input.GetMouseButtonDown(button);
            if (!down || button != 1) return down;
            bool mod = (PingInput.HeldModifiers() & Modifiers.Mod) != 0;
            if (!mod && !PingInput.OwnsMouse(1) && !PingInput.OwnsAction(ClickActions.Waypoint)) return true;
            Plugin.Debug("game's map right click skipped (NO-Pings: Ping modifier held)");
            return false;
        }

        [HarmonyPatch(typeof(DynamicMap), "MapControls")]
        internal static class MapControlsPatch
        {
            private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
            {
                MethodInfo original = AccessTools.Method(typeof(Input), nameof(Input.GetMouseButtonDown), new[] { typeof(int) });
                MethodInfo replacement = AccessTools.Method(typeof(InputPatches), nameof(MapButtonDown));
                int swapped = 0;
                foreach (CodeInstruction ins in instructions)
                {
                    if (ins.Calls(original))
                    {
                        ins.opcode = OpCodes.Call;
                        ins.operand = replacement;
                        swapped++;
                    }
                    yield return ins;
                }
                if (swapped != 1) Plugin.Log.LogWarning("Map right click: expected one Input.GetMouseButtonDown in DynamicMap.MapControls, swapped " + swapped +
                                                        " (game update?); Mod + right click may also move selected units.");
            }
        }
    }
}
