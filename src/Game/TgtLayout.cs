using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NOPings.Game
{
    // 0.10.0 (Seb's "border pos" screenshot, 2026-12-21): the PNG, WP and WING panels place their boxes exactly like the
    // TGT tab. Read at run time from the live TGT screen (TargetListSelector.screen), in its display panel's units, never
    // tuned by eye: the title's top and height, the filter box (the smallest object holding buttonContainer, the CLEAR
    // TARGETS and RESET FILTER images; their union when they share no box below the panel), the list box (around
    // container, as GameLook copies it), the gaps between them, the insets from the panel's sides and bottom, the clear
    // button's size and its inset in the filter box, the filter box's outline image and the panel's background image. Our
    // panels get the same insets and gaps with a layout of their own that adds no margins on top. Without the TGT screen
    // they keep the 0.6-0.9 layout. The numbers go to the log and the panel dump.
    internal static class TgtLayout
    {
        internal sealed class Measures
        {
            public float Left, Right, Top, Bottom, TitleHeight, TitleToBox, BoxToList, FilterHeight, PadLeft, PadTop;
            /// <summary>Phase 15: the filter box's inner inset below its lowest control (CLEAR TARGETS).</summary>
            public float PadBottom;
            /// <summary>The TGT title's left edge from the panel's and its width (phase 13: our titles take its rect).</summary>
            public float TitleLeft, TitleWidth;
            public Vector2 ClearSize;
            /// <summary>The filter box's own outline image (live, so it follows the theme), or null.</summary>
            public Image Outline;
            /// <summary>The TGT panel's background image (live), or null.</summary>
            public Image Background;
            public string Text;
        }

        private static readonly AccessTools.FieldRef<TargetListSelector, Transform> buttonContainer = Ref<Transform>("buttonContainer");
        private static readonly AccessTools.FieldRef<TargetListSelector, Image> clearImage = Ref<Image>("clearButtonImage");
        private static readonly AccessTools.FieldRef<TargetListSelector, Image> resetImage = Ref<Image>("resetButtonImage");
        private static Measures cached;
        private static TargetListSelector cachedFor;

        /// <summary>What the last measurement gave, for the panel dump.</summary>
        internal static string Text => cached != null ? cached.Text : "not measured";

        private static AccessTools.FieldRef<TargetListSelector, F> Ref<F>(string name) where F : class
        {
            try { return AccessTools.FieldRefAccess<TargetListSelector, F>(name); }
            catch { return null; }
        }

        private static F Read<F>(AccessTools.FieldRef<TargetListSelector, F> f, TargetListSelector t) where F : class => f != null && t != null ? f(t) : null;

        /// <summary>The TGT tab's layout, or null when it cannot be read (logged once).</summary>
        internal static Measures Get()
        {
            TargetListSelector tgt = GameLook.Tgt();
            if (tgt == null || tgt.screen == null) return null;
            if (cachedFor == tgt && cached != null) return cached;
            try
            {
                cached = Measure(tgt);
                cachedFor = tgt;
                GameLook.Logged("tgt layout", "the boxes take the TGT tab's places (" + cached.Text + ")");
            }
            catch (Exception e)
            {
                cached = null;
                GameLook.Logged("tgt layout", "the TGT tab's layout could not be read (" + e.Message + "); the panels keep their own");
            }
            return cached;
        }

        private static Measures Measure(TargetListSelector tgt)
        {
            MFDScreen screen = tgt.screen;
            var panel = (RectTransform)(screen.displayPanel != null ? screen.displayPanel.transform : screen.transform);
            Rect p = panel.rect;
            if (p.width < 50 || p.height < 50) throw new InvalidOperationException("the TGT panel has no size yet");
            TMP_Text title = GameLook.FindTitle(screen);
            if (title == null) throw new InvalidOperationException("no title");
            GameLook.ListTemplate list = GameLook.FindListTemplate();
            if (list == null) throw new InvalidOperationException("no list box");
            var parts = new List<Transform> { Read(buttonContainer, tgt), Read(clearImage, tgt)?.transform, Read(resetImage, tgt)?.transform };
            parts.RemoveAll(t => t == null);
            if (parts.Count == 0) throw new InvalidOperationException("no filter box");
            Transform box = parts[0];
            while (box != null && !parts.All(t => t.IsChildOf(box))) box = box.parent;
            Rect filter;
            Image outline = null;
            if (box != null && box != panel && box.IsChildOf(panel) && !list.Box.IsChildOf(box))
            {
                filter = GameLook.RectIn(panel, (RectTransform)box);
                Image own = box.GetComponent<Image>();
                if (own != null && own.sprite != null && own.type == Image.Type.Sliced) outline = own;
            }
            else
            {
                filter = parts.Select(t => GameLook.RectIn(panel, (RectTransform)t)).Aggregate((a, b) => Rect.MinMaxRect(Mathf.Min(a.xMin, b.xMin),
                    Mathf.Min(a.yMin, b.yMin), Mathf.Max(a.xMax, b.xMax), Mathf.Max(a.yMax, b.yMax)));
            }
            Rect listRect = GameLook.RectIn(panel, (RectTransform)list.Box);
            Rect titleRect = GameLook.RectIn(panel, title.rectTransform);
            var m = new Measures
            {
                Left = Mathf.Max(0, filter.xMin - p.xMin),
                Right = Mathf.Max(0, p.xMax - filter.xMax),
                Top = Mathf.Max(0, p.yMax - titleRect.yMax),
                Bottom = Mathf.Max(0, listRect.yMin - p.yMin),
                TitleHeight = Mathf.Max(10, titleRect.height),
                TitleLeft = titleRect.xMin - p.xMin,
                TitleWidth = titleRect.width,
                TitleToBox = Mathf.Max(0, titleRect.yMin - filter.yMax),
                BoxToList = Mathf.Max(0, filter.yMin - listRect.yMax),
                FilterHeight = Mathf.Max(20, filter.height),
                Outline = outline,
            };
            if (m.Left + m.Right > p.width * 0.5f || m.Top + m.Bottom > p.height * 0.5f) throw new InvalidOperationException("insets out of range");
            GameLook.ButtonTemplate clear = GameLook.FindClearTemplate();
            if (clear != null && clear.Root != null)
            {
                Rect c = GameLook.RectIn(panel, (RectTransform)clear.Root.transform);
                m.ClearSize = new Vector2(c.width, c.height);
                m.PadLeft = Mathf.Max(0, c.xMin - filter.xMin);
                m.PadTop = Mathf.Max(0, filter.yMax - c.yMax);
                m.PadBottom = m.PadTop;
            }
            // Phase 15 (Seb: the PNG box twice too tall): CLEAR TARGETS sits in the second row, under RESET FILTER, so the
            // inset at the top runs to the topmost control and the one at the bottom from the lowest (Core.BoxInsets).
            var controls = new List<(double, double)>();
            foreach (Image img in new[] { Read(clearImage, tgt), Read(resetImage, tgt) })
            {
                if (img == null) continue;
                Rect r = GameLook.RectIn(panel, img.rectTransform);
                if (r.height > 1) controls.Add((r.yMin, r.yMax));
            }
            if (clear != null && clear.Root != null)
            {
                Rect r = GameLook.RectIn(panel, (RectTransform)clear.Root.transform);
                controls.Add((r.yMin, r.yMax));
            }
            if (controls.Count > 0)
            {
                (double top, double bottom) = Core.BoxInsets.Of(filter.yMin, filter.yMax, controls);
                m.PadTop = (float)top;
                m.PadBottom = (float)bottom;
            }
            m.Background = LargestImage(screen.transform, panel, p.width * p.height, new[] { box, list.Box, title.transform });
            m.Text = string.Format(CultureInfo.InvariantCulture,
                "panel {0:0}x{1:0}; insets left {2:0.#} right {3:0.#} top {4:0.#} bottom {5:0.#}; title {6:0.#} high, {16:0.#} wide at {17:0.#}; gaps title-box {7:0.#}, box-list " +
                "{8:0.#}; filter box {9:0.#} high, outline {10}; clear button {11:0.#}x{12:0.#}, inner insets left {13:0.#} top {14:0.#} bottom {18:0.#}; background {15}",
                p.width, p.height, m.Left, m.Right, m.Top, m.Bottom, m.TitleHeight, m.TitleToBox, m.BoxToList, m.FilterHeight,
                outline != null ? outline.sprite.name : "none (union of its parts)", m.ClearSize.x, m.ClearSize.y, m.PadLeft, m.PadTop,
                m.Background != null ? (m.Background.sprite != null ? m.Background.sprite.name : "plain") + " #" + ColorUtility.ToHtmlStringRGBA(m.Background.color) : "none",
                m.TitleWidth, m.TitleLeft, m.PadBottom);
            return m;
        }

        /// <summary>The image that covers most of the panel (at least 85 %), outside the given boxes.</summary>
        private static Image LargestImage(Transform screen, RectTransform panel, float panelArea, IEnumerable<Transform> skip)
        {
            Image best = null;
            float bestArea = panelArea * 0.85f;
            List<Transform> boxes = skip.Where(t => t != null).ToList();
            foreach (Image img in screen.GetComponentsInChildren<Image>(true))
            {
                if (img == null || boxes.Any(b => img.transform.IsChildOf(b))) continue;
                Rect r = GameLook.RectIn(panel, img.rectTransform);
                float area = r.width * r.height;
                if (area >= bestArea)
                {
                    best = img;
                    bestArea = area;
                }
            }
            return best;
        }

        /// <summary>The panel's column with the TGT tab's insets and no spacing of its own; the old layout without the TGT tab.</summary>
        internal static GameObject Root(Transform content, string name, out Measures m)
        {
            m = Get();
            if (m == null) return TabUi.Root(content, name);
            GameObject root = TabUi.Column(content, name, 0);
            var rt = (RectTransform)root.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(m.Left, m.Bottom);
            rt.offsetMax = new Vector2(-m.Right, -m.Top);
            ApplyBackground(content, m);
            return root;
        }

        /// <summary>A gap of the TGT tab's (only with its layout).</summary>
        internal static void Gap(Transform root, Measures m, float height)
        {
            if (m != null && height > 0.5f) TabUi.Spacer(root, height);
        }

        /// <summary>Our top boxes, for the panel dump.</summary>
        private static readonly List<(string name, RectTransform box)> topBoxes = new List<(string, RectTransform)>();

        /// <summary>
        /// The top box like the TGT filter box: its outline and its inner inset (the CLEAR TARGETS button's from the box's
        /// left and top, the same at the bottom). Phase 13 (Seb, 2026-12-21): it hugs what it holds, no band below; the list
        /// box under it takes the height.
        /// </summary>
        internal static GameObject TopBox(Transform root, string name, Measures m, List<Action> refreshers)
        {
            GameObject col;
            if (m == null || m.Outline == null) col = GameLook.Group(root, name, refreshers);
            else
            {
                col = TabUi.Column(root, name, 4);
                int pad = Mathf.RoundToInt(Mathf.Max(3, m.PadLeft)), top = Mathf.RoundToInt(Mathf.Max(3, m.PadTop)),
                    bottom = Mathf.RoundToInt(Mathf.Max(3, m.PadBottom));
                col.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(pad, pad, top, bottom);
                Image img = col.AddComponent<Image>();
                Image model = m.Outline;
                img.sprite = model.sprite;
                img.type = model.type;
                img.pixelsPerUnitMultiplier = model.pixelsPerUnitMultiplier;
                img.fillCenter = model.fillCenter;
                img.raycastTarget = false;
                img.color = model.color;
                // The TGT outline's colour, read live from the game's own (its theme applier keeps it current).
                refreshers.Add(() =>
                {
                    if (model != null) img.color = model.color;
                });
            }
            LayoutElement le = col.GetComponent<LayoutElement>() ?? col.AddComponent<LayoutElement>();
            le.flexibleHeight = 0;
            topBoxes.RemoveAll(b => b.name == name || b.box == null);
            topBoxes.Add((name, (RectTransform)col.transform));
            return col;
        }

        /// <summary>Our top boxes' heights next to the TGT filter box's, for the panel dump.</summary>
        internal static string BoxReport()
        {
            var sb = new System.Text.StringBuilder();
            sb.Append("TGT filter box ").Append(cached != null ? cached.FilterHeight.ToString("0.#", CultureInfo.InvariantCulture) : "?").Append(" high");
            if (cached != null)
                sb.Append(", inner insets left ").Append(cached.PadLeft.ToString("0.#", CultureInfo.InvariantCulture)).Append(" top ")
                  .Append(cached.PadTop.ToString("0.#", CultureInfo.InvariantCulture)).Append(" bottom ").Append(cached.PadBottom.ToString("0.#", CultureInfo.InvariantCulture));
            sb.Append('\n');
            foreach ((string name, RectTransform box) in topBoxes)
                if (box != null)
                {
                    VerticalLayoutGroup v = box.GetComponent<VerticalLayoutGroup>();
                    sb.Append(name).Append(' ').Append(box.rect.height.ToString("0.#", CultureInfo.InvariantCulture)).Append(" high (hugs its content)");
                    if (v != null) sb.Append(", inner insets left ").Append(v.padding.left).Append(" top ").Append(v.padding.top).Append(" bottom ").Append(v.padding.bottom);
                    sb.Append('\n');
                }
            return sb.ToString();
        }

        /// <summary>The TGT panel's background on ours (the copied HUD screen's is lighter): sprite, type, colour, material.</summary>
        private static void ApplyBackground(Transform content, Measures m)
        {
            Image model = m.Background;
            if (model == null) return;
            MFDScreen screen = content.GetComponentInParent<MFDScreen>(true);
            Transform root = screen != null ? screen.transform : content;
            var panel = (RectTransform)content;
            Rect p = panel.rect;
            Image ours = p.width > 1 ? LargestImage(root, panel, p.width * p.height, Array.Empty<Transform>()) : null;
            if (ours == null)
            {
                var go = new GameObject("NO-Pings background", typeof(RectTransform));
                go.transform.SetParent(content, false);
                go.transform.SetAsFirstSibling();
                go.AddComponent<LayoutElement>().ignoreLayout = true;
                TabUi.Stretch((RectTransform)go.transform, 0, 0);
                ours = go.AddComponent<Image>();
                ours.raycastTarget = false;
            }
            if (ours == model) return;
            ours.sprite = model.sprite;
            ours.type = model.type;
            ours.pixelsPerUnitMultiplier = model.pixelsPerUnitMultiplier;
            ours.material = model.material;
            ours.color = model.color;
        }
    }
}
