using System;
using System.Collections.Generic;
using HarmonyLib;
using NOPings.Core;
using NuclearOption.PhysicalHUD;
using TMPro;
using UnityEngine;

namespace NOPings.Game
{
    // Phase 14 (2a, Seb 2026-12-21: our labels came out about three times the lock text): every cockpit ping label is a
    // copy of the game's own lock text, a sibling of it on the same HUD, so size, font, material and the text-size
    // setting are the game's (0.35 IL):
    // - legacy HUD: CombatHUD.targetInfo, a TextMeshProUGUI on the HUD canvas; RefreshSettings sizes it to
    //   (int)PlayerSettings.hmdTextSize in that canvas's units, ShowTargetInfo puts it at the marker image's position (or
    //   the unit's screen point) and writes "[player]\ncode\n\n\nrange";
    // - physical HUD: PhysicalHMDCenter.targetInfo, a 3D TextMeshPro sized by PhysicalTextScaler; UpdateTargetInfo puts it
    //   at CameraHelper.ScreenToCollimatedLocal(camera, the marker's screen position, PhysicalHUDRoot.CollimationDistance)
    //   and writes the same text.
    // The copies take the game text's size, font and material every frame (so a settings change applies at once), the
    // ping's text and colour, and the place the overlay gives. (2e) Within a small area around a shown label (scaled
    // with the label size) only the newest ping's label shows (Core.LabelSpread); the markers keep their colours.
    internal static class HudLabels
    {
        private static readonly AccessTools.FieldRef<CombatHUD, TextMeshProUGUI> legacyInfo = Ref<CombatHUD, TextMeshProUGUI>("targetInfo");
        private static readonly AccessTools.FieldRef<PhysicalHMDCenter, TextMeshPro> physicalInfo = Ref<PhysicalHMDCenter, TextMeshPro>("targetInfo");

        private struct Request
        {
            public Vector2 Screen;
            public string Text;
            public Color Colour;
            public double Created;
            public int Rank;
        }

        private static readonly List<Request> requests = new List<Request>();
        private static readonly List<LabelSpot> spots = new List<LabelSpot>();
        private static readonly List<TMP_Text> pool = new List<TMP_Text>();
        private static TMP_Text template;
        private static bool physical;
        private static bool warned;

        private static AccessTools.FieldRef<T, F> Ref<T, F>(string name) where F : class
        {
            try { return AccessTools.FieldRefAccess<T, F>(name); }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("HUD labels: " + typeof(T).Name + "." + name + " not found (" + e.Message + "); the overlay's own labels.");
                return null;
            }
        }

        private static void Warn(Exception e)
        {
            if (warned) return;
            warned = true;
            Plugin.Log.LogWarning("HUD labels failed, the overlay's own labels stand in: " + e.Message);
        }

        /// <summary>The game's lock text of the HUD in use, or null.</summary>
        private static TMP_Text Find(out bool isPhysical)
        {
            isPhysical = HudText.PhysicalHud;
            if (isPhysical)
            {
                PhysicalHMDCenter centre = PhysicalHMDCenter.i;
                return centre != null && physicalInfo != null ? physicalInfo(centre) : null;
            }
            CombatHUD hud = CombatHUD.i;
            return hud != null && legacyInfo != null ? legacyInfo(hud) : null;
        }

        /// <summary>Starts a frame's labels; false while the game's lock text is not there (the overlay draws its own).</summary>
        internal static bool Begin()
        {
            requests.Clear();
            if (warned) return false;
            try
            {
                TMP_Text t = Find(out bool isPhysical);
                if (t != template || isPhysical != physical)
                {
                    Drop();
                    template = t;
                    physical = isPhysical;
                    if (t != null)
                        GameLook.Logged(isPhysical ? "hud labels physical" : "hud labels legacy",
                            "ping labels are copies of the game's lock text " + (isPhysical ? "PhysicalHMDCenter.targetInfo" : "CombatHUD.targetInfo") +
                            " (" + t.fontSize.ToString("0.#") + " pt, font " + (t.font != null ? t.font.name : "none") + ")");
                }
                return template != null && template.transform.parent != null;
            }
            catch (Exception e)
            {
                Warn(e);
                return false;
            }
        }

