using System;
using HarmonyLib;
using TMPro;
using UnityEngine;
using Object = UnityEngine.Object;

namespace NOPings.Game
{
    // The game's HUD text style for the cockpit overlay's labels (0.3.3, Gerry: "the labels are barely visible"; the HUD's
    // own texts read well over any ground). Taken from the legacy HUD's target text (CombatHUD.targetText, the text the
    // game puts at the off-screen target arrow's tail), else its climb-rate readout (Climbrate.climbRate, the "fpm"
    // line): the TMP font, a copy of its material (outline or glow as the game set them, face colour white so the
    // label's own colour shows) and its size on screen. The physical HUD's texts are 3D TextMeshPro with HUD shaders,
    // not usable on a screen canvas. Without a HUD text the labels keep the mod's font with a strong dark outline.
    internal static class HudText
    {
        private static readonly AccessTools.FieldRef<CombatHUD, TextMeshProUGUI> targetText = AccessTools.FieldRefAccess<CombatHUD, TextMeshProUGUI>("targetText");
        private static readonly AccessTools.FieldRef<Climbrate, TextMeshProUGUI> climbRate = AccessTools.FieldRefAccess<Climbrate, TextMeshProUGUI>("climbRate");

        private static TMP_FontAsset font;
        private static Material material;
        /// <summary>The HUD text's font size in screen pixels.</summary>
        private static float pixelSize;
        private static bool failed;

        internal static bool Ready => font != null && material != null;

        /// <summary>Finds a HUD text and copies its style; true once it is there.</summary>
        internal static bool TryResolve()
        {
            if (Ready) return true;
            if (failed) return false;
            try
            {
                TextMeshProUGUI sample = null;
                string from = null;
                if (CombatHUD.i != null)
                {
                    sample = targetText(CombatHUD.i);
                    from = "CombatHUD.targetText";
                }
                if (Usable(sample) == false)
                {
                    Climbrate climb = Object.FindObjectOfType<Climbrate>(true);
                    sample = climb != null ? climbRate(climb) : null;
                    from = "Climbrate.climbRate";
                }
                if (!Usable(sample)) return false;
                font = sample.font;
                material = new Material(sample.fontSharedMaterial) { name = "NO-Pings HUD text (" + sample.fontSharedMaterial.name + ")" };
                material.hideFlags = HideFlags.HideAndDontSave;
                Color face = material.HasProperty(ShaderUtilities.ID_FaceColor) ? material.GetColor(ShaderUtilities.ID_FaceColor) : Color.white;
                if (material.HasProperty(ShaderUtilities.ID_FaceColor)) material.SetColor(ShaderUtilities.ID_FaceColor, Color.white);
                float outline = material.HasProperty(ShaderUtilities.ID_OutlineWidth) ? material.GetFloat(ShaderUtilities.ID_OutlineWidth) : 0f;
                bool underlay = material.IsKeywordEnabled(ShaderUtilities.Keyword_Underlay);
                bool glow = material.IsKeywordEnabled(ShaderUtilities.Keyword_Glow);
                // Readable over any ground needs an edge: if the game's material has none, the copy gets the mod's.
                if (outline <= 0.01f && !underlay && !glow && material.HasProperty(ShaderUtilities.ID_OutlineWidth))
                {
                    material.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.25f);
                    material.SetColor(ShaderUtilities.ID_OutlineColor, new Color(0, 0, 0, 0.9f));
                    material.EnableKeyword(ShaderUtilities.Keyword_Outline);
                }
                float lossy = Mathf.Abs(sample.rectTransform.lossyScale.y);
                pixelSize = sample.fontSize * lossy;
                if (float.IsNaN(pixelSize) || pixelSize < 9f || pixelSize > 60f) pixelSize = 18f * Screen.height / 1080f;
                Plugin.Log.LogInfo("Cockpit overlay: labels in the HUD's text style from " + from + " (font " + font.name + ", material " +
                                   sample.fontSharedMaterial.name + ", shader " + material.shader.name + ", face " + face + ", outline " +
                                   outline.ToString("0.###") + (underlay ? ", underlay" : "") + (glow ? ", glow" : "") + ", " +
                                   pixelSize.ToString("0.#") + " px).");
                return true;
            }
            catch (Exception e)
            {
                failed = true;
                Plugin.Log.LogWarning("Cockpit overlay: the HUD's text style is not reachable (" + e.Message + "); the mod's outlined text stands in.");
                return false;
            }
        }

        private static bool Usable(TextMeshProUGUI t) => t != null && t.font != null && t.fontSharedMaterial != null;

        /// <summary>
        /// Gives a label the HUD style, at the HUD text's size for a parent scaled by <paramref name="parentScale"/>; else
        /// the mod's fallback: bold with a strong dark outline and a white face, so its own colour shows.
        /// </summary>
        internal static void Apply(TextMeshProUGUI label, float parentScale)
        {
            if (Ready)
            {
                label.font = font;
                label.fontSharedMaterial = material;
                label.fontSize = pixelSize / Mathf.Max(0.01f, parentScale);
                return;
            }
            label.fontStyle = FontStyles.Bold;
            if (label.fontSharedMaterial == null) return;
            // Setting these makes the text's own material instance; it works on an active text only (Ui.Text).
            if (!label.gameObject.activeInHierarchy) return;
            label.faceColor = Color.white;
            label.outlineWidth = 0.3f;
            label.outlineColor = new Color32(0, 0, 0, 255);
        }
    }
}
