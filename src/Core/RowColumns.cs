using System;
using System.Collections.Generic;
using System.Linq;

namespace NOPings.Core
{
    // Phase 13 (Seb, 2026-12-21): the rows of the PNG, WP and WING lists cannot run over the list box's right border any
    // more. A row is the main label on the left (after the box and the icon) and a right-aligned group of fixed columns,
    // laid out from the row's right edge inward; a PNG row has the sender in front of the group. Widths come from the
    // game (measured text); the rules are here.

    /// <summary>The text of a PNG row: the main label and the info at its end ("You | Hc76 | 4.7nm", phase 20).</summary>
    public static class PingRowText
    {
        /// <summary>
        /// The main label: a unit ping's code ("MBT"); none for a ground ping (Seb, 2026-12-21: just the circle, then the
        /// info at the end) and none for a unit this client does not know (its sender is at the end already).
        /// </summary>
        public static string MainLabel(PingLabelLayout layout) =>
            layout != null && (layout.Kind == PingLookKind.EnemyUnit || layout.Kind == PingLookKind.FriendlyUnit) ? layout.Top ?? "" : "";

        /// <summary>
        /// The grid and range columns, exactly as the TGT row (phase 20, Seb: TargetListSelector_UnitItem.Update writes "?"
        /// in the grid's place while the side does not know the unit's position to 100 m, own-side units never, and keeps
        /// the range to the known position): "?" and the range; grid and range as soon as it knows. Phase 19's single "?"
        /// without a range is gone.
        /// </summary>
        public static (string grid, string range) Columns(bool unknownPosition, string grid, string range) =>
            unknownPosition ? ("?", range ?? "") : (grid ?? "", range ?? "");

        /// <summary>
        /// Whether a row shows "?": a unit ping of another side whose position the side does not know to 100 m (the TGT row
        /// shows the grid for every own-side unit, and a ground ping has its point).
        /// </summary>
        public static bool UnknownPosition(bool unitPing, bool ownSide, bool accurate100) => unitPing && !ownSide && !accurate100;

        /// <summary>The TGT row's threshold for "?" (TargetListSelector_UnitItem.ShouldShowGrid: IsTargetPositionAccurate(unit, 100)).</summary>
        public const float RowAccuracyMetres = 100f;

        /// <summary>The values joined as the row reads them, empty ones left out: "You | Hc76 | 4.7nm" (phase 20).</summary>
        public static string Line(params string[] values) => string.Join(" | ", values.Where(v => !string.IsNullOrEmpty(v)));
    }

    /// <summary>The longest values a column can hold, measured in the game for its fixed width.</summary>
    public static class ColumnSamples
    {
        /// <summary>
        /// Distances whose readings are the longest of each form of UnitConverter.DistanceReading (0.35 IL): metric "914m"
        /// (below 1 km), "10.0km" (1 to 10 km, one decimal), "28km" and "150km" (above 10 km, none); imperial "1000yd"
        /// (below 1000 yd), "5.4nm", "15.1nm", "81.0nm" (one decimal). The game side makes every digit the widest one.
        /// </summary>
        public static readonly double[] RangeMetres = { 914, 9_999, 28_000, 150_000 };

        /// <summary>The range column's samples in the player's unit system, read with the game's own format.</summary>
        public static IEnumerable<string> Range(Func<double, string> format) => RangeMetres.Select(format);

        /// <summary>
        /// The grid column's: GridLabels.GetGridPosition is a capital (the 10 km column, from "A"), a small letter (the
        /// 1 km column, "a" to "j") and two digits (0.35 IL), so every label has four characters ("Hc76").
        /// </summary>
        public static IEnumerable<string> Grid() => new[] { "Md88", "Wh88", "Hc76" };

        /// <summary>The WP height column's: every preset of the system and a height between them ("12.3k m", "40.5k ft").</summary>
        public static IEnumerable<string> Height(bool imperial)
        {
            for (int i = 0; i < WaypointHeights.Count; i++) yield return WaypointHeights.ShortText(WaypointHeights.Metres(i, imperial), imperial);
            yield return WaypointHeights.ShortText(12_345, imperial);
            yield return WaypointHeights.ShortText(850, imperial);
        }

