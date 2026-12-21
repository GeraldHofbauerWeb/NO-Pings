using System;
using System.Collections.Generic;
using System.Linq;
using NOPings.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace NOPings.Game
{
    // Phase 13 (Seb, 2026-12-21): a list row's texts in columns that cannot run over the list box's right border. The
    // template's own name and distance texts stay in the row, empty, so the TGT row's layout (box, icon) is not disturbed;
    // the texts shown are copies of them, outside that layout, placed by Core.RowColumns: the main label from where the
    // template's name starts, the right group (sender, fixed columns, separators) from the row's right edge inward. The
    // right edge is the row's (the list keeps its inner padding), less the scrollbar while it shows and any row button
    // (WING's REMOVE / ASK). Laid out again whenever the row's width, the scrollbar or the texts change.
    internal sealed class RowLine : MonoBehaviour
    {
        /// <summary>The gap rows keep to a scrollbar that lies over them.</summary>
        private const float BarGap = 4f;

        internal TMP_Text Main;
        private TMP_Text nameSlot, rightSlot, sender;
        private readonly List<TMP_Text> values = new List<TMP_Text>();
        private readonly List<TMP_Text> separators = new List<TMP_Text>();
        private readonly List<(RectTransform rt, float width)> buttons = new List<(RectTransform, float)>();
        private readonly List<RectTransform> trims = new List<RectTransform>();
        private RectTransform row;
        private ScrollRect scroll;
        private bool hasSender;
        private string senderText = "", mainText;
        private string[] valueTexts = Array.Empty<string>();
        private float[] widths = Array.Empty<float>();
        private bool dirty = true, shown;
        private Vector4 lastKey;

        /// <summary>What the last layout cut (for the panel dump): the sender and the main label.</summary>
        internal bool SenderCut, MainCut;

        internal static RowLine Attach(GameObject go, TMP_Text name, TMP_Text right, params Graphic[] trimmed)
        {
            RowLine line = go.AddComponent<RowLine>();
            line.row = (RectTransform)go.transform;
            line.nameSlot = name;
            line.rightSlot = right;
            line.Main = line.Copy(name, "Main label", HorizontalAlignmentOptions.Left, cut: true);
            line.Main.richText = false;
            line.sender = line.Copy(right, "Sender", HorizontalAlignmentOptions.Right, cut: true);
            line.sender.richText = false;
            name.text = "";
            right.text = "";
            foreach (Graphic g in trimmed)
                if (g != null) line.trims.Add(g.rectTransform);
            return line;
        }

        /// <summary>A copy of a template text outside the row's layout, one line, no auto-size, no margins, no clicks.</summary>
        private TMP_Text Copy(TMP_Text template, string name, HorizontalAlignmentOptions align, bool cut)
        {
            GameObject go = GameLook.Clone(template.gameObject, row, name);
            for (int i = go.transform.childCount - 1; i >= 0; i--) Object.DestroyImmediate(go.transform.GetChild(i).gameObject);
            foreach (ContentSizeFitter f in go.GetComponents<ContentSizeFitter>()) Object.DestroyImmediate(f);
            LayoutElement le = go.GetComponent<LayoutElement>() ?? go.AddComponent<LayoutElement>();
            le.ignoreLayout = true;
            TMP_Text t = go.GetComponent<TMP_Text>();
            float size = template.fontSize;
            if (template.enableAutoSizing) size = Mathf.Clamp(size, template.fontSizeMin, Math.Max(template.fontSizeMin, template.fontSizeMax));
            t.enableAutoSizing = false;
            t.fontSize = size;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.overflowMode = cut ? TextOverflowModes.Ellipsis : TextOverflowModes.Overflow;
            t.margin = Vector4.zero;
            t.horizontalAlignment = align;
            t.raycastTarget = false;
            t.text = "";
            var rt = (RectTransform)go.transform;
            rt.anchorMin = new Vector2(0, 0);
            rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0, 0.5f);
            rt.localScale = Vector3.one;
            rt.localRotation = Quaternion.identity;
            go.SetActive(false);
            return t;
        }

        /// <summary>A row button (AddButton): the texts end before it; it moves off the scrollbar with them.</summary>
        internal void AddButton(RectTransform rt, float width)
        {
            buttons.Add((rt, width));
            dirty = true;
        }

        /// <summary>
        /// The right group's texts: <paramref name="senderValue"/> null for a row without a sender column; one value per
        /// fixed column (left to right), their widths from <see cref="Columns"/>.
        /// </summary>
        internal void Set(string senderValue, params string[] columnValues)
        {
            bool withSender = senderValue != null;
            string s = senderValue ?? "";
            columnValues = columnValues ?? Array.Empty<string>();
            while (values.Count < columnValues.Length)
            {
                values.Add(Copy(rightSlot, "Column " + values.Count, HorizontalAlignmentOptions.Right, cut: false));
                TMP_Text sep = Copy(rightSlot, "Separator " + separators.Count, HorizontalAlignmentOptions.Center, cut: false);
                sep.text = "|";
                separators.Add(sep);
            }
            bool changed = withSender != hasSender || s != senderText || columnValues.Length != valueTexts.Length;
            for (int i = 0; !changed && i < columnValues.Length; i++) changed = (columnValues[i] ?? "") != valueTexts[i];
            if (!changed) return;
            hasSender = withSender;
            senderText = s;
            valueTexts = columnValues.Select(v => v ?? "").ToArray();
            sender.text = s;
            for (int i = 0; i < values.Count; i++) values[i].text = i < valueTexts.Length ? valueTexts[i] : "";
            dirty = true;
        }

        /// <summary>The right group's colour (sender, values, separators).</summary>
        internal void SetColour(Color c)
        {
            if (sender.color != c) sender.color = c;
            foreach (TMP_Text t in values)
                if (t.color != c) t.color = c;
            foreach (TMP_Text t in separators)
                if (t.color != c) t.color = c;
        }

        /// <summary>The text's width on one line at this row's size.</summary>
        internal float Measure(string text) => TextWidths.Of(values.Count > 0 ? values[0] : sender, text);

        /// <summary>
        /// The fixed columns' widths for every row of a list, the same in each: the widest of the samples (every digit the
        /// font's widest) and of what the rows show now (Core.RowColumns.Width).
        /// </summary>
        internal static void Columns(IList<RowLine> lines, params IEnumerable<string>[] samples)
        {
            if (lines.Count == 0) return;
            RowLine style = lines[0];
            if (style.values.Count == 0 || style.row == null || !style.row.gameObject.activeInHierarchy) return;
            TMP_Text text = style.values[0];
            // Measured switched on (a copy that never was has not woken up); hidden again after.
            bool wasOn = text.gameObject.activeSelf;
            if (!wasOn) text.gameObject.SetActive(true);
            char digit = TextWidths.WidestDigit(text);
            var w = new float[samples.Length];
            for (int c = 0; c < samples.Length; c++)
            {
                int column = c;
                w[c] = (float)Math.Ceiling(RowColumns.Width(s => TextWidths.Of(text, s),
                    samples[c].Select(s => ColumnSamples.WithDigit(s, digit)),
                    lines.Select(l => column < l.valueTexts.Length ? l.valueTexts[column] : null)) + 1);
            }
            if (!wasOn) text.gameObject.SetActive(false);
            foreach (RowLine l in lines) l.SetWidths(w);
        }

        private void SetWidths(float[] w)
        {
            if (widths.Length == w.Length && !widths.Where((x, i) => Math.Abs(x - w[i]) > 0.25f).Any()) return;
            widths = (float[])w.Clone();
            dirty = true;
        }

        private void LateUpdate()
        {
            if (row == null) return;
            Rect r = row.rect;
            if (r.width < 4) return;
            float bar = BarOverlap(r);
            float reserved = 0;
            foreach ((RectTransform rt, float width) in buttons)
                if (rt != null && rt.gameObject.activeSelf) reserved = Math.Max(reserved, width + 6);
            float left = nameSlot != null ? GameLook.RectIn(row, nameSlot.rectTransform).xMin - r.xMin : 0;
            var key = new Vector4(r.width, bar, left, reserved);
            if (mainText != Main.text)
            {
                mainText = Main.text;
                dirty = true;
            }
            if (!dirty && key == lastKey) return;
            dirty = false;
            lastKey = key;
            Lay(r, Mathf.Clamp(left, 0, r.width), bar, reserved);
        }

        /// <summary>How far a shown scrollbar reaches into the row, plus a small gap; 0 while it is hidden or beside the row.</summary>
        private float BarOverlap(Rect r)
        {
            if (scroll == null) scroll = GetComponentInParent<ScrollRect>();
            Scrollbar bar = scroll != null ? scroll.verticalScrollbar : null;
            if (bar == null || !bar.gameObject.activeInHierarchy) return 0;
            Rect b = GameLook.RectIn(row, (RectTransform)bar.transform);
            return Math.Max(0, r.xMax - (b.xMin - BarGap));
        }

        private void Lay(Rect r, float left, float bar, float reserved)
        {
            // Switched on before they are measured: a copy made while the panel was closed has not woken up yet.
            Wake(Main);
            Wake(sender);
            foreach (TMP_Text t in values) Wake(t);
            TMP_Text style = values.Count > 0 ? values[0] : sender;
            float space = TextWidths.Of(style, "a a") - TextWidths.Of(style, "aa");
            if (space <= 0) space = style.fontSize * 0.25f;
            var room = new RowSpace
            {
                Left = left,
                Right = r.width - bar - reserved,
                Separator = TextWidths.Of(style, "|") + 2 * space,
                Gap = 2 * space,
                SenderMin = TextWidths.Of(sender, "Abc…"),
            };
            double mainWanted = string.IsNullOrEmpty(Main.text) ? 0 : TextWidths.Of(Main, Main.text);
            double? senderWanted = hasSender ? (string.IsNullOrEmpty(senderText) ? 0 : TextWidths.Of(sender, senderText)) : (double?)null;
            int n = Math.Min(widths.Length, valueTexts.Length);
            RowLayout l = RowColumns.Lay(room, mainWanted, senderWanted, widths.Take(n).Select(w => (double)w).ToArray(),
                valueTexts.Take(n).Select(v => v.Length > 0).ToArray());
            Place(Main, l.Main, true);
            Place(sender, l.Sender, hasSender && senderText.Length > 0);
            for (int i = 0; i < values.Count; i++)
            {
                bool used = i < n;
                Place(values[i], used ? l.Columns[i] : default, used && valueTexts[i].Length > 0);
                Place(separators[i], used ? l.Separators[i] : default, used && l.Separators[i].Width > 0);
            }
            SenderCut = l.SenderCut;
            MainCut = l.MainCut;
            foreach ((RectTransform rt, float _) in buttons)
                if (rt != null) rt.anchoredPosition = new Vector2(-3 - bar, rt.anchoredPosition.y);
            foreach (RectTransform t in trims)
                if (t != null) t.offsetMax = new Vector2(-bar, t.offsetMax.y);
            shown = true;
        }

        private static void Wake(TMP_Text t)
        {
            if (t != null && !t.gameObject.activeSelf) t.gameObject.SetActive(true);
        }

        private void Place(TMP_Text t, RowSpan span, bool show)
        {
            show = show && span.Width > 0.5;
            if (t.gameObject.activeSelf != show) t.gameObject.SetActive(show);
            if (!show) return;
            RectTransform rt = t.rectTransform;
            RectTransform slot = t == Main ? nameSlot.rectTransform : rightSlot.rectTransform;
            // The template text's height and place in the row; the whole row when it has none.
            Rect s = GameLook.RectIn(row, slot);
            Rect r = row.rect;
            float bottom = s.height > 4 ? s.yMin - r.yMin : 0, top = s.height > 4 ? r.yMax - s.yMax : 0;
            rt.offsetMin = new Vector2((float)span.X, bottom);
            rt.offsetMax = new Vector2((float)span.Right, -top);
        }

        /// <summary>Laid out at least once (the texts show from then on).</summary>
        internal bool Shown => shown;
    }

    /// <summary>Text widths on one line, cached per font, size and style.</summary>
    internal static class TextWidths
    {
        private static readonly Dictionary<(int, float, FontStyles, float, string), float> cache = new Dictionary<(int, float, FontStyles, float, string), float>();
        private static readonly Dictionary<(int, float, FontStyles), char> digits = new Dictionary<(int, float, FontStyles), char>();

        internal static float Of(TMP_Text t, string text)
        {
            if (t == null || string.IsNullOrEmpty(text)) return 0;
            var key = (t.font != null ? t.font.GetInstanceID() : 0, t.fontSize, t.fontStyle, t.characterSpacing, text);
            if (cache.TryGetValue(key, out float w)) return w;
            if (cache.Count > 4000) cache.Clear();
            bool auto = t.enableAutoSizing;
            try
            {
                t.enableAutoSizing = false;
                w = t.GetPreferredValues(text, float.PositiveInfinity, float.PositiveInfinity).x;
            }
            catch (Exception e)
            {
                GameLook.Logged("row text widths", "TMP could not measure (" + e.Message + "), estimated from the font size");
                return t.fontSize * 0.6f * text.Length;
            }
            finally
            {
                t.enableAutoSizing = auto;
            }
            // Only a woken text measures for good; the others are measured again next time.
            if (t.isActiveAndEnabled) cache[key] = w;
            return w;
        }

        /// <summary>The digit that is widest in this font (so a sample made of it is at least as wide as any reading).</summary>
        internal static char WidestDigit(TMP_Text t)
        {
            var key = (t.font != null ? t.font.GetInstanceID() : 0, t.fontSize, t.fontStyle);
            if (digits.TryGetValue(key, out char d)) return d;
            d = '8';
            float best = -1;
            for (char c = '0'; c <= '9'; c++)
            {
                float w = Of(t, c.ToString());
                if (w > best + 0.01f)
                {
                    best = w;
                    d = c;
                }
            }
            if (t.isActiveAndEnabled) digits[key] = d;
            return d;
        }
    }
}
