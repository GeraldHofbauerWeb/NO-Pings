using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using NOPings.Core;
using NuclearOption.PhysicalHUD;
using UnityEngine;

namespace NOPings.Game
{
    // What a ping in the cockpit marks: what the game's own Target Select would pick (Gerry, 2026-12-20).
    // CombatHUD.TargetSelect(bool) (private, 0.35 IL) gathers candidates within 100 px (FastMath.InRange) of the target
    // designator's screen position (targetDesignator.transform.position, compared with screen pixels):
    // - legacy HUD (drawUnitMarkers): the HUD unit markers (CombatHUD.markers) whose image is enabled;
    // - physical HUD: PhysicalHUDMarkerManager.i.ActiveMarkers, by persistentId through UnitRegistry.TryGetUnit;
    // - neither found any: the side's tracking database, each contact projected with WorldToScreenPoint (in front only).
    // It sorts them by CombatHUD.AssessUnitPriority (screen and world distance, weapon opportunity and threat) and takes
    // the best. The mod does the same and calls the game's AssessUnitPriority itself; it leaves out what is only about
    // selecting (the target tab's exclusions, already selected targets) and never takes the own aircraft.
    // Only a unit within 2 % of the screen height of the aim point counts for a ping, not the game's 100 px (0.4.4, Seb's
    // bug 2): a ping beside a spotted unit marks the ground there (CockpitPickRules.PingSnapRadius).
    // Without a candidate it pings the ground where the view ray through the designator meets the terrain (the game's
    // terrain mask, PhysicsLayers.StaticsMask) or the sea, at most 40 km away.
    // In physical HUD mode the game disables the designator's image (HUDModeManager.ApplyModeState) but keeps moving it,
    // and TargetSelect still uses its position; so the screen centre stands in only when the designator is missing,
    // inactive or off screen.
    internal static class CockpitPick
    {
        private static readonly AccessTools.FieldRef<CombatHUD, bool> drawUnitMarkers = AccessTools.FieldRefAccess<CombatHUD, bool>("_drawUnitMarkers");
        private static readonly AccessTools.FieldRef<CombatHUD, List<HUDUnitMarker>> markers = AccessTools.FieldRefAccess<CombatHUD, List<HUDUnitMarker>>("markers");
        private static readonly Func<CombatHUD, Unit, Vector3, Vector2, float> assessUnitPriority = MakePriority();

        // PhysicalHUDMarkerManager.ActiveMarkers is a Unity.Collections NativeList the mod does not compile against:
        // read through reflection (get_Length, get_Item return by value).
        private static MethodInfo activeMarkersGetter;
        private static bool physicalReflectionFailed;

        private static readonly List<PickCandidate<Unit>> candidates = new List<PickCandidate<Unit>>();
        private static readonly HashSet<Unit> seen = new HashSet<Unit>();

        /// <param name="unit">The picked unit, if any.</param>
        /// <param name="ground">For a ground ping: the point to mark.</param>
        internal static HoverTarget Pick(out Unit unit, out GlobalPosition ground, out string how)
        {
            unit = null;
            ground = default;
            how = null;
            CombatHUD hud = CombatHUD.i;
            Aircraft own = hud != null ? hud.aircraft : null;
            Camera cam = CameraStateManager.i != null ? CameraStateManager.i.mainCamera : Camera.main;
            FactionHQ localHq = GameContext.LocalHQ;
            if (hud == null || own == null || cam == null || localHq == null)
            {
                how = "no HUD, aircraft, camera or side";
                return HoverTarget.Nothing;
            }
            Vector3 designator = DesignatorPoint(hud, out bool centre);
            how = centre ? "screen centre" : "designator";

            Gather(hud, own, cam, localHq, designator, out string source);
            if (CockpitPickRules.TryBest(candidates, designator.x, designator.y, out Unit best, CockpitPickRules.PingSnapRadius(Screen.height)))
            {
                unit = best;
                how += ", " + source + ", " + candidates.Count + " candidate(s)";
                HoverTarget hover = HoverPick.Classify(best, localHq);
                if (hover == HoverTarget.FriendlyAiUnit || hover == HoverTarget.Ground)
                {
                    // Friendly AI or a unit without a side: the ground at the unit.
                    ground = best.GlobalPosition();
                    return hover;
                }
                return hover;
            }

            return GroundInView(cam, designator, out ground, ref how) ? HoverTarget.Ground : HoverTarget.Nothing;
        }

        /// <summary>Phase 26: the ground the pick would mark without looking for units; false without any in range.</summary>
        internal static bool PickGround(out GlobalPosition ground, out string how)
        {
            ground = default;
            CombatHUD hud = CombatHUD.i;
            Camera cam = CameraStateManager.i != null ? CameraStateManager.i.mainCamera : Camera.main;
            if (hud == null || cam == null)
            {
                how = "no HUD or camera";
                return false;
            }
            Vector3 designator = DesignatorPoint(hud, out bool centre);
            how = centre ? "screen centre" : "designator";
            return GroundInView(cam, designator, out ground, ref how);
        }

        private static bool GroundInView(Camera cam, Vector3 designator, out GlobalPosition ground, ref string how)
        {
            ground = default;
            Ray ray = cam.ScreenPointToRay(designator);
            double? hit = Physics.Raycast(ray, out RaycastHit terrain, (float)CockpitPickRules.MaxGroundRange, PhysicsLayers.StaticsMask)
                ? terrain.distance
                : (double?)null;
            double? distance = CockpitPickRules.GroundDistance(hit, ray.origin.y, ray.direction.y, Datum.LocalSeaY);
            if (!distance.HasValue)
            {
                how += ", no ground within " + CockpitPickRules.MaxGroundRange / 1000 + " km";
                return false;
            }
            ground = ray.GetPoint((float)distance.Value).ToGlobalPosition();
            how += ", ground in view at " + (distance.Value / 1000).ToString("0.0") + " km" + (hit.HasValue && Math.Abs(hit.Value - distance.Value) < 0.5 ? "" : " (sea)");
            return true;
        }