        /// <summary>The WP range column's: the ranges and "done".</summary>
        public static IEnumerable<string> RangeOrDone(Func<double, string> format) => Range(format).Concat(new[] { WaypointRowText.Done });

        /// <summary>A sample with every digit made <paramref name="digit"/> (the font's widest), so no reading is wider.</summary>
        public static string WithDigit(string text, char digit) =>
            text == null ? "" : new string(text.Select(c => c >= '0' && c <= '9' ? digit : c).ToArray());
    }

    /// <summary>The WP row's columns: height, then range or "done".</summary>
    public static class WaypointRowText
    {
        public const string Done = "done";

        public static string RangeOrDone(bool done, string range) => done ? Done : range ?? "";
    }

    /// <summary>A stretch of a row, measured from its left edge.</summary>
    public struct RowSpan
    {
        public double X, Width;

        public RowSpan(double x, double width)
        {
            X = x;
            Width = Math.Max(0, width);
        }

        public double Right => X + Width;
    }

    /// <summary>Where a row's parts go (from the row's left edge), and what had to be cut.</summary>
    public sealed class RowLayout
    {
        public RowSpan Main;
        /// <summary>The sender's place; width 0 without a sender column.</summary>
        public RowSpan Sender;
        /// <summary>The fixed columns, left to right.</summary>
        public RowSpan[] Columns = Array.Empty<RowSpan>();
        /// <summary>The separator in front of each column ("|"), left to right; width 0 where one is not drawn.</summary>
        public RowSpan[] Separators = Array.Empty<RowSpan>();
        public bool MainCut, SenderCut;
    }

    /// <summary>The room a row's texts have and the sizes of its fixed parts.</summary>
    public sealed class RowSpace
    {
        /// <summary>Where the main label starts (after the box and the icon).</summary>
        public double Left;
        /// <summary>The last x any text may use: the row's width less the scrollbar while it shows and any row button.</summary>
        public double Right;
        /// <summary>A separator's width ("|" with a space on each side).</summary>
        public double Separator;
        /// <summary>The least room between the main label and the right group.</summary>
        public double Gap;
        /// <summary>What a cut sender keeps at least ("Abc…"; phase 13), or just "…" (phase 15, a PNG row).</summary>
        public double SenderMin;
        /// <summary>
        /// Phase 15 (Seb, 2026-12-21): the main label is never cut (a PNG row's unit code, at most 6 characters); the
        /// sender gives way alone, down to <see cref="SenderMin"/> and then to nothing.
        /// </summary>
        public bool MainFixed;
    }

    public static class RowColumns
    {
        /// <summary>The sender takes at most this share of the row's text room, then it is cut ("Player…").</summary>
        public const double SenderShare = 0.4;