        /// <summary>A label for this frame at a screen point (pixels), newest pings first when they crowd (2e).</summary>
        /// <param name="rank">Phase 24: 1 for a commander mark, which keeps its label over player marks near it.</param>
        internal static void Add(Vector2 screen, string text, Color colour, double created, int rank = 0) =>
            requests.Add(new Request { Screen = screen, Text = text ?? "", Colour = colour, Created = created, Rank = rank });

        /// <summary>The game lock text's size on screen in pixels (the 2e area and the edge clamp follow it).</summary>
        internal static float ScreenSize(Camera cam)
        {
            if (template == null) return 14f;
            try
            {
                if (!physical) return Mathf.Max(4f, template.fontSize * Mathf.Abs(template.transform.lossyScale.y));
                if (cam == null) return 14f;
                // A 3D TextMeshPro's line is fontSize / 10 of its units high; projected, that is its size on screen.
                Transform t = template.transform;
                float h = template.fontSize * 0.1f * Mathf.Abs(t.lossyScale.y);
                Vector3 a = cam.WorldToScreenPoint(t.position), b = cam.WorldToScreenPoint(t.position + t.up * h);
                float px = Mathf.Abs(b.y - a.y);
                return float.IsNaN(px) || px < 4f || px > 200f ? 14f : px;
            }
            catch
            {
                return 14f;
            }
        }

        /// <summary>Shows this frame's labels (2e applied) and hides the copies left over.</summary>
        internal static void End(Camera cam)
        {
            int used = 0;
            try
            {
                if (template != null && template.transform.parent != null)
                {
                    float size = ScreenSize(cam);
                    spots.Clear();
                    foreach (Request r in requests) spots.Add(new LabelSpot(r.Screen.x, r.Screen.y, r.Created, r.Rank));
                    bool[] shown = LabelSpread.Shown(spots, size);
                    float collimation = 0;
                    if (physical)
                    {
                        PhysicalHUDRoot root = PhysicalHUDRoot.i;
                        collimation = root != null ? root.CollimationDistance : 0;
                    }
                    for (int i = 0; i < requests.Count; i++)
                    {
                        if (!shown[i]) continue;
                        TMP_Text t = Get(used++);
                        if (t == null) break;
                        Show(t, requests[i], cam, collimation);
                    }
                }
            }
            catch (Exception e)
            {
                Warn(e);
            }
            for (int j = used; j < pool.Count; j++)
                if (pool[j] != null && pool[j].enabled) pool[j].enabled = false;
        }

        /// <summary>Hides every copy (no labels this frame).</summary>
        internal static void Hide()
        {
            requests.Clear();
            foreach (TMP_Text t in pool)
                if (t != null && t.enabled) t.enabled = false;
        }

        private static TMP_Text Get(int index)
        {
            while (pool.Count <= index)
            {
                GameObject copy = GameLook.Clone(template.gameObject, template.transform.parent, "NO-Pings label " + pool.Count);
                TMP_Text t = copy.GetComponent<TMP_Text>();
                if (t == null) return null;
                t.richText = false;
                t.raycastTarget = false;
                t.enabled = false;
                pool.Add(t);
            }
            return pool[index];
        }

        private static void Show(TMP_Text t, Request r, Camera cam, float collimation)
        {
            // The game's text as it is now: size (the setting), font, material, layout.
            if (t.font != template.font) t.font = template.font;
            if (template.fontSharedMaterial != null && t.fontSharedMaterial != template.fontSharedMaterial) t.fontSharedMaterial = template.fontSharedMaterial;
            if (Math.Abs(t.fontSize - template.fontSize) > 0.01f) t.fontSize = template.fontSize;
            if (t.alignment != template.alignment) t.alignment = template.alignment;
            if (t.fontStyle != template.fontStyle) t.fontStyle = template.fontStyle;
            Transform tt = t.transform, model = template.transform;
            tt.localRotation = model.localRotation;
            tt.localScale = model.localScale;
            if (physical)
            {
                if (cam != null) tt.localPosition = CameraHelper.ScreenToCollimatedLocal(cam, r.Screen, collimation);
            }
            else tt.position = new Vector3(r.Screen.x, r.Screen.y, model.position.z);
            if (t.text != r.Text) t.text = r.Text;
            if (t.color != r.Colour) t.color = r.Colour;
            if (!t.enabled) t.enabled = true;
        }

        private static void Drop()
        {
            foreach (TMP_Text t in pool)
                if (t != null) UnityEngine.Object.Destroy(t.gameObject);
            pool.Clear();
        }
    }
}
