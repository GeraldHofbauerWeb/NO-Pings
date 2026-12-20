using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using HarmonyLib;
using UnityEngine;

namespace NOPings.Game
{
    // Stale contacts fade (0.3.4, Gerry 2026-12-20, replacing the faction colours of 0.3.0, which read like the ping
    // yellow): an enemy map icon whose contact is no longer observed fades from the game's hostile red through orange to
    // a warm yellow (#FFD23F) over Display.StaleFadeSeconds (1 min by default), so red = seen, orange = recently lost,
    // yellow = long lost.
    // - UnitMapIcon.GetColor (0.35 IL) returns the theme's MapIconHostile for an unselected enemy; the postfix blends that
    //   very colour toward the yellow (Core.StaleFade, HSV), so the start is whatever red the theme has.
    // - "Current" is the game's own test (0.4.4, Gerry: "the Boltstrike is not stale, use the game's info"): the viewer's
    //   FactionHQ.IsTargetPositionAccurate(unit, 20 m), true while TrackingInfo.Observed() (seen within 4 s) or while the
    //   last known position is still within 20 m of the unit. HUDUnitMarker.UpdateVisibility marks a HUD target outdated
    //   and MapToolTip drops speed and heading on exactly that test (0.35 IL), so a parked SAM that was seen once stays red
    //   like everywhere else in the game, and only a contact that moved away from where it was seen fades.
    // - The fade counts from the moment the contact turned outdated (Core.StaleFade.FadeStart); an icon that is already
    //   outdated the first time the mod checks it counts from the end of its last sighting.
    // - The game sets an icon's colour only on events, so the postfix on UpdateIcon (every map frame) repaints an icon at
    //   once when its observed state flips, and every 0.5 s while it fades, until it is fully yellow.
    // - Selected icons keep the game's selected colour. Switch: Display.StaleContacts ("Fade unseen enemies").
    // - Only units that can move fade (0.3.5, Gerry: "vehicle depots can't move"): not buildings, scenery, observers or
    //   ground vehicles whose prefab says mobile = false (emplacements the game never drives); Core.StaleFade.Moves.
    internal static class StaleColours
    {
        private const float RepaintEvery = 0.5f;

        private static readonly AccessTools.FieldRef<UnitMapIcon, TrackingInfo> trackingInfo = AccessTools.FieldRefAccess<UnitMapIcon, TrackingInfo>("trackingInfo");
        private static readonly AccessTools.FieldRef<MapIcon, bool> isSelected = AccessTools.FieldRefAccess<MapIcon, bool>("isSelected");
        private static readonly Func<MapIcon, FactionHQ> getHQ = AccessTools.MethodDelegate<Func<MapIcon, FactionHQ>>(AccessTools.Method(typeof(MapIcon), "GetHQ"));
        private static readonly AccessTools.FieldRef<GroundVehicle, bool> vehicleMobile = AccessTools.FieldRefAccess<GroundVehicle, bool>("mobile");

        private sealed class Seen
        {
            public bool Current = true;
            public bool Checked;
            /// <summary>Game time (timeSinceLevelLoad) the fade counts from, or NaN while current or never checked.</summary>
            public double FadeStart = double.NaN;
            public float NextRepaint;
            public bool Full;
            public int Generation;
        }

        private static readonly ConditionalWeakTable<UnitMapIcon, Seen> seen = new ConditionalWeakTable<UnitMapIcon, Seen>();
        /// <summary>Changes with the switch or the duration, so every fade is worked out again.</summary>
        private static int generation;
        private static bool warned;

        /// <summary>
        /// The game's own view of the contact: current while observed or while its known position is within 20 m of the
        /// unit (FactionHQ.IsTargetPositionAccurate, from the map's side). Without the map's HQ, only Observed counts.
        /// </summary>
        private static bool IsCurrent(UnitMapIcon icon, TrackingInfo info)
        {
            if (info.Observed()) return true;
            FactionHQ viewer = DynamicMap.i != null ? DynamicMap.i.HQ : null;
            if (viewer == null || icon.unit == null) return false;
            return viewer.IsTargetPositionAccurate(icon.unit, Core.StaleFade.OutdatedMetres);
        }