        /// <summary>
        /// Lays a row out from the right edge inward: the fixed columns at their widths (empty ones keep their place, so the
        /// rows stay aligned; a separator is drawn only between two filled parts), the sender in front of them taking what
        /// is left up to <see cref="SenderShare"/>, the main label from <see cref="RowSpace.Left"/> to the rest. When the
        /// room is short the sender is cut first (down to <see cref="RowSpace.SenderMin"/>), then the main label.
        /// </summary>
        /// <param name="mainWanted">The main label's full width; 0 without one.</param>
        /// <param name="senderWanted">The sender's full width; null without a sender column, 0 for an empty one.</param>
        /// <param name="widths">The fixed columns' widths, left to right.</param>
        /// <param name="filled">Which columns have text (null: all).</param>
        public static RowLayout Lay(RowSpace space, double mainWanted, double? senderWanted, IReadOnlyList<double> widths, IReadOnlyList<bool> filled = null)
        {
            widths = widths ?? Array.Empty<double>();
            int n = widths.Count;
            bool Filled(int i) => filled == null || (i < filled.Count && filled[i]);
            var layout = new RowLayout { Columns = new RowSpan[n], Separators = new RowSpan[n] };
            double right = Math.Max(space.Left, space.Right);
            double x = right;
            for (int i = n - 1; i >= 0; i--)
            {
                double w = Math.Max(0, widths[i]);
                layout.Columns[i] = new RowSpan(x - w, w);
                x -= w;
                bool hasLeftNeighbour = i > 0 || senderWanted.HasValue;
                if (!hasLeftNeighbour) continue;
                bool leftFilled = i > 0 ? Filled(i - 1) : senderWanted.Value > 0;
                double s = Math.Max(0, space.Separator);
                layout.Separators[i] = new RowSpan(x - s, leftFilled && Filled(i) ? s : 0);
                x -= s;
            }
            double group = x;
            double area = Math.Max(0, right - space.Left);
            double mainNeed = mainWanted > 0 ? mainWanted + Math.Max(0, space.Gap) : 0;
            if (senderWanted.HasValue)
            {
                double room = Math.Max(0, group - space.Left);
                double wanted = Math.Max(0, senderWanted.Value);
                double sender = Math.Min(wanted, SenderShare * area);
                if (space.MainFixed)
                {
                    // The code keeps its room; the sender takes what is left, at least its "…", else nothing.
                    double left = Math.Max(0, room - mainNeed);
                    if (sender > left) sender = left >= Math.Min(wanted, Math.Max(0, space.SenderMin)) ? left : 0;
                }
                else if (sender + mainNeed > room) sender = Math.Max(Math.Min(wanted, Math.Max(0, space.SenderMin)), room - mainNeed);
                sender = Math.Min(sender, room);
                layout.Sender = new RowSpan(group - sender, sender);
                layout.SenderCut = sender < wanted - 0.01;
                group -= sender;
            }
            else layout.Sender = new RowSpan(group, 0);
            double mainRight = n > 0 || senderWanted.HasValue ? group - (mainWanted > 0 ? Math.Max(0, space.Gap) : 0) : right;
            layout.Main = new RowSpan(space.Left, space.MainFixed ? Math.Max(mainWanted, mainRight - space.Left) : mainRight - space.Left);
            layout.MainCut = mainWanted > layout.Main.Width + 0.01;
            return layout;
        }

        /// <summary>A fixed column's width: the widest of its samples and of the values the rows show now.</summary>
        public static double Width(Func<string, double> measure, IEnumerable<string> samples, IEnumerable<string> current = null)
        {
            double w = 0;
            foreach (string s in (samples ?? Enumerable.Empty<string>()).Concat(current ?? Enumerable.Empty<string>()))
                if (!string.IsNullOrEmpty(s)) w = Math.Max(w, measure(s));
            return w;
        }
    }

    /// <summary>
    /// The tab titles (phase 13, Seb 2026-12-21): every title is the TGT title's size, never shrunk; a long title that does
    /// not fit at that size gives way to its short form ("GROUP MANAGEMENT AND SETTINGS" → "GROUP AND SETTINGS").
    /// </summary>
    public static class PanelTitle
    {
        /// <summary>
        /// Where the title's copy goes in our column: its centre from the column's left edge and its width in its own units. The
        /// TGT title is drawn at half scale, so its width in the panel has to be scaled back up (until 0.18.0 it was not, and
        /// the text sat 20 px left of the middle).
        /// </summary>
        public static (double centre, double width) Place(double left, double width, double columnLeft, double scale) =>
            (left - columnLeft + width / 2, width / (Math.Abs(scale) > 1e-6 ? Math.Abs(scale) : 1));

        public static bool Fits(double neededWidth, double availableWidth) => availableWidth > 0 && neededWidth <= availableWidth + 0.01;

        /// <summary>The long title when it fits, else the short one (which then shows at the same size too).</summary>
        public static string Pick(string longTitle, string shortTitle, Func<string, double> widthAtTgtSize, double availableWidth) =>
            string.IsNullOrEmpty(shortTitle) || Fits(widthAtTgtSize(longTitle), availableWidth) ? longTitle : shortTitle;
    }
}
