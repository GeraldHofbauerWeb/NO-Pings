using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using NOPings.Core;
using NuclearOption.PhysicalHUD;
using UnityEngine;
using Ping = NOPings.Core.Ping;

namespace NOPings.Game
{
    // Phase 12 (Seb, 2026-12-21): a pinged unit on the HUD looks like a locked target, in its own side colour (red
    // enemy, blue friendly), and the player's own lock wins. The look is the game's (0.35 IL):
    // - Legacy HUD: HUDUnitMarker.SelectMarker gives a friendly unit GameAssets.targetUnitSpriteFriendly, a hostile one
    //   its own icon (targetUnitSpriteOld while outdated), the full size customScale * distanceScale (customScale =
    //   scale * PlayerSettings.hmdIconSize, CustomizeIcon), and UpdateColor (HudUnitSelected while selected, else the
    //   marker's colour: the side's, or the wingman colour, phase 6). For a pinged unit NO-Pings sets the same sprite and
    //   size with `maximized` on and calls UpdateColor, so the marker shows in its side colour at the lock's size; a
    //   postfix on UpdateMaximized (the game's resize of unselected markers) keeps it so. When the ping ends the game's
    //   own path gives everything back (UpdateVisibility and UpdateColor, as DeselectMarker does).
    // - Physical HUD: SetupMarkerForUnit builds each MarkerInput every frame. Its selected branch (WeaponManager
    //   CheckIsTarget) takes targetUnitSpriteJammed, targetUnitSpriteOld (position not accurate), targetUnitSpriteFriendly
    //   (FactionMode.Friendly) or the unit's hostileIcon, the size definition.iconSize, never minimized; isSelected itself
    //   only stops a selected marker flashing (FindMarkersJob). For a pinged unit NO-Pings sets those fields
    //   (iconIndex through PhysicalHUDMarkerAtlas.GetSliceIndex) and the side colour (HudUnitHostile/Friendly, linear, as
    //   the game caches them).
    // - Lock wins: a unit the player has locked or selected (HUDUnitMarker.selected, CombatHUD.targetList, the physical
    //   isSelected) gets nothing from NO-Pings; the ping's look returns when the lock ends while the ping lives.
    internal static class PingLocks
    {
        private static AccessTools.FieldRef<HUDUnitMarker, bool> maximized;
        private static AccessTools.FieldRef<HUDUnitMarker, float> customScale, distanceScale;
        private static AccessTools.FieldRef<HUDUnitMarker, Sprite> icon;
        private static AccessTools.FieldRef<HUDUnitMarker, Transform> markerTransform;
        private static AccessTools.FieldRef<CombatHUD, List<Unit>> targetList;
        private static AccessTools.FieldRef<CombatHUD, Dictionary<Unit, HUDUnitMarker>> markerLookup;
        private static MethodInfo updateColor;
        private static bool ready, failed, warned;

        private static readonly HashSet<Unit> pinged = new HashSet<Unit>();
        private static readonly HashSet<HUDUnitMarker> applied = new HashSet<HUDUnitMarker>();
        private static int pingedFrame = -1;

        private static bool Ready()
        {
            if (ready) return true;
            if (failed) return false;
            try
            {
                maximized = AccessTools.FieldRefAccess<HUDUnitMarker, bool>("maximized");
                customScale = AccessTools.FieldRefAccess<HUDUnitMarker, float>("customScale");
                distanceScale = AccessTools.FieldRefAccess<HUDUnitMarker, float>("distanceScale");
                icon = AccessTools.FieldRefAccess<HUDUnitMarker, Sprite>("icon");
                markerTransform = AccessTools.FieldRefAccess<HUDUnitMarker, Transform>("_transform");
                targetList = AccessTools.FieldRefAccess<CombatHUD, List<Unit>>("targetList");
                markerLookup = AccessTools.FieldRefAccess<CombatHUD, Dictionary<Unit, HUDUnitMarker>>("markerLookup");
                updateColor = AccessTools.Method(typeof(HUDUnitMarker), "UpdateColor");
                ready = updateColor != null;
                if (!ready) throw new MissingMethodException("HUDUnitMarker.UpdateColor");
                Plugin.Log.LogInfo("Ping lock look: the game's lock look for pinged units on both HUDs.");
            }
            catch (Exception e)
            {
                failed = true;
                Plugin.Log.LogWarning("Ping lock look: the HUD markers are not reachable (" + e.Message + "); pinged units keep the game's look on the HUD.");
            }
            return ready;
        }

        private static void Warn(Exception e)
        {
            if (warned) return;
            warned = true;
            Plugin.Log.LogWarning("Ping lock look failed, left as the game has it: " + e.Message);
        }

        /// <summary>The units of the drawn unit pings this frame (known to this client and alive).</summary>
        internal static bool IsPinged(Unit unit)
        {
            if (unit == null) return false;
            if (pingedFrame != Time.frameCount)
            {
                pingedFrame = Time.frameCount;
                pinged.Clear();
                foreach (Ping p in PingService.Book.Snapshot(PingService.Now, PingCategory.Ping))
                {
                    if (p.Kind != PingKind.Target || !PingService.Drawn(p)) continue;
                    Unit u = PingPositions.UnitOf(p);
                    if (u != null && !u.disabled) pinged.Add(u);
                }
            }
            return pinged.Contains(unit);
        }

