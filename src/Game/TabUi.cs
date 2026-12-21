using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;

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

        /// <summary>
        /// A list that scrolls like the game's target list (Gerry, 2026-12-20: "scrollable, not '+n more'"): as high as its
        /// rows up to <c>visibleRows</c>, beyond that the mouse wheel or the thin bar on the right moves it. Rows go into
        /// <see cref="Content"/>; <see cref="Fit"/> takes the number of rows in use after each refresh.
        /// </summary>
        internal sealed class ScrollList
        {
            internal GameObject Go;
            internal RectTransform Content;
            internal ScrollRect Scroll;
            internal LayoutElement Layout;
            internal int VisibleRows;
            internal float RowHeight, Spacing;
            /// <summary>Phase 7: a copy of the TGT list box adds its frame (outline, padding) to the height, and its top padding.</summary>
            internal float Extra, Top;
            /// <summary>The box takes the rest of the screen and stays when empty (phase 10/11, the TGT list's way).</summary>
            internal bool Fill;
            private int rows;

            /// <summary>Fill mode: at least <paramref name="minRows"/> rows high, flexible, always there.</summary>
            internal void SetFill(int minRows)
            {
                Fill = true;
                float least = Math.Max(1, minRows) * RowHeight + (Math.Max(1, minRows) - 1) * Spacing + Extra;
                Layout.minHeight = least;
                Layout.preferredHeight = least;
                Layout.flexibleHeight = 1;
                if (!Go.activeSelf) Go.SetActive(true);
            }

            internal void Fit(int count)
            {
                rows = count;
                if (Fill) return;
                bool any = count > 0;
                if (Go.activeSelf != any) Go.SetActive(any);
                int shown = Math.Min(count, VisibleRows);
                float height = shown <= 0 ? 0 : shown * RowHeight + (shown - 1) * Spacing + Extra;
                if (Math.Abs(Layout.preferredHeight - height) > 0.5f) Layout.minHeight = Layout.preferredHeight = height;
            }

            /// <summary>Scrolls just far enough that row <paramref name="index"/> is in view.</summary>
            internal void Reveal(int index)
            {
                if (index < 0 || (!Fill && rows <= VisibleRows)) return;
                // New rows get their size in the next layout pass, after ScrollRect.LateUpdate would clamp the position.
                LayoutRebuilder.ForceRebuildLayoutImmediate(Content);
                if (Go.transform.parent is RectTransform column) LayoutRebuilder.ForceRebuildLayoutImmediate(column);
                float step = RowHeight + Spacing;
                float view = VisibleRows * RowHeight + (VisibleRows - 1) * Spacing;
                RectTransform viewport = Scroll != null ? Scroll.viewport : null;
                if (Fill && viewport != null && viewport.rect.height > 1) view = viewport.rect.height - Top;
                float top = Top + index * step, bottom = top + RowHeight;
                float y = Content.anchoredPosition.y;
                if (top < y) y = top;
                else if (bottom > y + view) y = bottom - view;
                else return;
                float max = Math.Max(0, Top + rows * step - Spacing - view);
                Content.anchoredPosition = new Vector2(Content.anchoredPosition.x, Math.Max(0, Math.Min(max, y)));
            }
        }

        internal static ScrollList ScrollingList(Transform parent, string name, int visibleRows, float rowHeight, float spacing)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var le = go.AddComponent<LayoutElement>();
            le.minHeight = le.preferredHeight = 0;
            le.flexibleHeight = 0;
            var scroll = go.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            // On from the start: ScrollRect.verticalScrollbar's setter hooks the bar up only while vertical is on (0.5.1,
            // Gerry: dragging the bar moved the bar, not the list). A list that fits cannot move anyway (Clamped).
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.inertia = false;
            scroll.scrollSensitivity = rowHeight + spacing;

            // The viewport clips the rows; its clear image takes the mouse wheel between them.
            var viewport = new GameObject("Viewport", typeof(RectTransform));
            viewport.transform.SetParent(go.transform, false);
            var vrt = (RectTransform)viewport.transform;
            vrt.anchorMin = Vector2.zero;
            vrt.anchorMax = Vector2.one;
            vrt.pivot = new Vector2(0, 1);
            vrt.offsetMin = vrt.offsetMax = Vector2.zero;
            viewport.AddComponent<RectMask2D>();
            var hit = viewport.AddComponent<Image>();
            hit.color = new Color(0, 0, 0, 0);
            hit.raycastTarget = true;
            scroll.viewport = vrt;

            var content = new GameObject("Rows", typeof(RectTransform));
            content.transform.SetParent(viewport.transform, false);
            var crt = (RectTransform)content.transform;
            crt.anchorMin = new Vector2(0, 1);
            crt.anchorMax = new Vector2(1, 1);
            crt.pivot = new Vector2(0.5f, 1);
            crt.offsetMin = crt.offsetMax = Vector2.zero;
            var layout = content.AddComponent<VerticalLayoutGroup>();
            layout.spacing = spacing;
            layout.childAlignment = TextAnchor.UpperLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            content.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.content = crt;

            // The bar on the right, only while the list is longer than its view: a copy of the game's own (the TGT list's),
            // else a thin bar in the panel's colours.
            Scrollbar scrollbar = GameScrollbar(go.transform) ?? OwnScrollbar(go.transform);
            scroll.verticalScrollbar = scrollbar;
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHideAndExpandViewport;
            scroll.verticalScrollbarSpacing = 3;

            return new ScrollList
            {
                Go = go, Content = crt, Scroll = scroll, Layout = le, VisibleRows = visibleRows, RowHeight = rowHeight, Spacing = spacing,
            };
        }

        private static readonly AccessTools.FieldRef<TargetListSelector, Transform> tgtContainer =
            AccessTools.FieldRefAccess<TargetListSelector, Transform>("container");
        private static bool scrollbarLogged;

        /// <summary>
        /// A copy of the game's scrollbar from the TGT tab's list (TargetListSelector.container sits in a ScrollRect,
        /// 0.35 IL), so the bar looks like the game's (Gerry, 2026-12-20). Its stored listener still points at the TGT
        /// list's ScrollRect, so the copy gets an empty one; the ScrollRect hooks itself up. Null when there is none.
        /// </summary>
        private static Scrollbar GameScrollbar(Transform parent)
        {
            Scrollbar template = null;
            try
            {
                foreach (TargetListSelector selector in Resources.FindObjectsOfTypeAll<TargetListSelector>())
                {
                    Transform container = selector != null ? tgtContainer(selector) : null;
                    ScrollRect list = container != null ? container.GetComponentInParent<ScrollRect>(true) : null;
                    if (list != null && list.verticalScrollbar != null)
                    {
                        template = list.verticalScrollbar;
                        break;
                    }
                }
                if (template == null) return Logged(null, "the TGT list has none, the mod's own bar");
                var source = (RectTransform)template.transform;
                float width = source.rect.width > 1 ? source.rect.width : Math.Abs(source.sizeDelta.x) > 1 ? Math.Abs(source.sizeDelta.x) : 8;
                GameObject copy = Object.Instantiate(template.gameObject, parent, false);
                copy.name = "Scrollbar (the game's)";
                copy.SetActive(true);
                var rt = (RectTransform)copy.transform;
                rt.anchorMin = new Vector2(1, 0);
                rt.anchorMax = new Vector2(1, 1);
                rt.pivot = new Vector2(1, 0.5f);
                rt.sizeDelta = new Vector2(width, 0);
                rt.anchoredPosition = Vector2.zero;
                foreach (LayoutElement e in copy.GetComponents<LayoutElement>()) e.ignoreLayout = true;
                Scrollbar bar = copy.GetComponent<Scrollbar>();
                bar.onValueChanged = new Scrollbar.ScrollEvent();
                bar.direction = Scrollbar.Direction.BottomToTop;
                bar.value = 1;
                return Logged(bar, "a copy of the TGT list's, " + width.ToString("0") + " px");
            }
            catch (Exception e)
            {
                return Logged(null, "copying the game's failed (" + e.Message + "), the mod's own bar");
            }
        }

        private static Scrollbar Logged(Scrollbar bar, string what)
        {
            if (!scrollbarLogged)
            {
                scrollbarLogged = true;
                Plugin.Log.LogInfo("Scrolling lists: scrollbar " + what + ".");
            }
            return bar;
        }

        /// <summary>The mod's own thin bar in the panel's colours.</summary>
        private static Scrollbar OwnScrollbar(Transform parent)
        {
            var bar = new GameObject("Scrollbar", typeof(RectTransform));
            bar.transform.SetParent(parent, false);
            var brt = (RectTransform)bar.transform;
            brt.anchorMin = new Vector2(1, 0);
            brt.anchorMax = new Vector2(1, 1);
            brt.pivot = new Vector2(1, 0.5f);
            brt.sizeDelta = new Vector2(5, 0);
            brt.anchoredPosition = Vector2.zero;
            var track = bar.AddComponent<Image>();
            track.color = BarColor;
            var area = new GameObject("Sliding area", typeof(RectTransform));
            area.transform.SetParent(bar.transform, false);
            var art = (RectTransform)area.transform;
            art.anchorMin = Vector2.zero;
            art.anchorMax = Vector2.one;
            art.offsetMin = art.offsetMax = Vector2.zero;
            var handle = new GameObject("Handle", typeof(RectTransform));
            handle.transform.SetParent(area.transform, false);
            var hrt = (RectTransform)handle.transform;
            hrt.offsetMin = hrt.offsetMax = Vector2.zero;
            var knob = handle.AddComponent<Image>();
            knob.color = new Color(OnColor.r, OnColor.g, OnColor.b, 0.8f);
            var scrollbar = bar.AddComponent<Scrollbar>();
            scrollbar.direction = Scrollbar.Direction.BottomToTop;
            scrollbar.handleRect = hrt;
            scrollbar.targetGraphic = knob;
            return scrollbar;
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

        /// <summary>
        /// The game's own grid label for a map position ("Hc76", the TGT row's: GridLabels.GetGridPosition on
        /// DynamicMap.gridLabels, 0.35 IL); empty outside the grid or without a map.
        /// </summary>
        internal static string GridText(GlobalPosition at)
        {
            try
            {
                DynamicMap map = DynamicMap.i;
                return map != null && map.gridLabels != null ? map.gridLabels.GetGridPosition(at) ?? "" : "";
            }
            catch
            {
                return "";
            }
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