        private static Vector3 DesignatorPoint(CombatHUD hud, out bool centre)
        {
            centre = false;
            var middle = new Vector3(Screen.width / 2f, Screen.height / 2f, 0);
            if (hud.targetDesignator == null || !hud.targetDesignator.gameObject.activeInHierarchy)
            {
                centre = true;
                return middle;
            }
            Vector3 p = hud.targetDesignator.transform.position;
            if (float.IsNaN(p.x) || float.IsNaN(p.y) || p.x < 0 || p.y < 0 || p.x > Screen.width || p.y > Screen.height)
            {
                centre = true;
                return middle;
            }
            return new Vector3(p.x, p.y, 0);
        }

        private static void Gather(CombatHUD hud, Aircraft own, Camera cam, FactionHQ hq, Vector3 designator, out string source)
        {
            candidates.Clear();
            seen.Clear();
            source = "none";
            if (drawUnitMarkers(hud))
            {
                source = "HUD markers";
                List<HUDUnitMarker> list = markers(hud);
                if (list != null)
                {
                    foreach (HUDUnitMarker m in list)
                    {
                        if (m == null || m.image == null || !m.image.enabled) continue;
                        Vector3 p = m.image.transform.position;
                        Add(hud, own, m.unit, new Vector2(p.x, p.y), designator);
                    }
                }
            }
            else if (PhysicalHUDMarkerManager.i != null && PhysicalHUDMarkerManager.i.ActiveMarkerCount > 0)
            {
                source = "physical HUD markers";
                AddPhysicalMarkers(hud, own, designator);
            }
            if (candidates.Count > 0) return;

            // The game's last resort: the side's contacts, projected (TrackingInfo.Observed: the unit, else its last
            // known position).
            source = "tracked contacts";
            foreach (KeyValuePair<PersistentID, TrackingInfo> kv in hq.trackingDatabase)
            {
                TrackingInfo info = kv.Value;
                if (info == null || !info.TryGetUnit(out Unit u) || u == null) continue;
                GlobalPosition at = info.Observed() ? u.GlobalPosition() : info.lastKnownPosition;
                Vector3 s = cam.WorldToScreenPoint(at.ToLocalPosition());
                if (s.z <= 0) continue;
                Add(hud, own, u, new Vector2(s.x, s.y), designator);
            }
        }

        private static void AddPhysicalMarkers(CombatHUD hud, Aircraft own, Vector3 designator)
        {
            if (physicalReflectionFailed) return;
            try
            {
                if (activeMarkersGetter == null) activeMarkersGetter = AccessTools.PropertyGetter(typeof(PhysicalHUDMarkerManager), "ActiveMarkers");
                object list = activeMarkersGetter.Invoke(PhysicalHUDMarkerManager.i, null);
                Type t = list.GetType();
                int length = (int)t.GetProperty("Length").GetValue(list);
                MethodInfo item = t.GetMethod("get_Item", new[] { typeof(int) });
                var args = new object[1];
                for (int i = 0; i < length; i++)
                {
                    args[0] = i;
                    var data = (PhysicalHUDMarkerManager.MarkerData)item.Invoke(list, args);
                    if (!UnitRegistry.TryGetUnit(new PersistentID { Id = data.persistentId }, out Unit u)) continue;
                    Add(hud, own, u, data.screenPos, designator);
                }
            }
            catch (Exception e)
            {
                physicalReflectionFailed = true;
                Plugin.Log.LogWarning("Cockpit pick: physical HUD markers unreadable, using tracked contacts: " + e.Message);
            }
        }

        private static void Add(CombatHUD hud, Aircraft own, Unit u, Vector2 screen, Vector3 designator)
        {
            if (u == null || u.disabled || u == own || !seen.Add(u)) return;
            if (!CockpitPickRules.InRange(designator.x, designator.y, screen.x, screen.y)) return;
            candidates.Add(new PickCandidate<Unit> { Item = u, ScreenX = screen.x, ScreenY = screen.y, Priority = Priority(hud, own, u, designator, screen) });
        }

        private static double Priority(CombatHUD hud, Aircraft own, Unit u, Vector3 designator, Vector2 screen)
        {
            if (assessUnitPriority != null)
            {
                try { return assessUnitPriority(hud, u, designator, screen); }
                catch (Exception e) { Plugin.Debug("AssessUnitPriority failed, using the fallback: " + e.Message); }
            }
            float dx = designator.x - screen.x, dy = designator.y - screen.y;
            return CockpitPickRules.FallbackPriority(Vector3.Distance(own.transform.position, u.transform.position), dx * dx + dy * dy);
        }

        private static Func<CombatHUD, Unit, Vector3, Vector2, float> MakePriority()
        {
            try
            {
                MethodInfo m = AccessTools.Method(typeof(CombatHUD), "AssessUnitPriority", new[] { typeof(Unit), typeof(Vector3), typeof(Vector2) });
                return m != null ? AccessTools.MethodDelegate<Func<CombatHUD, Unit, Vector3, Vector2, float>>(m) : null;
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("Cockpit pick: the game's AssessUnitPriority is not callable, using the fallback: " + e.Message);
                return null;
            }
        }
    }
}
