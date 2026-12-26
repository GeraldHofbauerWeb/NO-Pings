using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using NOPings.Core;
using NuclearOption.Networking;
using NuclearOption.PhysicalHUD;
using TMPro;
using UnityEngine;
using Object = UnityEngine.Object;

namespace NOPings.Game
{
    // Phase 6, 4c (Seb, 2026-12-20): each wingman's name next to his aircraft on the HUD all the time, while the switch
    // "WINGMAN NAMES ON HUD" is on. Phase 23 (Seb, 2026-12-21: the old labels were the oversized objective style): the
    // labels are copies of the game's own ally name tag, which the game shows only for the ally one looks at (0.35 IL):
    // - legacy HUD, AllyInfo: UpdateAllyInfoOnHover picks the ally nearest the view direction, writes into hoveredAllyInfo
    //   (a TextMeshProUGUI next to the HUD markers) the display name, "\n", the aircraft's code and "\n\n\n " (the gap for
    //   the marker) in the theme's HudUnitFriendly, enabled while his marker is within 200 px of the screen centre;
    //   LateUpdate puts it at the marker image's localPosition and hides it while that ally is locked or the HUD jammed;
    //   RefreshSettings sizes it to (int)PlayerSettings.hmdTextSize;
    // - physical HUD, PhysicalAllyInfo: the same text in a 3D TextMeshPro, placed at
    //   CameraHelper.ScreenToCollimatedLocal(camera, the marker's screenPos, PhysicalHUDRoot.CollimationDistance), sized by
    //   its PhysicalTextScaler (PhysicalHUDScaling.TextFactor), hidden the same way.
    // Each wingman whose marker is drawn on screen gets a sibling copy of that text, the game's size, font and material
    // copied every frame, the name (Core.WingmanTag), placed the way the game places its tag, without the 200 px
    // condition, in the wingman's marker colour (the wingman colour, a ping colour while pinged). A postfix gives the
    // game's own hover tag on a wingman the same colour, and our copy for the ally the game tags itself hides, so there
    // is never a second tag. Since 0.18.1 (Seb) the tags show the name without the aircraft's code; while the switch is on the
    // game's own hover tag on a wingman does too. In the cockpit view only; none off screen; none with the switch off.
    internal static class WingmanNames
    {
        private static readonly AccessTools.FieldRef<AllyInfo, TextMeshProUGUI> legacyTag = Ref<AllyInfo, TextMeshProUGUI>("hoveredAllyInfo");
        private static readonly AccessTools.FieldRef<AllyInfo, Aircraft> legacyAlly = Ref<AllyInfo, Aircraft>("hoveredAlly");
        private static readonly AccessTools.FieldRef<PhysicalAllyInfo, TextMeshPro> physicalTag = Ref<PhysicalAllyInfo, TextMeshPro>("hoveredAllyInfo");
        private static readonly AccessTools.FieldRef<PhysicalAllyInfo, Aircraft> physicalAlly = Ref<PhysicalAllyInfo, Aircraft>("hoveredAlly");

        private static readonly Dictionary<ulong, TMP_Text> tags = new Dictionary<ulong, TMP_Text>();
        private static AllyInfo legacy;
        private static PhysicalAllyInfo physical;
        private static TMP_Text template;
        private static float nextLook;
        private static bool warned;

        private static AccessTools.FieldRef<T, F> Ref<T, F>(string name) where F : class
        {
            try { return AccessTools.FieldRefAccess<T, F>(name); }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("Wingman names: " + typeof(T).Name + "." + name + " not found (" + e.Message + "); no name tags.");
                return null;
            }
        }

        private static void Warn(Exception e)
        {
            if (warned) return;
            warned = true;
            Plugin.Log.LogWarning("Wingman names: " + e.Message + "; the tags are hidden.");
        }

        private static bool PhysicalHud
        {
            get
            {
                try
                {
                    HUDModeManager m = HUDModeManager.i;
                    return m != null && m.IsPhysical3D;
                }
                catch
                {
                    return HudText.PhysicalHud;
                }
            }
        }

        internal static void LateTick()
        {
            Camera cam = CameraStateManager.i != null ? CameraStateManager.i.mainCamera : null;
            bool on = Plugin.WingmanNames.Value && cam != null && !DynamicMap.mapMaximized && GameContext.InCockpitView;
            if (!on || warned)
            {
                HideAll();
                return;
            }
            try
            {
                Show(cam);
            }
            catch (Exception e)
            {
                Warn(e);
                HideAll();
            }
        }

