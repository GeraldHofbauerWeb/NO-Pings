using System;
using System.Collections.Generic;
using System.Linq;

namespace NOPings.Core
{
    // Phase 15 (Seb, 2026-12-21): sizes, insets and distances taken the way the game has them.

    /// <summary>
    /// The size of a row's texts: the size the TGT rows show. Their texts are auto-sized, so a template the game never
    /// drew holds its stored size (0.11.0 took that, about twice too big). The order: a TGT row the game has drawn; else
    /// the template laid out once at the row's height with a sample; else the stored size. Never above what fits the row.
    /// </summary>
    public static class RowTextSize
    {
        public enum Source
        {
            DrawnTgtRow,
            LaidOutTemplate,
            Stored,
        }

        /// <param name="lineHeightPerPoint">A line's height per point of size in this font (preferred height / size).</param>
        public static double Pick(double? drawn, double? laidOut, double stored, double rowHeight, double lineHeightPerPoint, out Source source)
        {
            double size;
            if (drawn.HasValue && drawn.Value > 0)
            {
                size = drawn.Value;
                source = Source.DrawnTgtRow;
            }
            else if (laidOut.HasValue && laidOut.Value > 0)
            {
                size = laidOut.Value;
                source = Source.LaidOutTemplate;
            }
            else
            {
                size = stored;
                source = Source.Stored;
            }
            if (rowHeight > 0 && lineHeightPerPoint > 0) size = Math.Min(size, rowHeight / lineHeightPerPoint);
            return Math.Max(1, size);
        }

        /// <summary>
        /// A text size drawn at one scale as the size that looks the same at another (Seb, 2026-12-21, the fourth try at the
        /// tab rows: the copies sit at scale 1 under the row while the TGT row's texts carry the template's own scale, so the
        /// same number drew bigger): <paramref name="size"/> x <paramref name="fromScale"/> / <paramref name="toScale"/>. The
        /// scales are relative to each text's own MFD screen; an unknown scale (0 or less) leaves the size as it is.
        /// </summary>
        public static double AtScale(double size, double fromScale, double toScale) =>
            fromScale > 1e-6 && toScale > 1e-6 && !double.IsNaN(fromScale) && !double.IsNaN(toScale) ? size * fromScale / toScale : size;

        /// <summary>The largest of the sizes the drawn TGT rows show (a long name may have shrunk in its row); null without one.</summary>
        public static double? Drawn(IEnumerable<double> shownSizes)
        {
            List<double> sizes = (shownSizes ?? Enumerable.Empty<double>()).Where(s => s > 0 && !double.IsNaN(s)).ToList();
            return sizes.Count > 0 ? sizes.Max() : (double?)null;
        }
    }

    /// <summary>
    /// The TGT filter box's inner insets (phase 15): at the top from the box's top to its topmost control (RESET FILTER),
    /// at the bottom from its lowest control (CLEAR TARGETS) to the box's bottom. 0.11.0 took the top one to CLEAR TARGETS,
    /// which sits in the second row, and used it above and below.
    /// </summary>
    public static class BoxInsets
    {
        /// <param name="controls">Each control's bottom and top (y up).</param>
        public static (double top, double bottom) Of(double boxBottom, double boxTop, IEnumerable<(double bottom, double top)> controls)
        {
            List<(double bottom, double top)> c = (controls ?? Enumerable.Empty<(double, double)>()).ToList();
            if (c.Count == 0) return (0, 0);
            double top = boxTop - c.Max(x => x.top), bottom = c.Min(x => x.bottom) - boxBottom;
            return (Math.Max(0, top), Math.Max(0, bottom));
        }
    }

    /// <summary>
    /// Phase 20 (Seb's 0.14.2 test, 2026-12-21: the last column clipped at the box's right edge again; the code and "WP1"
    /// right behind the icon): where a row's texts may end and where its main label starts.
    /// </summary>
    public static class RowEdges
    {
        /// <summary>
        /// The right inset from the row's right edge: the TGT row's own, from its distance text's right edge LESS that text's
        /// right margin (TMP margin; 0.10.1 to 0.14.2 measured the rect only and set the copies' margins to zero), counted
        /// from the visible edge when the list's viewport cuts the row (<paramref name="viewportRight"/> NaN: none known).
        /// </summary>
        public static double RightInset(double rowRight, double viewportRight, double tgtTextRight, double tgtTextRightMargin)
        {
            double own = RowInset.Right(rowRight, tgtTextRight - Math.Max(0, tgtTextRightMargin));
            double cut = double.IsNaN(viewportRight) ? 0 : Math.Max(0, rowRight - viewportRight);
            return cut + own;
        }

        /// <summary>
        /// The main label's start right behind the icon: the icon's right edge plus the row's own gap between its checkbox
        /// and its icon (at least 2, at most 12); 4 without a checkbox. The TGT row's lased / incoming-missile space between
        /// icon and name is not needed in PNG and WP (Seb).
        /// </summary>
        public static double AfterIcon(double iconLeft, double iconRight, double? boxRight)
        {
            double gap = boxRight.HasValue ? iconLeft - boxRight.Value : 4;
            return iconRight + Math.Max(2, Math.Min(12, gap));
        }
    }

    /// <summary>The TGT row's own inner right inset: from its distance text's right edge to the row's (0 to 30 px).</summary>
    public static class RowInset
    {
        public const double Most = 30;

        public static double Right(double rowRight, double textRight) => Math.Max(0, Math.Min(Most, rowRight - textRight));
    }

    /// <summary>
    /// Every range NO-Pings shows, measured as the game measures its own (phase 15, Seb: "use the same system as
    /// vanilla"; 0.35 IL: CombatHUD.ShowTargetInfo, PhysicalHMDCenter.UpdateTargetInfo, the TGT rows, the map's lock box,
    /// the objective list): FastMath.Distance from the player's aircraft, in 3D, read by UnitConverter.DistanceReading.
    /// The game side calls the game's own functions; these are the rules around them.
    /// </summary>
    public static class GameDistance
    {
        /// <summary>The 3D distance, as FastMath.Distance (heights count).</summary>
        public static double Metres((double x, double y, double z) a, (double x, double y, double z) b)
        {
            double dx = a.x - b.x, dy = a.y - b.y, dz = a.z - b.z;
            return Math.Sqrt(dx * dx + dy * dy + dz * dz);
        }

        /// <summary>
        /// The point a ping's range goes to: for a unit ping the viewer's faction's known position of the unit (the last
        /// seen place of an outdated contact), else the ping's own point (a ground ping on the ground, a waypoint at its
        /// height).
        /// </summary>
        public static (double x, double y, double z) Target((double x, double y, double z)? known, (double x, double y, double z) own) =>
            known ?? own;

        /// <summary>The range text: none without an own aircraft (as the game), else the game's reading of the 3D distance.</summary>
        public static string Reading((double x, double y, double z)? aircraft, (double x, double y, double z) target, Func<double, string> format) =>
            aircraft.HasValue ? format(Metres(aircraft.Value, target)) : "";
    }

    /// <summary>
    /// The game's "?" icon for an outdated air contact on the HUD (phase 15, Seb 2026-12-21): GameAssets.targetUnitSpriteOld,
    /// which the game shows only on a LOCKED outdated contact, also on an unlocked outdated aircraft or helicopter; a
    /// locked one stays the game's, ground and sea contacts keep their icon, a minimized marker its minimized sprite.
    /// </summary>
    public static class OutdatedAirIcon
    {
        public static bool Shows(bool outdated, bool air, bool minimized, bool locked) => outdated && air && !minimized && !locked;
    }
}
