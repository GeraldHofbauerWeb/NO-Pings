using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NOPings.Game
{
    // The building blocks of the mod's side-panel tabs (PNG on the left, WP on the right): dark bars in a column like the
    // game's side panels, the game's font, and the HUD tab's on/off colours (HUDOptions_ToggleButton.colorIsOn/Off).
    // Every element in a layout group gets a LayoutElement with a fixed height: a sprite-less image there is 0 high
    // otherwise (0.2.2), and a fixed-height group must not be flexible (0.2.4).
    internal static class TabUi
    {
        internal static Color OnColor = new Color(0.5f, 1f, 0.51f);
        internal static Color OffColor = new Color(0.5f, 0.5f, 0.5f);
        internal static readonly Color BarColor = new Color(0, 0, 0, 0.45f);

        /// <summary>The HUD tab's toggle colours, if it is there.</summary>
        internal static void HarvestColors()
        {
            HUDOptions hud = HUDOptions.i;
            HUDOptions_ToggleButton sample = null;
            if (hud != null && hud.listModes != null && hud.listModes.Count > 0) sample = hud.listModes[0];
            if (sample == null && hud != null && hud.buttonPrefab != null) sample = hud.buttonPrefab.GetComponent<HUDOptions_ToggleButton>();
            if (sample == null) return;
            var t = Traverse.Create(sample);
            OnColor = t.Field<Color>("colorIsOn").Value;
            OffColor = t.Field<Color>("colorIsOff").Value;
        }

        internal static GameObject Column(Transform parent, string name, float spacing = 5)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var layout = go.AddComponent<VerticalLayoutGroup>();
            layout.spacing = spacing;
            layout.childAlignment = TextAnchor.UpperLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            return go;
        }

        /// <summary>The whole screen's column, inset from the panel's edges.</summary>
        internal static GameObject Root(Transform content, string name)
        {
            GameObject root = Column(content, name);
            var rt = (RectTransform)root.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(14, 14);
            rt.offsetMax = new Vector2(-14, -14);
            return root;
        }

        internal static TextMeshProUGUI Label(Transform parent, string text, float size, float height)
        {
            TextMeshProUGUI t = Ui.Text(parent, "Label", size, TextAlignmentOptions.TopLeft, outline: false);
            t.text = text;
            t.color = Color.white;
            t.textWrappingMode = TextWrappingModes.Normal;
            var le = t.gameObject.AddComponent<LayoutElement>();
            le.minHeight = le.preferredHeight = height;
            le.flexibleHeight = 0;
            return t;
        }

        internal static void Spacer(Transform parent, float height)
        {
            var go = new GameObject("Spacer", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            LayoutElement le = go.AddComponent<LayoutElement>();
            le.minHeight = le.preferredHeight = height;
            le.flexibleHeight = 0;
        }

        /// <summary>A horizontal row of equal buttons (page tabs, the height group).</summary>
        internal static GameObject ButtonBar(Transform parent, string name, float height)
        {
            var bar = new GameObject(name, typeof(RectTransform));
            bar.transform.SetParent(parent, false);
            var h = bar.AddComponent<HorizontalLayoutGroup>();
            h.spacing = 4;
            h.childControlWidth = h.childControlHeight = true;
            h.childForceExpandWidth = true;
            h.childForceExpandHeight = true;
            LayoutElement size = bar.AddComponent<LayoutElement>();
            size.minHeight = size.preferredHeight = height;
            // A group that force-expands its children reports itself as flexible to the column around it; without a
            // flexible height of 0 the bar took all the free height of the screen (0.2.3).
            size.flexibleHeight = 0;
            return bar;
        }

        /// <summary>One button of a <see cref="ButtonBar"/>.</summary>
        internal static (Image bg, TextMeshProUGUI text) BarButton(Transform bar, string text, float height, float size, Action onClick)
        {
            var go = new GameObject("Button " + text, typeof(RectTransform));
            go.transform.SetParent(bar, false);
            var bg = go.AddComponent<Image>();
            bg.raycastTarget = true;
            var le = go.AddComponent<LayoutElement>();
            le.minHeight = le.preferredHeight = height;
            le.flexibleWidth = 1;
            le.flexibleHeight = 0;
            go.AddComponent<ClickRow>().OnClick = onClick;
            TextMeshProUGUI label = Ui.Text(go.transform, "Text", size, TextAlignmentOptions.Center, outline: false);
            label.text = text;
            Stretch(label.rectTransform, 2, -2);
            return (bg, label);
        }

        /// <summary>The chosen button of a bar: filled in the on colour with dark bold text; the others dark with grey text.</summary>
        internal static void Highlight((Image bg, TextMeshProUGUI text) button, bool on)
        {
            if (button.bg == null) return;
            button.bg.color = on ? new Color(OnColor.r, OnColor.g, OnColor.b, 0.85f) : BarColor;
            button.text.color = on ? new Color(0.05f, 0.05f, 0.05f, 1f) : OffColor;
            button.text.fontStyle = on ? FontStyles.Bold : FontStyles.Normal;
        }

        /// <summary>A clickable row: a dark bar with the text on the left and a state text (ON/OFF) on the right.</summary>
        internal static GameObject Row(Transform parent, string text, out TextMeshProUGUI state, Action onClick, float height = 30)
        {
            GameObject go = Bar(parent, "Row " + text, height);
            go.AddComponent<ClickRow>().OnClick = onClick;
            TextMeshProUGUI label = Ui.Text(go.transform, "Text", 15, TextAlignmentOptions.MidlineLeft, outline: false);
            label.text = text;
            label.color = Color.white;
            Stretch(label.rectTransform, 10, -60);
            state = Ui.Text(go.transform, "State", 15, TextAlignmentOptions.MidlineRight, outline: false);
            Stretch(state.rectTransform, 10, -10);
            return go;
        }

        /// <summary>A row that switches a config value; <paramref name="refreshers"/> gets its ON/OFF update.</summary>
        internal static void Toggle(Transform parent, string text, ConfigEntry<bool> entry, List<Action> refreshers, Action changed)
        {
            TextMeshProUGUI state = null;
            Row(parent, text, out state, () =>
            {
                entry.Value = !entry.Value;
                changed?.Invoke();
            });
            refreshers.Add(() =>
            {
                state.text = entry.Value ? "ON" : "OFF";
                state.color = entry.Value ? OnColor : OffColor;
            });
        }

        /// <summary>A row with the value between two arrows that step through <paramref name="steps"/>.</summary>
        internal static void Stepper(Transform parent, string text, double[] steps, Func<double> get, Action<double> set, Func<double, string> format,
            List<Action> refreshers, Action changed)
        {
            GameObject go = Bar(parent, "Stepper " + text, 30);
            TextMeshProUGUI label = Ui.Text(go.transform, "Text", 15, TextAlignmentOptions.MidlineLeft, outline: false);
            label.text = text;
            Place(label.rectTransform, 0, 0.55f, 10, 0);
            TextMeshProUGUI value = Ui.Text(go.transform, "Value", 15, TextAlignmentOptions.Center, outline: false);
            Place(value.rectTransform, 0.55f, 1, 26, -26);
            Image down = IconButton(go.transform, "Down", Ui.Arrow, 180, () => Step(-1));
            Place(down.rectTransform, 0.55f, 0.55f, 2, 26);
            Image up = IconButton(go.transform, "Up", Ui.Arrow, 0, () => Step(1));
            Place(up.rectTransform, 1, 1, -26, -2);

            void Step(int direction)
            {
                double next = NOPings.Core.Stepper.Step(steps, get(), direction);
                if (Math.Abs(next - get()) < 1e-6) return;
                set(next);
                changed?.Invoke();
            }

            refreshers.Add(() =>
            {
                double v = get();
                value.text = format(v);
                down.color = NOPings.Core.Stepper.AtStart(steps, v) ? OffColor : Color.white;
                up.color = NOPings.Core.Stepper.AtEnd(steps, v) ? OffColor : Color.white;
            });
        }

        /// <summary>A dark bar of a fixed height in a column; its image takes the clicks.</summary>
        internal static GameObject Bar(Transform parent, string name, float height)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var bg = go.AddComponent<Image>();
            bg.color = BarColor;
            bg.raycastTarget = true;
            var le = go.AddComponent<LayoutElement>();
            le.minHeight = le.preferredHeight = height;
            le.flexibleHeight = 0;
            return go;
        }

        /// <summary>A small clickable picture (arrow, cross, box) inside a row; it takes the click before the row.</summary>
        internal static Image IconButton(Transform parent, string name, Sprite sprite, float angle, Action onClick)
        {
            Image image = Ui.Image(parent, name, sprite, Vector2.zero);
            image.raycastTarget = true;
            image.preserveAspect = true;
            image.rectTransform.localEulerAngles = new Vector3(0, 0, angle);
            image.gameObject.AddComponent<ClickRow>().OnClick = onClick;
            return image;
        }

        /// <summary>Horizontal anchors from <paramref name="from"/> to <paramref name="to"/> with pixel offsets, full height.</summary>
        internal static void Place(RectTransform rt, float from, float to, float left, float right)
        {
            rt.anchorMin = new Vector2(from, 0);
            rt.anchorMax = new Vector2(to, 1);
            rt.offsetMin = new Vector2(left, 3);
            rt.offsetMax = new Vector2(right, -3);
        }

        internal static void Stretch(RectTransform rt, float left, float right)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, 0);
            rt.offsetMax = new Vector2(right, 0);
        }

        /// <summary>The game's distance reading in the player's unit system (UnitConverter.DistanceReading: km/m or nm/yd,
        /// 0.35 IL), so the mod's texts match the game's; the mod's own label only if that fails.</summary>
        internal static string DistanceText(double metres)
        {
            try { return UnitConverter.DistanceReading((float)metres); }
            catch { return NOPings.Core.Distance.Label(metres); }
        }

        /// <summary>The game's altitude reading (m or ft).</summary>
        internal static string AltitudeText(double metres)
        {
            try { return UnitConverter.AltitudeReading((float)metres); }
            catch { return ((int)metres) + "m"; }
        }

        internal static bool Imperial => PlayerSettings.unitSystem == PlayerSettings.UnitSystem.Imperial;

        /// <summary>Calls back on a left click; the element's image is the raycast target.</summary>
        internal sealed class ClickRow : MonoBehaviour, IPointerClickHandler
        {
            internal Action OnClick;

            public void OnPointerClick(PointerEventData eventData)
            {
                if (eventData.button != PointerEventData.InputButton.Left) return;
                try { OnClick?.Invoke(); }
                catch (Exception e) { Plugin.Log.LogError("NO-Pings tab: " + e); }
            }
        }
    }
}
