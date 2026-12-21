using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using HarmonyLib;
using UnityEngine;

namespace NOPings.Game
{
    // Outdated enemy contacts (0.3.4 as a red-to-yellow fade; 0.4.4 as one colour, Gerry and Seb 2026-12-20):
    // - "Current" is the game's own test: the viewer's FactionHQ.IsTargetPositionAccurate(unit, 20 m), true while
    //   TrackingInfo.Observed() (seen within 4 s) or while the last known position is still within 20 m of the unit.
    //   HUDUnitMarker.UpdateVisibility marks a HUD target outdated and MapToolTip drops speed and heading on exactly that
    //   test (0.35 IL). A parked SAM seen once stays red like everywhere else in the game (Seb's bug 4: "only display
    //   targets as faded without accurate position data, do not base it on time since spot").
    // - An outdated contact takes one colour at once, no fade: a light red between grey and red (Core.StaleFade.Outdated,
    //   half the theme's hostile red, half light grey). Seb's bug 3: the old yellow looked like the game's selected
    //   contact. UnitMapIcon.GetColor (0.35 IL) returns the theme's MapIconHostile for an unselected enemy; the postfix
    //   mixes that very colour, so it follows the theme.
    // - The game sets an icon's colour only on events, so the postfix on UpdateIcon (every map frame) repaints an icon
    //   once when it turns outdated or current again.
    // - Selected icons keep the game's selected colour. Switch: Display.StaleContacts ("Mark outdated enemies").
    // - Only units that can move are marked (0.3.5, Gerry: "vehicle depots can't move"): not buildings, scenery, observers
    //   or ground vehicles whose prefab says mobile = false (emplacements the game never drives); Core.StaleFade.Moves.
    // Phase 6: a wingman's aircraft takes the wingman colour (Core.WingmanColour) in the same postfix, unless selected;
    // WingmanUnits repaints the icons of aircraft that become or stop being a wingman's.
    internal static class StaleColours
    {
        private static readonly AccessTools.FieldRef<DynamicMap, Dictionary<Unit, UnitMapIcon>> iconLookup =
            AccessTools.FieldRefAccess<DynamicMap, Dictionary<Unit, UnitMapIcon>>("iconLookup");
        private static readonly AccessTools.FieldRef<UnitMapIcon, TrackingInfo> trackingInfo = AccessTools.FieldRefAccess<UnitMapIcon, TrackingInfo>("trackingInfo");
        private static readonly AccessTools.FieldRef<MapIcon, bool> isSelected = AccessTools.FieldRefAccess<MapIcon, bool>("isSelected");
        private static readonly Func<MapIcon, FactionHQ> getHQ = AccessTools.MethodDelegate<Func<MapIcon, FactionHQ>>(AccessTools.Method(typeof(MapIcon), "GetHQ"));
        private static readonly AccessTools.FieldRef<GroundVehicle, bool> vehicleMobile = AccessTools.FieldRefAccess<GroundVehicle, bool>("mobile");

        private sealed class Seen
        {
            public bool Current = true;
            public int Generation;
        }

        private static readonly ConditionalWeakTable<UnitMapIcon, Seen> seen = new ConditionalWeakTable<UnitMapIcon, Seen>();
        /// <summary>Changes with the switch, so every icon takes its colour again.</summary>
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

        /// <summary>True when the icon shows an outdated enemy contact the mod marks.</summary>
        private static bool Marked(UnitMapIcon icon)
        {
            if (!Plugin.StaleContacts.Value) return false;
            TrackingInfo info = trackingInfo(icon);
            if (info == null || IsCurrent(icon, info)) return false;
            FactionHQ hq = getHQ(icon);
            if (hq == null) return false;
            bool enemy = DynamicMap.GetFactionMode(hq, true) == FactionMode.Enemy;
            return Core.StaleFade.Applies(true, enemy, isSelected(icon), tracked: true, observed: false, moves: Moves(icon.unit));
        }

        /// <summary>Gerry (2026-12-20): a structure's known position never goes stale, so only units that can move are marked.</summary>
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
                    // Phase 16 (Seb): the unit's map icon in the ping colour like the HUD's, by the same order: the game's
                    // selected colour (a lock) > ping (with its fresh flash) > wingman > outdated > side.
                    Unit unit = __instance.unit;
                    bool selected = isSelected(__instance);
                    NOPings.Core.Ping ping = !selected ? PingLocks.PingOn(unit) : null;
                    bool wingman = Core.WingmanColour.Applies(WingmanUnits.Contains(unit), selected);
                    Core.HudTint tint = Core.HudColours.PickAt(false, selected, ping != null, PingService.FlashAge(ping), wingman, false);
                    if (tint == Core.HudTint.Ping)
                    {
                        FactionHQ local = GameContext.LocalHQ;
                        Color c = PingLocks.PingColour(local != null && unit != null && unit.NetworkHQ == local);
                        __result = new Color(c.r, c.g, c.b, __result.a);
                        return;
                    }
                    if (tint == Core.HudTint.Wingman)
                    {
                        Color w = WingmanUnits.Colour;
                        __result = new Color(w.r, w.g, w.b, __result.a);
                        return;
                    }
                    if (tint == Core.HudTint.GameLock || !Marked(__instance)) return;
                    // Phase 5: the "NO-Pings Map Icon Outdated" colour once set, else derived from the icon's own hostile colour.
                    string own = Core.PingColours.Current.OutdatedOverride;
                    if (own != null)
                    {
                        Color o = ColourStore.ToColor(own);
                        __result = new Color(o.r, o.g, o.b, __result.a);
                        return;
                    }
                    (double r, double g, double b) = Core.StaleFade.Outdated((__result.r, __result.g, __result.b));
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
                    if (s.Generation == generation && s.Current == current) return;
                    // Turned outdated or current again (or the switch changed): the game's colour, mixed or not, once.
                    s.Generation = generation;
                    s.Current = current;
                    __instance.UpdateColor();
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
            Plugin.Log.LogWarning("Outdated contacts: colouring failed, colours left as the game has them: " + e.Message);
        }

        /// <summary>
        /// The outdated colour as the map and the TGT rows show it (phase 14: the HUD too): the "NO-Pings Map Icon Outdated"
        /// colour once set, else the theme's Map Icon Hostile mixed half with light grey.
        /// </summary>
        internal static Color OutdatedColour()
        {
            string own = Core.PingColours.Current.OutdatedOverride;
            if (own != null) return ColourStore.ToColor(own);
            Color hostile = GameLook.HostileIcon;
            (double r, double g, double b) = Core.StaleFade.Outdated((hostile.r, hostile.g, hostile.b));
            return new Color((float)r, (float)g, (float)b, 1f);
        }

        /// <summary>These units' icons take their colour again (they became, or stopped being, a wingman's).</summary>
        internal static void RepaintUnits(IEnumerable<Unit> units)
        {
            DynamicMap map = DynamicMap.i;
            if (map == null) return;
            try
            {
                Dictionary<Unit, UnitMapIcon> icons = iconLookup(map);
                if (icons == null) return;
                foreach (Unit u in units)
                    if (u != null && icons.TryGetValue(u, out UnitMapIcon icon) && icon != null) icon.UpdateColor();
            }
            catch (Exception e)
            {
                Plugin.Debug("wingman repaint failed: " + e.Message);
            }
        }

        /// <summary>The switch changed: every unit icon takes its colour again.</summary>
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
