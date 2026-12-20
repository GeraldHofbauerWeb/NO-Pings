using System;
using HarmonyLib;
using TMPro;
using UnityEngine;
using Object = UnityEngine.Object;

namespace NOPings.Game
{
    // The game's HUD text style for the cockpit overlay's labels. The model is the objective marker's label (0.3.6, Gerry:
    // ours must match "Capture Airstrip 9.1nm" in size and brightness): ObjectiveOverlay.objectiveInfo, a TMP text that
    // ObjectiveOverlay.Initialize moves into the HUD's icon layer and UpdateOverlay sizes to (int)
    // PlayerSettings.overlayTextSize (0.35 IL; CombatHUD.RefreshSettings gives the target text the same size).
    // - Font and material: from the objective overlay prefab (CombatHUD.objectiveOverlay.overlayPrefab), else the target
    //   text (CombatHUD.targetText), else the climb-rate readout (Climbrate.climbRate). The material is copied, so the
    //   game's texts stay untouched; the copy gets a white face and a dark outline, glow and underlay, so the label shows
    //   its marker's colour at full brightness and keeps its edge over any ground.
    // - Size: overlayTextSize in the HUD icon layer's units, read live, so the game's text-size setting applies.
    // The physical HUD's texts are 3D TextMeshPro with HUD shaders, not usable on a screen canvas.
    internal static class HudText
    {
        private static readonly AccessTools.FieldRef<CombatHUD, ObjectiveOverlayManager> objectiveOverlay =
            AccessTools.FieldRefAccess<CombatHUD, ObjectiveOverlayManager>("objectiveOverlay");
        private static readonly AccessTools.FieldRef<ObjectiveOverlayManager, ObjectiveOverlay> overlayPrefab =
            AccessTools.FieldRefAccess<ObjectiveOverlayManager, ObjectiveOverlay>("overlayPrefab");
        private static readonly AccessTools.FieldRef<ObjectiveOverlayManager, Transform> overlayLayer =
            AccessTools.FieldRefAccess<ObjectiveOverlayManager, Transform>("iconLayer");
        private static readonly AccessTools.FieldRef<ObjectiveOverlay, TMPro.TextMeshProUGUI> objectiveInfo =
            AccessTools.FieldRefAccess<ObjectiveOverlay, TextMeshProUGUI>("objectiveInfo");
        private static readonly AccessTools.FieldRef<CombatHUD, TextMeshProUGUI> targetText = AccessTools.FieldRefAccess<CombatHUD, TextMeshProUGUI>("targetText");
        private static readonly AccessTools.FieldRef<Climbrate, TextMeshProUGUI> climbRate = AccessTools.FieldRefAccess<Climbrate, TextMeshProUGUI>("climbRate");