        /// <summary>The player has this unit locked or selected: the game's lock shows alone.</summary>
        internal static bool LockedByPlayer(Unit unit)
        {
            if (unit == null) return false;
            try
            {
                CombatHUD hud = CombatHUD.i;
                if (hud == null || !Ready()) return false;
                List<Unit> targets = targetList(hud);
                if (targets != null && targets.Contains(unit)) return true;
                Dictionary<Unit, HUDUnitMarker> markers = markerLookup(hud);
                if (markers != null && markers.TryGetValue(unit, out HUDUnitMarker m) && m != null && m.selected) return true;
                WeaponManager wm = hud.aircraft != null ? hud.aircraft.weaponManager : null;
                return wm != null && wm.CheckIsTarget(unit);
            }
            catch
            {
                return false;
            }
        }

        /// <summary>Once per frame, after the game's HUD update: the pinged units' legacy markers take the lock look.</summary>
        internal static void LateTick()
        {
            CombatHUD hud = CombatHUD.i;
            if (hud == null || !Ready())
            {
                applied.Clear();
                return;
            }
            try
            {
                Dictionary<Unit, HUDUnitMarker> markers = markerLookup(hud);
                if (markers == null) return;
                foreach (HUDUnitMarker m in applied.ToList())
                {
                    if (m == null || m.unit == null)
                    {
                        applied.Remove(m);
                        continue;
                    }
                    if (PingLock.ShowsPingLook(IsPinged(m.unit), true, LockedByPlayer(m.unit))) continue;
                    applied.Remove(m);
                    // The player's lock took over (the game set its own look), or the ping ended: the game's own again.
                    if (!m.selected) Restore(hud, m);
                }
                if (pinged.Count == 0) return;
                foreach (Unit u in pinged)
                {
                    if (!markers.TryGetValue(u, out HUDUnitMarker m) || m == null || m.image == null) continue;
                    if (!PingLock.ShowsPingLook(true, true, LockedByPlayer(u))) continue;
                    if (applied.Add(m)) Apply(hud, m);
                }
            }
            catch (Exception e)
            {
                Warn(e);
            }
        }

        /// <summary>SelectMarker's look without selecting: its sprite and size, the marker's own colour.</summary>
        private static void Apply(CombatHUD hud, HUDUnitMarker m)
        {
            GameAssets assets = GameAssets.i;
            bool friendly = hud.aircraft != null && m.unit.NetworkHQ == hud.aircraft.NetworkHQ;
            Sprite sprite = friendly && assets != null ? assets.targetUnitSpriteFriendly : m.outdated && assets != null ? assets.targetUnitSpriteOld : icon(m);
            if (sprite != null) m.image.sprite = sprite;
            maximized(m) = true;
            Transform t = markerTransform(m) ?? m.image.transform;
            float size = customScale(m) * distanceScale(m);
            if (size > 0) t.localScale = Vector3.one * size;
            updateColor.Invoke(m, null);
        }

        /// <summary>The game's own look again, as DeselectMarker gives it (without deselecting anything on the map).</summary>
        private static void Restore(CombatHUD hud, HUDUnitMarker m)
        {
            m.image.sprite = icon(m);
            if (hud.aircraft != null && CameraStateManager.i != null)
                m.UpdateVisibility(hud.aircraft.NetworkHQ, CameraStateManager.i.transform.GlobalPosition());
            updateColor.Invoke(m, null);
        }

        [HarmonyPatch(typeof(HUDUnitMarker), "UpdateMaximized")]
        internal static class KeepLook
        {
            /// <summary>The game resized or reset an unselected marker: a pinged one keeps the lock look.</summary>
            private static void Postfix(HUDUnitMarker __instance)
            {
                try
                {
                    if (!applied.Contains(__instance) || __instance.selected) return;
                    CombatHUD hud = CombatHUD.i;
                    if (hud != null) Apply(hud, __instance);
                }
                catch (Exception e)
                {
                    Warn(e);
                }
            }
        }

        /// <summary>The physical HUD's marker of a pinged unit in the selected branch's look, in its side colour.</summary>
        internal static void Physical(Unit unit, FactionMode mode, ref PhysicalHUDMarkerManager.MarkerInput r)
        {
            if (r.isSelected != 0 || !IsPinged(unit) || unit.definition == null) return;
            GameAssets assets = GameAssets.i;
            if (assets == null) return;
            Sprite sprite;
            if (unit.HasRadarEmission() && unit.radar is Radar radar && radar.IsJammed()) sprite = assets.targetUnitSpriteJammed;
            else if (!Accurate(unit)) sprite = assets.targetUnitSpriteOld;
            else if (mode == FactionMode.Friendly) sprite = assets.targetUnitSpriteFriendly;
            else sprite = unit.definition.hostileIcon;
            int index = sprite != null ? PhysicalHUDMarkerAtlas.GetSliceIndex(sprite) : -1;
            if (index >= 0) r.iconIndex = index;
            r.baseIconSize = unit.definition.iconSize;
            r.isMinimized = 0;
            r.isSelected = 1;
            Color side = mode == FactionMode.Friendly ? GameLook.HudFriendly : GameLook.HudHostile;
            if (WingmanUnits.Contains(unit)) side = WingmanUnits.Colour;
            Color linear = side.linear;
            r.color = new Vector4(linear.r, linear.g, linear.b, 1f);
        }

        /// <summary>The game's test in SetupMarkerForUnit: buildings, scenery and containers, or an accurate known position.</summary>
        private static bool Accurate(Unit unit)
        {
            if (unit is Building || unit is Scenery || unit is Container) return true;
            FactionHQ hq = GameContext.LocalHQ;
            return hq == null || hq.IsTargetPositionAccurate(unit, 20f);
        }
    }
}