        /// <summary>The fade progress (0..1) of an icon that fades, or -1.</summary>
        private static double FadeOf(UnitMapIcon icon)
        {
            if (!Plugin.StaleContacts.Value) return -1;
            TrackingInfo info = trackingInfo(icon);
            if (info == null) return -1;
            if (IsCurrent(icon, info)) return -1;
            FactionHQ hq = getHQ(icon);
            if (hq == null) return -1;
            bool enemy = DynamicMap.GetFactionMode(hq, true) == FactionMode.Enemy;
            if (!Core.StaleFade.Applies(true, enemy, isSelected(icon), tracked: true, observed: false, moves: Moves(icon.unit))) return -1;
            double now = Time.timeSinceLevelLoad;
            double start = seen.TryGetValue(icon, out Seen s) && !double.IsNaN(s.FadeStart)
                ? s.FadeStart
                : Core.StaleFade.FadeStart(firstLook: true, now, info.lastSpottedTime);
            return Core.StaleFade.ProgressFrom(start, now, Plugin.StaleFadeSeconds.Value);
        }

        /// <summary>Gerry (2026-12-20): a structure's known position never goes stale, so only units that can move fade.</summary>
        private static bool Moves(Unit unit)
        {
            switch (unit)
            {
                case null: return false;
                case Aircraft _: return Core.StaleFade.Moves(Core.UnitKind.Aircraft);
                case GroundVehicle v: return Core.StaleFade.Moves(Core.UnitKind.GroundVehicle, vehicleMobile(v));
                case Ship _: return Core.StaleFade.Moves(Core.UnitKind.Ship);
                case Missile _: return Core.StaleFade.Moves(Core.UnitKind.Missile);
                case PilotDismounted _: return Core.StaleFade.Moves(Core.UnitKind.Pilot);
                case Container _: return Core.StaleFade.Moves(Core.UnitKind.Container);
                case Building _: return Core.StaleFade.Moves(Core.UnitKind.Building);
                case Scenery _: return Core.StaleFade.Moves(Core.UnitKind.Scenery);
                case Observer _: return Core.StaleFade.Moves(Core.UnitKind.Observer);
                default: return Core.StaleFade.Moves(Core.UnitKind.Other);
            }
        }

        [HarmonyPatch(typeof(UnitMapIcon), "GetColor")]
        internal static class GetColorPatch
        {
            private static void Postfix(UnitMapIcon __instance, ref Color __result)
            {
                try
                {
                    double t = FadeOf(__instance);
                    if (t < 0) return;
                    (double r, double g, double b) = Core.StaleFade.Colour((__result.r, __result.g, __result.b), Core.StaleFade.LongLost, t);
                    __result = new Color((float)r, (float)g, (float)b, __result.a);
                }
                catch (Exception e)
                {
                    Warn(e);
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
                    if (info == null || __instance.unit == null) return;
                    bool current = IsCurrent(__instance, info);
                    Seen s = seen.GetOrCreateValue(__instance);
                    float now = Time.unscaledTime;
                    if (s.Generation != generation)
                    {
                        s.Generation = generation;
                        s.Full = false;
                    }
                    bool firstLook = !s.Checked;
                    s.Checked = true;
                    if (s.Current != current)
                    {
                        // Current again: back to the game's red at once; outdated: the fade starts.
                        s.Current = current;
                        s.FadeStart = current ? double.NaN : Core.StaleFade.FadeStart(firstLook, Time.timeSinceLevelLoad, info.lastSpottedTime);
                        s.Full = false;
                        s.NextRepaint = now + RepaintEvery;
                        __instance.UpdateColor();
                        return;
                    }
                    if (current || s.Full || !Plugin.StaleContacts.Value || now < s.NextRepaint) return;
                    s.NextRepaint = now + RepaintEvery;
                    double t = FadeOf(__instance);
                    if (t < 0) return;
                    __instance.UpdateColor();
                    if (t >= 1) s.Full = true;
                }
                catch (Exception e)
                {
                    Warn(e);
                }
            }
        }

        private static void Warn(Exception e)
        {
            if (warned) return;
            warned = true;
            Plugin.Log.LogWarning("Stale contacts: fade failed, colours left as the game has them: " + e.Message);
        }

        /// <summary>The switch or the duration changed: every unit icon takes its colour again.</summary>
        internal static void RepaintAll()
        {
            generation++;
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
