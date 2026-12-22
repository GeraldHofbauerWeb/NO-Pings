using System;
using System.Collections.Generic;
using System.Linq;

namespace NOPings.Core
{
    // Phase 16 (Seb, 2026-12-21): a unit ping on the map is a copy of the game's lock box (TargetMarker), so nothing
    // conflicts when the player locks the pinged contact; crowded boxes are masked by the game's own rule.

    /// <summary>Which map texts a kind of mark shows (phase 19, Seb: one text style on the map, the lock box's).</summary>
    public enum MapTextKind
    {
        /// <summary>A unit ping's box: the square, the top line, the name and the range.</summary>
        UnitBox,
        /// <summary>A ground ping: the sender above (as infoName), its range below (as infoRange); no square.</summary>
        GroundPing,
        /// <summary>A waypoint: its title above (as infoName) only.</summary>
        Waypoint,
    }

    /// <summary>
    /// Phase 19: every NO-Pings text on the maximized map is a copy of the game's lock box texts (`infoName` above the
    /// centre, `infoRange` below, at their offsets from the lock square's centre), scaled like `TargetMarker.Update`, so
    /// names and ranges look and line up alike at every zoom. Without the lock box prefab the old labels stay.
    /// </summary>
    public static class MapTextSpec
    {
        public static bool Square(MapTextKind kind) => kind == MapTextKind.UnitBox;
        public static bool Name(MapTextKind kind) => true;
        public static bool Range(MapTextKind kind) => kind != MapTextKind.Waypoint;
        public static bool TopLine(MapTextKind kind) => kind == MapTextKind.UnitBox;

        /// <summary>The lock box's style when its prefab is there; else the pre-0.14.1 labels (the fallback).</summary>
        public static bool UsesLockBox(bool prefabThere) => prefabThere;

        /// <summary>A waypoint's map label (phase 19, Seb): the title only ("WP1"), " (done)" kept for a reached one.</summary>
        public static string WaypointLabel(string title, bool done) => (title ?? "") + (done ? " (done)" : "");

        /// <summary>The current waypoint's label stays bold.</summary>
        public static bool WaypointBold(bool current, bool done) => current && !done;
    }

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
            double distance = MaskDistance) =>
            Masked(pings?.Select(p => (p.x, p.y, p.created, 0)).ToList(), locks, distance);

        /// <summary>
        /// Phase 24 (Seb: commander markers always on top): a mark is masked by a mark of a higher rank near it (a commander
        /// mark, rank 1, over player marks, rank 0), by a newer one of the same rank, or by any game lock box.
        /// </summary>
        public static bool[] Masked(IReadOnlyList<(double x, double y, double created, int rank)> pings, IReadOnlyList<(double x, double y)> locks,
            double distance = MaskDistance)
        {
            int n = pings?.Count ?? 0;
            var masked = new bool[n];
            for (int i = 0; i < n; i++)
            {
                (double x, double y, double created, int rank) a = pings[i];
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
                    (double x, double y, double created, int rank) b = pings[j];
                    bool over = b.rank > a.rank || (b.rank == a.rank && (b.created > a.created || (b.created == a.created && j > i)));
                    if (over && Near(a.x, a.y, b.x, b.y, distance))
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
