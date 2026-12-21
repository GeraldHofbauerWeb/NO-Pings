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

        /// <summary>
        /// Phase 20 (Seb): the main label starts right behind the icon (PNG, WP) instead of at the TGT row's name placeholder,
        /// which leaves room for the TGT row's lased / incoming-missile indicators that these tabs do not have.
        /// </summary>
        internal bool MainAfterIcon;
        private RectTransform iconRect, boxRect;
        private float lastLeft, lastRowRight, lastViewportRight = float.NaN, lastTgtRight, lastMargin, lastTextRight;

        /// <summary>The row's icon and checkbox (LookRow), for <see cref="MainAfterIcon"/>.</summary>
        internal void SetIcon(Graphic icon, Graphic box)
        {
            iconRect = icon != null ? icon.rectTransform : null;
            boxRect = box != null ? box.rectTransform : null;
            dirty = true;
        }
        /// <summary>Phase 15: the main label is never cut (a PNG row's unit code); the sender gives way to "…".</summary>
        internal bool MainFixed;
        /// <summary>The TGT row's own right inset at the last layout, for the panel dump.</summary>
        private float lastInset;

        /// <summary>The template's own name and distance texts (the size and inset measures use them).</summary>
        internal TMP_Text NameSlot => nameSlot;
        internal TMP_Text RightSlot => rightSlot;
        internal RectTransform Row => row;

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
            // The size is the TGT rows' shown one (RowTextSizes, phase 15), set before every layout; until it is known the
            // template's stored size, clamped to its auto-size range.
            float size = template.fontSize;
            if (template.enableAutoSizing) size = Mathf.Clamp(size, template.fontSizeMin, Math.Max(template.fontSizeMin, template.fontSizeMax));
            t.enableAutoSizing = false;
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
            // The copy sits at scale 1 under the row; the template text may carry its own scale (and its parents'), so its
            // number draws at a different size here: convert it (Seb, 2026-12-21).
            t.fontSize = (float)RowTextSize.AtScale(size, GameLook.ScreenScale(template.transform), GameLook.ScreenScale(rt));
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
        internal static void Columns(string list, IList<RowLine> lines, params IEnumerable<string>[] samples)
        {
            if (lines.Count == 0) return;
            RowLine style = lines[0];
            if ((samples.Length > 0 && style.values.Count == 0) || style.row == null || !style.row.gameObject.activeInHierarchy) return;
            // Phase 15: the widths only at the TGT rows' shown size (and again when it changes).
            RowTextSizes.Update(style);
            foreach (RowLine l in lines) l.ApplySizes();
            TMP_Text text = style.values.Count > 0 ? style.values[0] : style.sender;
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
            Reports[list] = style.Report(w);
        }

        /// <summary>The last measures per list (PNG, WP, WING), for the panel dump.</summary>
        internal static readonly Dictionary<string, string> Reports = new Dictionary<string, string>();

        private string Report(float[] measured)
        {
            var sb = new System.Text.StringBuilder();
            sb.Append("text ").Append(RowTextSizes.Text).Append("; ours name ").Append(Main.fontSize.ToString("0.#")).Append(" pt, right group ")
              .Append(sender.fontSize.ToString("0.#")).Append(" pt; columns measured ");
            sb.Append(string.Join("/", measured.Select(x => x.ToString("0"))));
            sb.Append(", drawn ").Append(string.Join("/", values.Take(measured.Length).Select(v => v.gameObject.activeSelf ? v.rectTransform.rect.width.ToString("0") : "-")));
            sb.Append("; edges (row space): row right ").Append(lastRowRight.ToString("0.#")).Append(", viewport right ")
              .Append(float.IsNaN(lastViewportRight) ? "-" : lastViewportRight.ToString("0.#")).Append(", TGT text right ").Append(lastTgtRight.ToString("0.#"))
              .Append(" (its right margin ").Append(lastMargin.ToString("0.#")).Append("), last text right ").Append(lastTextRight.ToString("0.#"))
              .Append(", main label from ").Append(lastLeft.ToString("0.#")).Append(MainAfterIcon ? " (after the icon)" : " (the TGT name's place)");
            sb.Append("; right inset ").Append(lastInset.ToString("0.#")).Append(" px; cut: sender ").Append(SenderCut ? "yes" : "no").Append(", main ").Append(MainCut ? "yes" : "no");
            return sb.ToString();
        }

        /// <summary>The TGT rows' shown sizes on this row's copies (the main label the name's, the right group the distance's).</summary>
        internal void ApplySizes()
        {
            float name = RowTextSizes.Name, dist = RowTextSizes.Dist;
            bool changed = false;
            if (name > 0 && Math.Abs(Main.fontSize - name) > 0.01f)
            {
                Main.fontSize = name;
                changed = true;
            }
            if (dist > 0)
            {
                foreach (TMP_Text t in values.Concat(separators).Concat(new[] { sender }))
                    if (Math.Abs(t.fontSize - dist) > 0.01f)
                    {
                        t.fontSize = dist;
                        changed = true;
                    }
            }
            if (changed) dirty = true;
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
            // Phase 20 (Seb): in PNG and WP the label goes right behind the icon.
            if (MainAfterIcon && iconRect != null && iconRect.gameObject.activeInHierarchy)
            {
                Rect icon = GameLook.RectIn(row, iconRect);
                double? boxRight = boxRect != null && boxRect.gameObject.activeInHierarchy ? GameLook.RectIn(row, boxRect).xMax : (double?)null;
                left = (float)RowEdges.AfterIcon(icon.xMin, icon.xMax, boxRight) - r.xMin;
            }
            // Phase 15: the right group ends at the TGT row's own inner right inset (its distance text to the row's edge).
            // Phase 20 (Seb's 0.14.2 test: the last column clipped again): less that text's own right margin, which the copies
            // do not have, and counted from the visible edge when the list's viewport cuts the row.
            float viewportRight = float.NaN;
            if (scroll == null) scroll = GetComponentInParent<ScrollRect>();
            if (scroll != null)
            {
                RectTransform vp = scroll.viewport != null ? scroll.viewport : (RectTransform)scroll.transform;
                viewportRight = GameLook.RectIn(row, vp).xMax;
            }
            float tgtRight = rightSlot != null ? GameLook.RectIn(row, rightSlot.rectTransform).xMax : r.xMax;
            float margin = rightSlot != null ? rightSlot.margin.z * Ratio(rightSlot.transform, row) : 0;
            float inset = rightSlot != null ? (float)RowEdges.RightInset(r.xMax, viewportRight, tgtRight, margin) : 0;
            lastLeft = left;
            lastRowRight = r.xMax;
            lastViewportRight = viewportRight;
            lastTgtRight = tgtRight;
            lastMargin = margin;
            var key = new Vector4(r.width, bar, left, reserved + inset * 1000);
            if (mainText != Main.text)
            {
                mainText = Main.text;
                dirty = true;
            }
            if (!dirty && key == lastKey) return;
            dirty = false;
            lastKey = key;
            lastInset = inset;
            Lay(r, Mathf.Clamp(left, 0, r.width), bar, reserved + inset);
        }

        /// <summary>A transform's x scale relative to another's (a margin in one's units in the other's); 1 when unknown.</summary>
        private static float Ratio(Transform of, Transform to)
        {
            float a = Mathf.Abs(of.lossyScale.x), b = Mathf.Abs(to.lossyScale.x);
            return a > 1e-6f && b > 1e-6f ? a / b : 1f;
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
            RowTextSizes.Update(this);
            ApplySizes();
            dirty = false;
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
                SenderMin = TextWidths.Of(sender, MainFixed ? "…" : "Abc…"),
                MainFixed = MainFixed,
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
            double last = 0;
            if (hasSender && senderText.Length > 0 && l.Sender.Width > 0.5) last = Math.Max(last, l.Sender.Right);
            for (int i = 0; i < n; i++)
                if (valueTexts[i].Length > 0 && l.Columns[i].Width > 0.5) last = Math.Max(last, l.Columns[i].Right);
            lastTextRight = (float)last + r.xMin;
            // The buttons keep off the scrollbar (not the text inset, which they sit in).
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

    /// <summary>
    /// Phase 15 (Seb's 0.11.0 test: the row text about twice the TGT row's): the size the TGT rows SHOW. Their texts are
    /// auto-sized, so a template the game never drew holds its stored size. In order (Core.RowTextSize): the largest size
    /// a drawn TGT row shows (looked for once a second until one is there, then kept); else the template's own texts in
    /// one of our rows laid out once at the row's real size with a sample ("SAM R", "Hb99 | 2.0nm") and their auto-size
    /// forced (TMP ForceMeshUpdate), and kept; never above what fits the row's height.
    /// </summary>
    internal static class RowTextSizes
    {
        internal static float Name, Dist;
        private static double? drawnName, drawnDist, laidName, laidDist;
        private static float storedName, storedDist;
        private static RowTextSize.Source nameFrom = RowTextSize.Source.Stored, distFrom = RowTextSize.Source.Stored;
        private static float nextLook;
        private static bool laidOut;

        internal static string Text =>
            "name " + Name.ToString("0.#") + " pt (" + Way(nameFrom) + "), distance " + Dist.ToString("0.#") + " pt (" + Way(distFrom) + "); " + scales;

        private static string Way(RowTextSize.Source s) =>
            s == RowTextSize.Source.DrawnTgtRow ? "a drawn TGT row" : s == RowTextSize.Source.LaidOutTemplate ? "the template laid out with a sample" : "the template's stored size";

        internal static void Update(RowLine line)
        {
            if (line == null || line.NameSlot == null || line.RightSlot == null) return;
            bool changed = false;
            if ((!drawnName.HasValue || !drawnDist.HasValue) && Time.unscaledTime >= nextLook)
            {
                nextLook = Time.unscaledTime + 1f;
                GameLook.DrawnTgtRowSizes(out List<double> names, out List<double> dists);
                double? n = RowTextSize.Drawn(names), d = RowTextSize.Drawn(dists);
                if (n.HasValue && !drawnName.HasValue)
                {
                    drawnName = n;
                    changed = true;
                }
                if (d.HasValue && !drawnDist.HasValue)
                {
                    drawnDist = d;
                    changed = true;
                }
            }
            Rect r = line.Row.rect;
            if (!laidOut && r.width > 4 && r.height > 4 && line.Row.gameObject.activeInHierarchy)
            {
                laidOut = true;
                storedName = line.NameSlot.fontSize;
                storedDist = line.RightSlot.fontSize;
                laidName = LayOut(line.NameSlot, "SAM R");
                laidDist = LayOut(line.RightSlot, "Hb99 | 2.0nm");
                changed = true;
            }
            if (!laidOut) return;
            // Every size as it would draw on our copies (Seb, 2026-12-21): the drawn TGT sizes are already screen-relative
            // (number x scale, GameLook.DrawnTgtRowSizes); the template's laid-out and stored numbers carry the slot's scale.
            float copyScale = GameLook.ScreenScale(line.Main.transform);
            float nameSlotScale = GameLook.ScreenScale(line.NameSlot.transform), distSlotScale = GameLook.ScreenScale(line.RightSlot.transform);
            if (copyScale <= 1e-6f) return;
            if (Math.Abs(copyScale - lastCopy) > lastCopy * 0.01f || Math.Abs(nameSlotScale - lastNameSlot) > lastNameSlot * 0.01f ||
                Math.Abs(distSlotScale - lastDistSlot) > lastDistSlot * 0.01f) changed = true;
            if (!changed && Name > 0) return;
            lastCopy = copyScale;
            lastNameSlot = nameSlotScale;
            lastDistSlot = distSlotScale;
            float height = r.height;
            Name = (float)RowTextSize.Pick(At(drawnName, 1, copyScale), At(laidName, nameSlotScale, copyScale),
                RowTextSize.AtScale(storedName, nameSlotScale, copyScale), height, PerPoint(line.NameSlot), out nameFrom);
            Dist = (float)RowTextSize.Pick(At(drawnDist, 1, copyScale), At(laidDist, distSlotScale, copyScale),
                RowTextSize.AtScale(storedDist, distSlotScale, copyScale), height, PerPoint(line.RightSlot), out distFrom);
            scales = "scales on the screen: TGT texts as drawn, our slots " + nameSlotScale.ToString("0.###") + "/" + distSlotScale.ToString("0.###") +
                     ", our copies " + copyScale.ToString("0.###") + "; TGT drawn (number x scale) " + Show(drawnName) + "/" + Show(drawnDist) +
                     ", laid out " + Show(laidName) + "/" + Show(laidDist) + ", stored " + storedName.ToString("0.#") + "/" + storedDist.ToString("0.#");
            GameLook.Logged("row text size " + nameFrom + distFrom + copyScale.ToString("0.###"), "row texts at the TGT rows' drawn size: " + Text);
        }

        private static float lastCopy, lastNameSlot, lastDistSlot;
        private static string scales = "";

        private static double? At(double? size, double from, double to) => size.HasValue ? RowTextSize.AtScale(size.Value, from, to) : (double?)null;

        private static string Show(double? v) => v.HasValue ? v.Value.ToString("0.#") : "-";

        /// <summary>The template text at its real size with a sample, auto-sized by TMP; its size then, or null.</summary>
        private static double? LayOut(TMP_Text slot, string sample)
        {
            try
            {
                string was = slot.text;
                slot.text = sample;
                slot.ForceMeshUpdate(true, true);
                float size = slot.fontSize;
                slot.text = was;
                slot.ForceMeshUpdate(true, true);
                return size > 0 ? size : (double?)null;
            }
            catch (Exception e)
            {
                GameLook.Logged("row text layout", "laying out the TGT row template failed (" + e.Message + ")");
                return null;
            }
        }

        /// <summary>A line's height per point of size in this text's font (the row-height cap).</summary>
        private static double PerPoint(TMP_Text t)
        {
            try
            {
                bool auto = t.enableAutoSizing;
                float size = t.fontSize;
                t.enableAutoSizing = false;
                float h = t.GetPreferredValues("Ag", float.PositiveInfinity, float.PositiveInfinity).y;
                t.enableAutoSizing = auto;
                t.fontSize = size;
                return size > 0 && h > 0 ? h / size : 0;
            }
            catch
            {
                return 0;
            }
        }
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