        private static TMP_FontAsset font;
        private static Material material;
        private static FontStyles style;
        private static FontWeight weight;
        /// <summary>Whether the style comes from the objective label itself (else a stand-in, shown bold).</summary>
        private static bool fromObjective;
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
                CombatHUD hud = CombatHUD.i;
                if (hud != null)
                {
                    ObjectiveOverlayManager manager = objectiveOverlay(hud);
                    ObjectiveOverlay prefab = manager != null ? overlayPrefab(manager) : null;
                    sample = prefab != null ? objectiveInfo(prefab) : null;
                    from = "ObjectiveOverlay.objectiveInfo";
                    if (!Usable(sample))
                    {
                        sample = targetText(hud);
                        from = "CombatHUD.targetText";
                    }
                }
                if (!Usable(sample))
                {
                    Climbrate climb = Object.FindObjectOfType<Climbrate>(true);
                    sample = climb != null ? climbRate(climb) : null;
                    from = "Climbrate.climbRate";
                }
                if (!Usable(sample)) return false;
                Material source = sample.fontSharedMaterial;
                font = sample.font;
                // Gerry (2026-12-20): the objective labels look bold; copy what the game set rather than guess.
                fromObjective = from == "ObjectiveOverlay.objectiveInfo";
                style = fromObjective ? sample.fontStyle : sample.fontStyle | FontStyles.Bold;
                weight = sample.fontWeight;
                string before = Describe(source);
                // 0.3.8: the objective label's material is additive ("Brass Mono Regular Thicker Additive", shader
                // "TextMeshPro/Distance Field Additive"): it only adds light, so a label vanishes over bright ground or sky.
                // Same font, size and thickness (its face dilate), but drawn with a normal alpha-blended distance-field
                // material and a dark outline and underlay, so it reads over bright and dark ground alike.
                Material basis = source;
                string drawnWith = "the game's material";
                if (IsAdditive(source))
                {
                    if (font.material != null && !IsAdditive(font.material))
                    {
                        basis = font.material;
                        drawnWith = "the font's own material " + font.material.name;
                    }
                    else
                    {
                        Shader normal = NormalDistanceField();
                        if (normal == null) throw new InvalidOperationException("no alpha-blended TextMeshPro distance-field shader");
                        basis = new Material(source) { shader = normal };
                        drawnWith = "the game's material on " + normal.name;
                    }
                }
                material = new Material(basis) { name = "NO-Pings HUD text (" + source.name + ")", hideFlags = HideFlags.HideAndDontSave };
                // The "Thicker" look of the game's preset: its face dilate, plus half the outline width, because TMP
                // centres the outline on the glyph's edge and its inner half would thin the face.
                const float outlineWidth = 0.18f;
                if (source.HasProperty(ShaderUtilities.ID_FaceDilate) && material.HasProperty(ShaderUtilities.ID_FaceDilate))
                    material.SetFloat(ShaderUtilities.ID_FaceDilate, source.GetFloat(ShaderUtilities.ID_FaceDilate) + outlineWidth / 2);
                // Full brightness in the label's own colour, with dark edges only.
                SetColour(ShaderUtilities.ID_FaceColor, Color.white);
                if (material.HasProperty(ShaderUtilities.ID_OutlineWidth))
                {
                    material.SetFloat(ShaderUtilities.ID_OutlineWidth, outlineWidth);
                    SetColour(ShaderUtilities.ID_OutlineColor, new Color(0, 0, 0, 1));
                    material.EnableKeyword(ShaderUtilities.Keyword_Outline);
                }
                if (material.HasProperty(ShaderUtilities.ID_UnderlayColor))
                {
                    material.EnableKeyword(ShaderUtilities.Keyword_Underlay);
                    SetColour(ShaderUtilities.ID_UnderlayColor, new Color(0, 0, 0, 0.6f));
                    SetFloat(ShaderUtilities.ID_UnderlayDilate, 0.2f);
                    SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0.45f);
                    SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0f);
                    SetFloat(ShaderUtilities.ID_UnderlayOffsetY, 0f);
                }
                material.DisableKeyword(ShaderUtilities.Keyword_Glow);
                // 0.3.9: TMP scales dilate and outline by ratios stored on the material (_ScaleRatio_A ...), clamped to the
                // atlas's distance range. The copy still carried the additive preset's ratios (no outline), so the new
                // outline ran past that range and the glyphs came out dark with a coloured rim. Recompute them, as TMP's
                // own material editor does, with the ratios switched on.
                material.DisableKeyword(ShaderUtilities.Keyword_Ratios);
                ShaderUtilities.UpdateShaderRatios(material);
                string after = Describe(material) + ", keywords [" + string.Join(" ", material.shaderKeywords) + "]";
                Plugin.Log.LogInfo("Cockpit overlay: labels in the HUD's text style from " + from + " (object " + sample.name + ", fontStyle " +
                                   sample.fontStyle + ", fontWeight " + sample.fontWeight + ", font " + font.name + ", material " + source.name +
                                   ", shader " + source.shader.name + "; game's " + before + "; drawn with " + drawnWith + ", shader " +
                                   material.shader.name + ", now " + after + "; overlayTextSize " +
                                   PlayerSettings.overlayTextSize.ToString("0.#") + ", " + PixelSize.ToString("0.#") + " px on screen" +
                                   (fromObjective ? "" : "; bold, as the objective label is not reachable") + ").");
                return true;
            }
            catch (Exception e)
            {
                failed = true;
                Plugin.Log.LogWarning("Cockpit overlay: the HUD's text style is not reachable (" + e.Message + "); the mod's outlined text stands in.");
                return false;
            }
        }

        private static void SetColour(int id, Color c)
        {
            if (material.HasProperty(id)) material.SetColor(id, c);
        }

        private static void SetFloat(int id, float v)
        {
            if (material.HasProperty(id)) material.SetFloat(id, v);
        }

        private static bool IsAdditive(Material m) =>
            m != null && m.shader != null && m.shader.name.IndexOf("Additive", StringComparison.OrdinalIgnoreCase) >= 0;

        /// <summary>The alpha-blended TextMeshPro distance-field shader: by name, else from a loaded material that uses it.</summary>
        private static Shader NormalDistanceField()
        {
            Shader s = Shader.Find("TextMeshPro/Distance Field");
            if (s != null) return s;
            foreach (Material m in Resources.FindObjectsOfTypeAll<Material>())
                if (m != null && m.shader != null && m.shader.name.StartsWith("TextMeshPro/", StringComparison.Ordinal) && m.shader.name.Contains("Distance Field") &&
                    !IsAdditive(m))
                    return m.shader;
            return null;
        }

        private static string Describe(Material m)
        {
            string Col(int id) => m.HasProperty(id) ? "#" + ColorUtility.ToHtmlStringRGBA(m.GetColor(id)) : "-";
            string Num(int id) => m.HasProperty(id) ? m.GetFloat(id).ToString("0.###") : "-";
            return "face " + Col(ShaderUtilities.ID_FaceColor) + ", dilate " + Num(ShaderUtilities.ID_FaceDilate) + ", outline " +
                   Num(ShaderUtilities.ID_OutlineWidth) + " " + Col(ShaderUtilities.ID_OutlineColor) + ", softness " + Num(ShaderUtilities.ID_OutlineSoftness) +
                   ", ratios " + Num(ShaderUtilities.ID_ScaleRatio_A) + "/" + Num(ShaderUtilities.ID_ScaleRatio_B) + "/" + Num(ShaderUtilities.ID_ScaleRatio_C) +
                   (m.IsKeywordEnabled(ShaderUtilities.Keyword_Glow) ? ", glow " + Col(ShaderUtilities.ID_GlowColor) : "") +
                   (m.IsKeywordEnabled(ShaderUtilities.Keyword_Underlay)
                       ? ", underlay " + Col(ShaderUtilities.ID_UnderlayColor) + " offset " + Num(ShaderUtilities.ID_UnderlayOffsetX) + "/" +
                         Num(ShaderUtilities.ID_UnderlayOffsetY) + " dilate " + Num(ShaderUtilities.ID_UnderlayDilate) + " softness " +
                         Num(ShaderUtilities.ID_UnderlaySoftness)
                       : "");
        }

        private static bool Usable(TextMeshProUGUI t) => t != null && t.font != null && t.fontSharedMaterial != null;

        /// <summary>Screen pixels per HUD layer unit: the objective overlays' icon layer, else the 1080p factor.</summary>
        private static float HudScale
        {
            get
            {
                try
                {
                    CombatHUD hud = CombatHUD.i;
                    ObjectiveOverlayManager manager = hud != null ? objectiveOverlay(hud) : null;
                    Transform layer = manager != null ? overlayLayer(manager) : null;
                    float s = layer != null ? Mathf.Abs(layer.lossyScale.y) : 0f;
                    if (s > 0.05f && s < 20f) return s;
                }
                catch
                {
                    // The fallback below.
                }
                return Screen.height / 1080f;
            }
        }

        /// <summary>The objective label's size on screen: (int) PlayerSettings.overlayTextSize in HUD layer units.</summary>
        internal static float PixelSize
        {
            get
            {
                float size = (int)PlayerSettings.overlayTextSize;
                if (size < 6f) size = 18f;
                return Mathf.Clamp(size * HudScale, 9f, 90f);
            }
        }

        /// <summary>
        /// Gives a label the HUD style at the objective label's size for a parent scaled by <paramref name="parentScale"/>;
        /// else the mod's fallback: bold, a white face and a strong black outline, so its own colour shows.
        /// </summary>
        internal static void Apply(TextMeshProUGUI label, float parentScale)
        {
            if (Ready)
            {
                label.font = font;
                label.fontSharedMaterial = material;
                label.fontStyle = style;
                label.fontWeight = weight;
                label.fontSize = PixelSize / Mathf.Max(0.01f, parentScale);
                return;
            }
            label.fontStyle = FontStyles.Bold;
            label.fontSize = PixelSize / Mathf.Max(0.01f, parentScale);
            if (label.fontSharedMaterial == null || !label.gameObject.activeInHierarchy) return;
            // These make the text's own material instance; that works on an active text only (Ui.Text).
            label.faceColor = Color.white;
            label.outlineWidth = 0.3f;
            label.outlineColor = new Color32(0, 0, 0, 255);
        }
    }
}
