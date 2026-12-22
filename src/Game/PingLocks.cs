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
    // The colours of the game's own HUD unit markers (phase 12, reworked in phase 14, Seb 2026-12-21). One colour applies,
    // by Core.HudColours: the missile warning flash (the game's) > the player's lock (the game's green) > a ping > a
    // wingman > an outdated enemy > the side colour.
    // - A ping recolours the unit's own icon, as a lock turns it green: the "Enemy unit ping" orange or the "Friendly unit
    //   ping" teal, at the lock's full size; no sprite swap (never the lock's X, GameAssets.targetUnitSpriteFriendly, on a
    //   friendly), no frame. Since phase 17 straight from the game's colour, without the 0.11.0 fresh-ping flash.
    // - An enemy contact the game calls outdated takes the outdated colour (the map's and the TGT row's), keeping the
    //   game's alpha.
    // Phase 15 (Seb, 2026-12-21): an unlocked outdated enemy air contact (aircraft and helicopters) at full size shows the
    // game's own "?" icon, GameAssets.targetUnitSpriteOld (which the game itself shows only on a locked outdated contact),
    // in the colour the order gives; the triangle comes back when it is accurate again, locked or minimized. On the
    // physical HUD the atlas slice of that sprite (PhysicalHUDMarkerAtlas.GetSliceIndex), without the selected flag.
    // The game's own rules (0.35 IL):
    // - Legacy HUD: HUDUnitMarker.UpdateColor paints the HudUnitSelected green while selected, else its private `color`
    //   (the side's from SetFactionColor; the wingman colour through WingmanHud) at opacity, halved while outdated and
    //   maximized. UpdatePosition repaints every frame only while `fresh` (a new contact fades from the warning colour in
    //   1 s) or `flashing` (the missile warning: CombatHUD.FlashMarker -> SetFlashing, a 20 rad/s blink with the warning
    //   colour). `outdated` comes from SetOutdated (UpdateVisibility: IsTargetPositionAccurate(unit, 20)). So NO-Pings
    //   paints its colours every frame after the HUD's update and leaves the marker to the game while it flashes, is
    //   selected, or (unpinged) fades in as new; a marker it stops painting gets the game's UpdateColor back.
    // - Physical HUD: SetupMarkerForUnit builds each MarkerInput every frame: the selected colour while WeaponManager
    //   CheckIsTarget, else the side's, half alpha when not observed; isFlashing for the missile warning (FindMarkersJob
    //   blinks it with the warning colour unless selected). The postfix applies the same order; isSelected is left alone
    //   (0.10.0 set it for pings, which stopped a pinged unit's missile warning blink), the outdated test is the game's
    //   own (IsTargetPositionAccurate(unit, 20), buildings, scenery and containers never).
    internal static class PingLocks
    {
        private static AccessTools.FieldRef<HUDUnitMarker, bool> maximized, flashing, hiddenField;
        private static AccessTools.FieldRef<HUDUnitMarker, float> customScale, distanceScale, opacity;
        private static AccessTools.FieldRef<HUDUnitMarker, Sprite> icon;
        private static AccessTools.FieldRef<HUDUnitMarker, Color> markerColour;
        private static AccessTools.FieldRef<HUDUnitMarker, Transform> markerTransform;
        private static AccessTools.FieldRef<CombatHUD, List<Unit>> targetList;
        private static AccessTools.FieldRef<CombatHUD, Dictionary<Unit, HUDUnitMarker>> markerLookup;
        private static MethodInfo updateColor, updateHidden;
        /// <summary>Phase 19: legacy markers kept visible against the game's hiding while their unit is pinged.</summary>
        private static readonly HashSet<HUDUnitMarker> forced = new HashSet<HUDUnitMarker>();
        private static bool ready, failed, warned;

        /// <summary>The drawn unit pings of this frame by unit: the newest one of each (its flash counts).</summary>
        private static readonly Dictionary<Unit, Ping> pinged = new Dictionary<Unit, Ping>();
        /// <summary>Pinged markers at the lock's size.</summary>
        private static readonly HashSet<HUDUnitMarker> sized = new HashSet<HUDUnitMarker>();
        /// <summary>Markers the game calls outdated (SetOutdated), so only those are looked at every frame.</summary>
        private static readonly HashSet<HUDUnitMarker> outdated = new HashSet<HUDUnitMarker>();
        /// <summary>Markers NO-Pings painted last frame; one it stops painting gets the game's colour back.</summary>
        private static readonly HashSet<HUDUnitMarker> painted = new HashSet<HUDUnitMarker>();
        /// <summary>Phase 15: markers showing the game's "?" icon (an unlocked outdated air contact).</summary>
        private static readonly HashSet<HUDUnitMarker> questioned = new HashSet<HUDUnitMarker>();
        private static int oldSpriteIndex = int.MinValue;
        private static int pingedFrame = -1;

        private static bool Ready()
        {
            if (ready) return true;
            if (failed) return false;
            try
            {
                maximized = AccessTools.FieldRefAccess<HUDUnitMarker, bool>("maximized");
                flashing = AccessTools.FieldRefAccess<HUDUnitMarker, bool>("flashing");
                customScale = AccessTools.FieldRefAccess<HUDUnitMarker, float>("customScale");
                distanceScale = AccessTools.FieldRefAccess<HUDUnitMarker, float>("distanceScale");
                opacity = AccessTools.FieldRefAccess<HUDUnitMarker, float>("opacity");
                icon = AccessTools.FieldRefAccess<HUDUnitMarker, Sprite>("icon");
                markerColour = AccessTools.FieldRefAccess<HUDUnitMarker, Color>("color");
                markerTransform = AccessTools.FieldRefAccess<HUDUnitMarker, Transform>("_transform");
                targetList = AccessTools.FieldRefAccess<CombatHUD, List<Unit>>("targetList");
                markerLookup = AccessTools.FieldRefAccess<CombatHUD, Dictionary<Unit, HUDUnitMarker>>("markerLookup");
                updateColor = AccessTools.Method(typeof(HUDUnitMarker), "UpdateColor");
                hiddenField = AccessTools.FieldRefAccess<HUDUnitMarker, bool>("hidden");
                updateHidden = AccessTools.Method(typeof(HUDUnitMarker), "UpdateHidden");
                ready = updateColor != null;
                if (!ready) throw new MissingMethodException("HUDUnitMarker.UpdateColor");
                Plugin.Log.LogInfo("HUD marker colours: pings, outdated contacts and the flash on the game's own markers, both HUDs.");
            }
            catch (Exception e)
            {
                failed = true;
                Plugin.Log.LogWarning("HUD marker colours: the HUD markers are not reachable (" + e.Message + "); the HUD keeps the game's colours.");
            }
            return ready;
        }

        private static void Warn(Exception e)
        {
            if (warned) return;
            warned = true;
            Plugin.Log.LogWarning("HUD marker colours failed, left as the game has them: " + e.Message);
        }

        private static void Refresh()
        {
            if (pingedFrame == Time.frameCount) return;
            pingedFrame = Time.frameCount;
            pinged.Clear();
            foreach (Ping p in PingService.Book.Snapshot(PingService.Now, PingCategory.Ping))
            {
                if (p.Kind != PingKind.Target || !PingService.Drawn(p)) continue;
                Unit u = PingPositions.UnitOf(p);
                if (u == null || u.disabled || u.definition == null) continue;
                if (!pinged.TryGetValue(u, out Ping had) || p.Created > had.Created) pinged[u] = p;
            }
        }

        /// <summary>A drawn unit ping on this unit (known to this client and alive).</summary>
        internal static bool IsPinged(Unit unit)
        {
            if (unit == null) return false;
            Refresh();
            return pinged.ContainsKey(unit);
        }

        /// <summary>The newest drawn ping on this unit, or null.</summary>
        internal static Ping PingOn(Unit unit)
        {
            if (unit == null) return null;
            Refresh();
            return pinged.TryGetValue(unit, out Ping p) ? p : null;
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

        /// <summary>Where the game draws the unit's HUD marker, in screen pixels (where it puts its own lock text).</summary>
        internal static bool TryMarkerScreen(Unit unit, out Vector2 screen)
        {
            screen = default;
            if (unit == null) return false;
            try
            {
                if (HudText.PhysicalHud)
                {
                    PhysicalHUDMarkerManager manager = PhysicalHUDMarkerManager.i;
                    if (manager == null || !manager.TryGetMarker(unit, out PhysicalHUDMarkerManager.MarkerData d)) return false;
                    screen = d.screenPos;
                    return true;
                }
                CombatHUD hud = CombatHUD.i;
                if (hud == null || !Ready()) return false;
                Dictionary<Unit, HUDUnitMarker> markers = markerLookup(hud);
                if (markers == null || !markers.TryGetValue(unit, out HUDUnitMarker m) || m == null || m.image == null) return false;
                if (!m.image.enabled || !m.image.gameObject.activeInHierarchy) return false;
                Vector3 p = m.image.transform.position;
                screen = new Vector2(p.x, p.y);
                return true;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>The ping colour of a unit: teal for one on the viewer's side, else orange (the phase 5 slots).</summary>
        internal static Color PingColour(bool friendly) =>
            ColourStore.ToColor(friendly ? PingColours.Current.FriendlyFrame : PingColours.Current.EnemyFrame);

        /// <summary>A unit ping's colour: the commander's lemon for its mission target (phase 24), else <see cref="PingColour(bool)"/>.</summary>
        internal static Color ColourOf(Ping p, bool friendly) =>
            CommanderLabels.IsCommander(p) ? ColourStore.ToColor(PingColours.Current.Commander(PingSource.MissionTarget)) : PingColour(friendly);

        private static bool Friendly(Unit unit)
        {
            FactionHQ local = GameContext.LocalHQ;
            return local != null && unit != null && unit.NetworkHQ == local;
        }

        /// <summary>Once per frame, after the game's HUD update: the legacy markers' sizes and colours.</summary>
        internal static void LateTick()
        {
            CombatHUD hud = CombatHUD.i;
            if (hud == null || !Ready())
            {
                sized.Clear();
                painted.Clear();
                outdated.Clear();
                questioned.Clear();
                forced.Clear();
                return;
            }
            try
            {
                Dictionary<Unit, HUDUnitMarker> markers = markerLookup(hud);
                if (markers == null) return;
                Refresh();
                KeepVisible(hud, markers);
                // The lock's size for pinged markers; the game's own again when the ping ends or the player locks it.
                foreach (HUDUnitMarker m in sized.ToList())
                {
                    if (m == null || m.unit == null || m.image == null)
                    {
                        sized.Remove(m);
                        continue;
                    }
                    if (PingLock.ShowsPingLook(pinged.ContainsKey(m.unit), true, LockedByPlayer(m.unit))) continue;
                    sized.Remove(m);
                    if (!m.selected) Restore(hud, m);
                }
                foreach (Unit u in pinged.Keys)
                {
                    if (!markers.TryGetValue(u, out HUDUnitMarker m) || m == null || m.image == null) continue;
                    if (!PingLock.ShowsPingLook(true, true, LockedByPlayer(u))) continue;
                    if (sized.Add(m)) Size(m);
                }
                outdated.RemoveWhere(m => m == null || m.image == null || m.unit == null || !m.outdated);
                var now = new HashSet<HUDUnitMarker>();
                foreach (HUDUnitMarker m in sized) Paint(m, now);
                if (Plugin.StaleContacts.Value)
                    foreach (HUDUnitMarker m in outdated)
                        if (!now.Contains(m)) Paint(m, now);
                foreach (HUDUnitMarker m in painted)
                    if (!now.Contains(m) && m != null && m.image != null && !m.selected && !flashing(m)) updateColor.Invoke(m, null);
                painted.Clear();
                painted.UnionWith(now);
                // Phase 15: the "?" icon on unlocked outdated air contacts, the triangle back when that ends.
                var asking = new HashSet<HUDUnitMarker>();
                foreach (HUDUnitMarker m in sized.Concat(outdated))
                    if (Question(m)) asking.Add(m);
                foreach (HUDUnitMarker m in questioned)
                    if (!asking.Contains(m)) Unquestion(m);
                questioned.Clear();
                questioned.UnionWith(asking);
            }
            catch (Exception e)
            {
                Warn(e);
            }
        }

        /// <summary>
        /// Phase 19 (Seb): a pinged unit's legacy marker is never hidden by the game (HUDUnitMarker.UpdateHidden: the gear
        /// down hides every non-aircraft, pilot icons off hide downed pilots; hidden = image off and no positioning). The
        /// postfix below clears `hidden` for a pinged unit; here a marker hidden before its ping gets the game's
        /// UpdateHidden run again (the postfix then keeps it visible), and one whose ping ended gets it run again too, so
        /// the game's rule applies at once.
        /// </summary>
        private static void KeepVisible(CombatHUD hud, Dictionary<Unit, HUDUnitMarker> markers)
        {
            if (hiddenField == null || updateHidden == null) return;
            bool gear = hud.aircraft != null && hud.aircraft.gearDeployed;
            var now = new HashSet<HUDUnitMarker>();
            foreach (Unit u in pinged.Keys)
            {
                if (!markers.TryGetValue(u, out HUDUnitMarker m) || m == null || m.image == null) continue;
                now.Add(m);
                if (hiddenField(m)) updateHidden.Invoke(m, new object[] { gear });
            }
            foreach (HUDUnitMarker m in forced)
                if (PingVisibilityRules.Restore(true, now.Contains(m)) && m != null && m.image != null && m.unit != null)
                    updateHidden.Invoke(m, new object[] { gear });
            forced.Clear();
            forced.UnionWith(now);
        }

        [HarmonyPatch(typeof(HUDUnitMarker), "UpdateHidden")]
        internal static class ForceVisible
        {
            /// <summary>The game hid a marker (gear down, pilot icons off): not while its unit is pinged.</summary>
            private static void Postfix(HUDUnitMarker __instance)
            {
                try
                {
                    if (hiddenField == null || !hiddenField(__instance) || !IsPinged(__instance.unit)) return;
                    hiddenField(__instance) = false;
                    // The game's own not-hidden branch: its own sprite; UpdatePosition switches the image on again.
                    Sprite own = icon != null ? icon(__instance) : null;
                    if (own != null && __instance.image != null) __instance.image.sprite = own;
                }
                catch (Exception e)
                {
                    Warn(e);
                }
            }
        }

        /// <summary>
        /// Phase 19, the physical HUD and the map: the game's "gear down / landing mode: aircraft only" filter lets a pinged
        /// unit through (PhysicalHUDMarkerManager.LateUpdate's `isinst Aircraft`).
        /// </summary>
        internal static bool PassesGearFilter(Unit unit) => unit is Aircraft || IsPinged(unit);

        /// <summary>The game's "pilot icons off" test, except for a pinged pilot (LateUpdate's and UnitMapIcon.UpdateIcon's `isinst PilotDismounted`).</summary>
        internal static bool HiddenPilot(Unit unit) => unit is PilotDismounted && !IsPinged(unit);

        /// <summary>
        /// The physical HUD builds no marker for a non-aircraft while the gear is down or in landing mode, nor for a downed
        /// pilot with pilot icons off (0.35 IL). Those two type tests are swapped for the same tests that let a pinged unit
        /// through, so its marker is built the game's way (tracking, outdated, colours, lock).
        /// </summary>
        [HarmonyPatch(typeof(PhysicalHUDMarkerManager), "LateUpdate")]
        internal static class PhysicalFilter
        {
            private static IEnumerable<HarmonyLib.CodeInstruction> Transpiler(IEnumerable<HarmonyLib.CodeInstruction> instructions) =>
                SwapTypeTests(instructions, "physical HUD", allowAircraft: true);
        }

        [HarmonyPatch(typeof(UnitMapIcon), nameof(UnitMapIcon.UpdateIcon))]
        internal static class MapPilotFilter
        {
            /// <summary>The map hides a downed pilot's icon while pilot icons are off; not a pinged one.</summary>
            private static IEnumerable<HarmonyLib.CodeInstruction> Transpiler(IEnumerable<HarmonyLib.CodeInstruction> instructions) =>
                SwapTypeTests(instructions, "map", allowAircraft: false);

            /// <summary>A pinged pilot's icon hidden before (UnitMapIcon.SetIcon, ToggleShowPilotIcons) comes back.</summary>
            private static void Postfix(UnitMapIcon __instance)
            {
                try
                {
                    if (__instance != null && !__instance.gameObject.activeSelf && IsPinged(__instance.unit)) __instance.gameObject.SetActive(true);
                }
                catch (Exception e)
                {
                    Warn(e);
                }
            }
        }

        private static readonly HashSet<string> swapLogged = new HashSet<string>();

        /// <summary>
        /// `isinst Aircraft; brfalse` to PassesGearFilter, `isinst PilotDismounted; brtrue/brfalse` to HiddenPilot. The physical
        /// HUD's LateUpdate has each test twice (tracked contacts, own side), the map's UpdateIcon the pilot test once.
        /// </summary>
        private static IEnumerable<HarmonyLib.CodeInstruction> SwapTypeTests(IEnumerable<HarmonyLib.CodeInstruction> instructions, string where, bool allowAircraft)
        {
            List<HarmonyLib.CodeInstruction> list = instructions.ToList();
            MethodInfo passes = AccessTools.Method(typeof(PingLocks), nameof(PassesGearFilter));
            MethodInfo pilot = AccessTools.Method(typeof(PingLocks), nameof(HiddenPilot));
            int aircraft = 0, pilots = 0;
            for (int i = 0; i + 1 < list.Count; i++)
            {
                if (list[i].opcode != System.Reflection.Emit.OpCodes.Isinst || !(list[i].operand is Type t)) continue;
                System.Reflection.Emit.OpCode next = list[i + 1].opcode;
                bool branch = next == System.Reflection.Emit.OpCodes.Brfalse || next == System.Reflection.Emit.OpCodes.Brfalse_S ||
                              next == System.Reflection.Emit.OpCodes.Brtrue || next == System.Reflection.Emit.OpCodes.Brtrue_S;
                if (!branch) continue;
                if (allowAircraft && t == typeof(Aircraft) && (next == System.Reflection.Emit.OpCodes.Brfalse || next == System.Reflection.Emit.OpCodes.Brfalse_S))
                {
                    list[i].opcode = System.Reflection.Emit.OpCodes.Call;
                    list[i].operand = passes;
                    aircraft++;
                }
                // The physical HUD tests twice, in the loop over tracked contacts and in the one over the own side's units,
                // both "pilot icons off: skip" (`brtrue`); the map once (`brfalse` over its pilot block).
                else if (t == typeof(PilotDismounted) &&
                         (allowAircraft ? next == System.Reflection.Emit.OpCodes.Brtrue || next == System.Reflection.Emit.OpCodes.Brtrue_S : pilots == 0))
                {
                    list[i].opcode = System.Reflection.Emit.OpCodes.Call;
                    list[i].operand = pilot;
                    pilots++;
                }
            }
            if (swapLogged.Add(where))
                Plugin.Log.LogInfo("Pinged units visible on the " + where + ": " + (allowAircraft ? aircraft + " gear/landing test(s), " : "") + pilots +
                                   " pilot test(s) swapped" + ((allowAircraft ? aircraft == 2 && pilots == 2 : pilots == 1)
                                       ? "." : allowAircraft ? " (expected 2 and 2, 0.35 IL; the game's hiding may win)." : " (expected 1, 0.35 IL; the game's hiding may win)."));
            return list;
        }

        /// <summary>One marker by the colour order; adds it to <paramref name="now"/> when NO-Pings painted it.</summary>
        private static void Paint(HUDUnitMarker m, HashSet<HUDUnitMarker> now)
        {
            Unit unit = m.unit;
            if (unit == null || m.image == null) return;
            bool friendly = Friendly(unit);
            Ping ping = sized.Contains(m) && pinged.TryGetValue(unit, out Ping p) ? p : null;
            bool enemy = !friendly && unit.NetworkHQ != null && DynamicMap.GetFactionMode(unit.NetworkHQ, false) == FactionMode.Enemy;
            bool wingman = WingmanUnits.Contains(unit);
            HudTint tint = HudColours.Pick(flashing(m), m.selected || LockedByPlayer(unit), ping != null, wingman,
                Plugin.StaleContacts.Value && m.outdated && enemy);
            Color c;
            switch (tint)
            {
                case HudTint.Ping:
                    c = ColourOf(ping, friendly);
                    break;
                case HudTint.Outdated:
                    // The game's new-contact fade runs first.
                    if (m.fresh) return;
                    c = StaleColours.OutdatedColour();
                    break;
                default:
                    // The missile warning and the player's lock: the game's own.
                    return;
            }
            // The game's alpha: its opacity, halved while outdated at full size (UpdateColor).
            float alpha = opacity(m) * (m.outdated && maximized(m) ? 0.5f : 1f);
            var paint = new Color(c.r, c.g, c.b, alpha);
            if (m.image.color != paint) m.image.color = paint;
            now.Add(m);
        }

        /// <summary>
        /// Phase 15 (Seb): an unlocked outdated enemy air contact shows the game's own "?" icon (GameAssets.targetUnitSpriteOld,
        /// which the game itself shows only on a locked outdated contact), at full size only; true while it does.
        /// </summary>
        private static bool Question(HUDUnitMarker m)
        {
            Unit unit = m.unit;
            if (unit == null || m.image == null) return false;
            bool enemy = !Friendly(unit) && unit.NetworkHQ != null && DynamicMap.GetFactionMode(unit.NetworkHQ, false) == FactionMode.Enemy;
            bool locked = m.selected || LockedByPlayer(unit);
            if (!OutdatedAirIcon.Shows(Plugin.StaleContacts.Value && enemy && m.outdated, unit is Aircraft, !maximized(m), locked)) return false;
            GameAssets assets = GameAssets.i;
            Sprite old = assets != null ? assets.targetUnitSpriteOld : null;
            if (old == null) return false;
            if (m.image.sprite != old) m.image.sprite = old;
            return true;
        }

        /// <summary>The triangle back (the game itself manages a selected marker's sprite and a minimized one's).</summary>
        private static void Unquestion(HUDUnitMarker m)
        {
            if (m == null || m.image == null || m.selected || !maximized(m)) return;
            Sprite own = icon(m);
            if (own != null && m.image.sprite != own) m.image.sprite = own;
        }

        /// <summary>SelectMarker's size without selecting and without its sprite: the unit's own icon at full size.</summary>
        private static void Size(HUDUnitMarker m)
        {
            Sprite own = icon(m);
            if (own != null && m.image.sprite != own) m.image.sprite = own;
            maximized(m) = true;
            Transform t = markerTransform(m) ?? m.image.transform;
            float size = customScale(m) * distanceScale(m);
            if (size > 0) t.localScale = Vector3.one * size;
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
            /// <summary>The game resized or reset an unselected marker: a pinged one keeps the lock's size, a "?" its icon.</summary>
            private static void Postfix(HUDUnitMarker __instance)
            {
                try
                {
                    if (__instance.selected) return;
                    if (sized.Contains(__instance)) Size(__instance);
                    if (questioned.Contains(__instance)) Question(__instance);
                }
                catch (Exception e)
                {
                    Warn(e);
                }
            }
        }

        [HarmonyPatch(typeof(HUDUnitMarker), "SetOutdated")]
        internal static class TrackOutdated
        {
            /// <summary>The game marked a contact outdated or current again: only outdated markers are painted every frame.</summary>
            private static void Postfix(HUDUnitMarker __instance, bool newState)
            {
                try
                {
                    if (newState) outdated.Add(__instance);
                    else outdated.Remove(__instance);
                }
                catch (Exception e)
                {
                    Warn(e);
                }
            }
        }

        /// <summary>
        /// The physical HUD's marker by the same order (from WingmanHud's SetupMarkerForUnit postfix): a pinged unit at full
        /// size with its own icon in the ping colour, a wingman in the wingman colour, an outdated
        /// enemy in the outdated colour; the game's alpha kept; the missile warning and the lock left to the game.
        /// </summary>
        internal static void Physical(Unit unit, FactionMode mode, ref PhysicalHUDMarkerManager.MarkerInput r)
        {
            if (unit == null) return;
            bool locked = r.isSelected != 0;
            bool warning = r.isFlashing != 0 && !locked;
            Ping ping = unit.definition != null ? PingOn(unit) : null;
            bool friendly = mode == FactionMode.Friendly;
            bool wingman = WingmanUnits.Contains(unit);
            bool outdatedEnemy = Plugin.StaleContacts.Value && mode == FactionMode.Enemy && !Accurate(unit);
            HudTint tint = HudColours.Pick(warning, locked, ping != null, wingman, outdatedEnemy);
            if (ping != null && !locked)
            {
                // The lock's size, the unit's own icon (the game's unselected one, unminimized).
                if (r.isMinimized != 0)
                {
                    Sprite own = mode != FactionMode.Enemy ? unit.definition.friendlyIcon : unit.definition.hostileIcon;
                    int index = own != null ? PhysicalHUDMarkerAtlas.GetSliceIndex(own) : -1;
                    if (index >= 0) r.iconIndex = index;
                }
                r.baseIconSize = unit.definition.iconSize;
                r.isMinimized = 0;
            }
            // Phase 15: the game's "?" icon on an unlocked outdated enemy air contact at full size; the selected flag is
            // left alone (it would stop the missile warning blink).
            if (OutdatedAirIcon.Shows(outdatedEnemy, unit is Aircraft, r.isMinimized != 0, locked))
            {
                int old = OldSpriteIndex();
                if (old >= 0) r.iconIndex = old;
            }
            Color c;
            switch (tint)
            {
                case HudTint.Ping:
                    c = ColourOf(ping, friendly);
                    break;
                case HudTint.Wingman:
                    c = WingmanUnits.Colour;
                    break;
                case HudTint.Outdated:
                    c = StaleColours.OutdatedColour();
                    break;
                default:
                    return;
            }
            Color linear = c.linear;
            r.color = new Vector4(linear.r, linear.g, linear.b, r.color.w);
        }

        /// <summary>The physical HUD atlas slice of GameAssets.targetUnitSpriteOld (PhysicalHUDMarkerAtlas.GetSliceIndex), or -1.</summary>
        internal static int OldSpriteIndex()
        {
            if (oldSpriteIndex >= 0) return oldSpriteIndex;
            GameAssets assets = GameAssets.i;
            if (assets == null || assets.targetUnitSpriteOld == null) return -1;
            oldSpriteIndex = PhysicalHUDMarkerAtlas.GetSliceIndex(assets.targetUnitSpriteOld);
            if (oldSpriteIndex >= 0) GameLook.Logged("physical old sprite", "the physical HUD's \"?\" icon is atlas slice " + oldSpriteIndex + " (" + assets.targetUnitSpriteOld.name + ")");
            else GameLook.Logged("physical old sprite", "targetUnitSpriteOld is not in the physical HUD atlas; outdated air contacts keep their triangle there");
            return oldSpriteIndex;
        }

        /// <summary>The game's test in SetupMarkerForUnit: buildings, scenery and containers, or an accurate known position.</summary>
        private static bool Accurate(Unit unit)
        {
            if (unit is Building || unit is Scenery || unit is Container) return true;
            FactionHQ hq = GameContext.LocalHQ;
            return hq == null || hq.IsTargetPositionAccurate(unit, StaleFade.OutdatedMetres);
        }
    }
}