        private static void Show(Camera cam)
        {
            bool isPhysical = PhysicalHud;
            if ((isPhysical ? (Object)physical : legacy) == null && Time.unscaledTime >= nextLook)
            {
                nextLook = Time.unscaledTime + 2f;
                if (isPhysical) physical = Object.FindObjectOfType<PhysicalAllyInfo>();
                else legacy = Object.FindObjectOfType<AllyInfo>();
            }
            TMP_Text game = isPhysical
                ? (physical != null && physicalTag != null ? physicalTag(physical) : null)
                : (legacy != null && legacyTag != null ? legacyTag(legacy) : null);
            if (game != template)
            {
                Drop();
                template = game;
                if (game != null)
                    GameLook.Logged(isPhysical ? "wingman tags physical" : "wingman tags legacy", "wingman names are copies of the game's ally tag " +
                        (isPhysical ? "PhysicalAllyInfo" : "AllyInfo") + ".hoveredAllyInfo (" + game.fontSize.ToString("0.#") + " pt)");
            }
            if (template == null || template.transform.parent == null)
            {
                HideAll();
                return;
            }
            Aircraft tagged = template.enabled
                ? (isPhysical ? (physical != null && physicalAlly != null ? physicalAlly(physical) : null) : (legacy != null && legacyAlly != null ? legacyAlly(legacy) : null))
                : null;
            CombatHUD hud = CombatHUD.i;
            List<Unit> locked = hud != null ? hud.GetTargetList() : null;
            bool jammed = hud != null && hud.jamAccumulation != 0;
            float collimation = 0;
            if (isPhysical)
            {
                PhysicalHUDRoot root = PhysicalHUDRoot.i;
                collimation = root != null ? root.CollimationDistance : 0;
            }
            var seen = new HashSet<ulong>();
            foreach (KeyValuePair<Unit, ulong> kv in WingmanUnits.All)
            {
                if (!(kv.Key is Aircraft aircraft) || aircraft.disabled) continue;
                bool onScreen = TryMarker(aircraft, isPhysical, hud, out Vector3 localAt, out Vector2 screenAt);
                bool shows = WingmanTag.Shows(true, onScreen, locked != null && locked.Contains(aircraft), jammed, tagged == aircraft);
                if (!shows) continue;
                seen.Add(kv.Value);
                TMP_Text tag = Tag(kv.Value);
                if (tag == null) continue;
                Sync(tag);
                string text = WingmanTag.Text(NameOf(aircraft, kv.Value));
                if (tag.text != text) tag.text = text;
                Color c = Colour(aircraft);
                if (tag.color != c) tag.color = c;
                if (isPhysical) tag.transform.localPosition = CameraHelper.ScreenToCollimatedLocal(cam, screenAt, collimation);
                else tag.transform.localPosition = localAt;
                if (!tag.enabled) tag.enabled = true;
            }
            foreach (KeyValuePair<ulong, TMP_Text> kv in tags)
                if (!seen.Contains(kv.Key) && kv.Value != null && kv.Value.enabled) kv.Value.enabled = false;
            var wingmen = new HashSet<ulong>(WingmanUnits.All.Select(kv => kv.Value));
            foreach (ulong gone in tags.Keys.Where(id => !wingmen.Contains(id)).ToList())
            {
                if (tags[gone] != null) Object.Destroy(tags[gone].gameObject);
                tags.Remove(gone);
            }
        }

        /// <summary>
        /// Where the game would put its tag for this aircraft: the legacy marker image's localPosition (AllyInfo.LateUpdate),
        /// or the physical marker's screenPos (PhysicalAllyInfo.LateUpdate); false while the marker is not drawn on screen.
        /// </summary>
        private static bool TryMarker(Aircraft aircraft, bool isPhysical, CombatHUD hud, out Vector3 localAt, out Vector2 screenAt)
        {
            localAt = default;
            screenAt = default;
            if (isPhysical)
            {
                PhysicalHUDMarkerManager manager = PhysicalHUDMarkerManager.i;
                if (manager == null || !manager.TryGetMarker(aircraft, out PhysicalHUDMarkerManager.MarkerData d)) return false;
                screenAt = d.screenPos;
                return OnScreen(screenAt);
            }
            if (hud == null || !hud.TryGetMarker(aircraft, out HUDUnitMarker m) || m == null || m.image == null) return false;
            if (!m.image.enabled || !m.image.gameObject.activeInHierarchy) return false;
            Vector3 world = m.image.transform.position;
            localAt = m.image.transform.localPosition;
            return OnScreen(new Vector2(world.x, world.y));
        }

