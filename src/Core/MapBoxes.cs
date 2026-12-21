using System;
using System.Collections.Generic;

namespace NOPings.Core
{
    // Phase 16 (Seb, 2026-12-21): a unit ping on the map is a copy of the game's lock box (TargetMarker), so nothing
    // conflicts when the player locks the pinged contact; crowded boxes are masked by the game's own rule.

    /// <summary>The game's lock-box rules (TargetMarker, 0.35 IL) as the ping boxes use them.</summary>
    public static class MapBoxRules
    {
        /// <summary>TargetMarker.DynamicHide: a box within this many units (transform.position) of a newer one is masked.</summary>
        public const double MaskDistance = 80;

        /// <summary>TargetMarker.Update: 1 on the maximized map, 0.5 on the minimap, over the map image's scale.</summary>
        public static double Scale(bool maximized, double mapImageScale) =>
            (maximized ? 1 : 0.5) / (Math.Abs(mapImageScale) > 1e-9 ? mapImageScale : 1);

        /// <summary>Lock wins: while the unit has the game's lock box, the ping's box and texts hide.</summary>
        public static bool Shows(bool lockBox) => !lockBox;

        /// <summary>The texts only with the target-info option on the maximized map (TargetMarker.Show(false) otherwise).</summary>
        public static bool ShowsTexts(bool showTargetInfo, bool maximized) => showTargetInfo && maximized;

        /// <summary>The box's strength: full, or half when masked (Seb: still readable as a ping).</summary>
        public static double Alpha(bool masked) => masked ? 0.5 : 1;

        /// <summary>The name line as infoName shows it: the unit's code.</summary>
        public static string NameText(string code) => code ?? "";

        /// <summary>The range line as TargetMarker writes infoRange: "RNG " and the reading; none without an own aircraft.</summary>
        public static string RangeText(string reading) => string.IsNullOrEmpty(reading) ? "" : "RNG " + reading;

        /// <summary>
        /// Which ping marks are masked: one within <see cref="MaskDistance"/> of a NEWER ping mark (as the game masks a lock box
        /// with a later one near it), or of ANY game lock box. On the maximized map only; the minimap shows boxes alone.
        /// </summary>
        public static bool[] Masked(IReadOnlyList<(double x, double y, double created)> pings, IReadOnlyList<(double x, double y)> locks,
            double distance = MaskDistance)
        {
            int n = pings?.Count ?? 0;
            var masked = new bool[n];
            for (int i = 0; i < n; i++)
            {
                (double x, double y, double created) a = pings[i];
                if (locks != null)
                    foreach ((double x, double y) l in locks)
                        if (Near(a.x, a.y, l.x, l.y, distance))
                        {
                            masked[i] = true;
                            break;
                        }
                if (masked[i]) continue;
                for (int j = 0; j < n; j++)
                {
                    if (j == i) continue;
                    (double x, double y, double created) b = pings[j];
                    bool newer = b.created > a.created || (b.created == a.created && j > i);
                    if (newer && Near(a.x, a.y, b.x, b.y, distance))
                    {
                        masked[i] = true;
                        break;
                    }
                }
            }
            return masked;
        }

        private static bool Near(double ax, double ay, double bx, double by, double d)
        {
            double dx = ax - bx, dy = ay - by;
            return dx * dx + dy * dy < d * d;
        }
    }
}