        private static bool OnScreen(Vector2 p) => p.x >= 0 && p.x <= Screen.width && p.y >= 0 && p.y <= Screen.height;

        /// <summary>The name the game's tag shows: the player's display name (PlayerNameContext.Other), else ours.</summary>
        private static string NameOf(Aircraft aircraft, ulong steamId)
        {
            try
            {
                Player p = aircraft.Player;
                if (p != null) return p.GetDisplayName(PlayerNameContext.Other);
            }
            catch
            {
                // The game's name is not there; the mod's below.
            }
            return GameContext.NameOf(steamId);
        }

        /// <summary>The wingman's marker colour: a ping colour while pinged (a wingman is of the own side: teal), else the wingman colour.</summary>
        internal static Color Colour(Unit unit)
        {
            Color c = PingLocks.IsPinged(unit) ? PingLocks.PingColour(friendly: true) : WingmanUnits.Colour;
            return new Color(c.r, c.g, c.b, 1f);
        }

        /// <summary>
        /// The game's own hover tag on a wingman: his marker colour and, while the switch is on, the name without the aircraft
        /// type like our copies. Switch off: the game's text. The game writes the text anew on every update.
        /// </summary>
        private static void Dress(TMP_Text tag, Aircraft ally)
        {
            if (ally == null || tag == null || !WingmanUnits.Contains(ally)) return;
            tag.color = Colour(ally);
            if (!Plugin.WingmanNames.Value || ally.Player == null) return;
            string text = WingmanTag.Text(ally.Player.GetDisplayName(PlayerNameContext.Other));
            if (text.Length > 0 && tag.text != text) tag.text = text;
        }

        /// <summary>A copy of the game's tag next to it (same parent), its scripts stripped, off until shown.</summary>
        private static TMP_Text Tag(ulong id)
        {
            if (tags.TryGetValue(id, out TMP_Text t) && t != null) return t;
            GameObject copy = GameLook.Clone(template.gameObject, template.transform.parent, "NO-Pings wingman tag " + id);
            t = copy.GetComponent<TMP_Text>();
            if (t == null)
            {
                Object.Destroy(copy);
                return null;
            }
            t.richText = false;
            t.raycastTarget = false;
            t.enabled = false;
            tags[id] = t;
            return t;
        }

        /// <summary>The game tag's size (hmdTextSize or the physical scaler), font, material and layout, every frame.</summary>
        private static void Sync(TMP_Text t)
        {
            if (t.font != template.font) t.font = template.font;
            if (template.fontSharedMaterial != null && t.fontSharedMaterial != template.fontSharedMaterial) t.fontSharedMaterial = template.fontSharedMaterial;
            if (Math.Abs(t.fontSize - template.fontSize) > 0.01f) t.fontSize = template.fontSize;
            if (t.alignment != template.alignment) t.alignment = template.alignment;
            if (t.fontStyle != template.fontStyle) t.fontStyle = template.fontStyle;
            t.transform.localRotation = template.transform.localRotation;
            t.transform.localScale = template.transform.localScale;
        }

        private static void HideAll()
        {
            foreach (TMP_Text t in tags.Values)
                if (t != null && t.enabled) t.enabled = false;
        }

        private static void Drop()
        {
            foreach (TMP_Text t in tags.Values)
                if (t != null) Object.Destroy(t.gameObject);
            tags.Clear();
        }

        [HarmonyPatch(typeof(AllyInfo), "UpdateAllyInfoOnHover")]
        internal static class LegacyHoverColour
        {
            /// <summary>The game's own tag on a wingman like our copies (Dress).</summary>
            private static void Postfix(AllyInfo __instance)
            {
                try
                {
                    Dress(legacyTag != null ? legacyTag(__instance) : null, legacyAlly != null ? legacyAlly(__instance) : null);
                }
                catch (Exception e)
                {
                    Warn(e);
                }
            }
        }

        [HarmonyPatch(typeof(PhysicalAllyInfo), "UpdateAllyInfoOnHover")]
        internal static class PhysicalHoverColour
        {
            private static void Postfix(PhysicalAllyInfo __instance)
            {
                try
                {
                    Dress(physicalTag != null ? physicalTag(__instance) : null, physicalAlly != null ? physicalAlly(__instance) : null);
                }
                catch (Exception e)
                {
                    Warn(e);
                }
            }
        }
    }
}
