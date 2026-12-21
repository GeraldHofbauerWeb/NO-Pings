using System;
using System.Collections.Generic;
using System.Linq;

namespace NOPings.Core
{
    // Phase 14 (Seb, 2026-12-21): outdated contacts on the HUD, pings that recolour a unit like a lock does, a fresh-ping
    // flash, labels exactly like the lock's, and no stacked labels. The rules are here; the game side applies them.

    /// <summary>What decides a HUD unit marker's colour (one applies, in this order).</summary>
    public enum HudTint
    {
        /// <summary>The game's missile warning flash (HUDUnitMarker.flashing, MarkerInput.isFlashing): left to the game.</summary>
        GameWarning,
        /// <summary>The player's own lock (the game's selected green): left to the game.</summary>
        GameLock,
        /// <summary>A unit ping: the "Enemy unit ping" orange or the "Friendly unit ping" teal.</summary>
        Ping,
        /// <summary>A wingman's aircraft: the wingman colour.</summary>
        Wingman,
        /// <summary>An enemy contact the game calls outdated: the outdated colour, at the game's alpha.</summary>
        Outdated,
        /// <summary>The game's side colour.</summary>
        Side,
    }

    public static class HudColours
    {
        /// <summary>The colour order: missile warning (game) > lock (game) > ping > wingman > outdated > side.</summary>
        public static HudTint Pick(bool missileWarning, bool locked, bool pinged, bool wingman, bool outdatedEnemy) =>
            missileWarning ? HudTint.GameWarning
            : locked ? HudTint.GameLock
            : pinged ? HudTint.Ping
            : wingman ? HudTint.Wingman
            : outdatedEnemy ? HudTint.Outdated
            : HudTint.Side;

        /// <summary>
        /// The same at a moment of the ping's flash (<see cref="PingFlash"/>): while it shows the unit's normal colour, the
        /// ping is left out of the order (the wingman, outdated or side colour shows).
        /// </summary>
        public static HudTint PickAt(bool missileWarning, bool locked, bool pinged, double flashAge, bool wingman, bool outdatedEnemy) =>
            Pick(missileWarning, locked, pinged && PingFlash.ShowsPingColour(flashAge), wingman, outdatedEnemy);
    }

    /// <summary>
    /// A fresh unit ping flashes twice between the unit's normal colour and the ping colour, then stays in the ping colour
    /// (Seb, 2026-12-21: red, orange, red, orange; blue, teal, blue, teal). Every ping flashes, one's own too (it confirms
    /// the ping landed). Never the game's warning colour, and only twice, so it cannot pass for a missile warning.
    /// </summary>
    public static class PingFlash
    {
        /// <summary>One step of the flash, in seconds.</summary>
        public const double Segment = 0.25;
        public const int Flashes = 2;

        /// <summary>From then on the ping colour stays: normal, ping, normal, ping (0.75 s).</summary>
        public static double Duration => Segment * (2 * Flashes - 1);

        /// <summary>Whether the ping colour shows <paramref name="flashAge"/> seconds after the ping was first seen here.</summary>
        public static bool ShowsPingColour(double flashAge)
        {
            if (double.IsNaN(flashAge) || flashAge < 0 || flashAge >= Duration) return true;
            return (int)Math.Floor(flashAge / Segment) % 2 == 1;
        }

        /// <summary>Still flashing (a view repaints every frame until then).</summary>
        public static bool Flashing(double flashAge) => !double.IsNaN(flashAge) && flashAge >= 0 && flashAge < Duration;
    }

    /// <summary>
    /// When this client first saw each ping, so the HUD and the map flash in step and from the moment it arrived. A ping
    /// first seen when already older than <see cref="FreshWithin"/> (joining late, a view opened later) does not flash.
    /// </summary>
    public sealed class FlashClock
    {
        public const double FreshWithin = 2;

        private readonly Dictionary<(ulong, uint), double> start = new Dictionary<(ulong, uint), double>();

        /// <summary>Seconds since the ping was first seen here; infinite for one that came in old.</summary>
        public double FlashAge(ulong sender, uint id, double pingAge, double now)
        {
            var key = (sender, id);
            if (!start.TryGetValue(key, out double s))
            {
                s = pingAge <= FreshWithin ? now : double.NegativeInfinity;
                start[key] = s;
            }
            return double.IsNegativeInfinity(s) ? double.PositiveInfinity : now - s;
        }

        /// <summary>Forgets pings that are gone.</summary>
        public void Prune(ICollection<(ulong, uint)> alive)
        {
            foreach ((ulong, uint) key in start.Keys.Where(k => !alive.Contains(k)).ToList()) start.Remove(key);
        }

        public int Count => start.Count;
    }

    /// <summary>A label's place on screen and how new its ping is.</summary>
    public struct LabelSpot
    {
        public double X, Y;
        /// <summary>Larger is newer (the ping's creation time).</summary>
        public double Created;

        public LabelSpot(double x, double y, double created)
        {
            X = x;
            Y = y;
            Created = created;
        }
    }

    /// <summary>
    /// (2e, Seb 2026-12-21) No stacked labels, on the HUD and the map: within a small area around a shown label (scaled
    /// with the label size) only the newest ping's label shows; the others there keep only their colour.
    /// </summary>
    public static class LabelSpread
    {
        /// <summary>The area around a shown label, in label sizes (the font size on screen).</summary>
        public const double AreaWidth = 4, AreaHeight = 5;

        public static bool[] Shown(IReadOnlyList<LabelSpot> spots, double labelSize)
        {
            int n = spots?.Count ?? 0;
            var shown = new bool[n];
            double w = AreaWidth * Math.Max(0, labelSize), h = AreaHeight * Math.Max(0, labelSize);
            var kept = new List<LabelSpot>();
            foreach (int i in Enumerable.Range(0, n).OrderByDescending(i => spots[i].Created).ThenBy(i => i))
            {
                LabelSpot s = spots[i];
                if (kept.Any(k => Math.Abs(k.X - s.X) < w && Math.Abs(k.Y - s.Y) < h)) continue;
                shown[i] = true;
                kept.Add(s);
            }
            return shown;
        }
    }

    /// <summary>Which sprite a pinged unit's HUD marker shows.</summary>
    public enum HudSprite
    {
        /// <summary>The unit's own icon, as the game shows it unpinged.</summary>
        Own,
        /// <summary>GameAssets.targetUnitSpriteFriendly: the X the game shows on a locked friendly, a friendly-fire warning.</summary>
        FriendlyLock,
    }

    public static class PingHudSprite
    {
        /// <summary>A ping only recolours and labels: always the unit's own icon, never the lock's X on a friendly.</summary>
        public static HudSprite Of(bool friendly) => HudSprite.Own;
    }

    /// <summary>The colour distance CIEDE2000 between sRGB colours, to keep the ping colours apart from the others.</summary>
    public static class ColourDistance
    {
        public static double DeltaE2000(string hexA, string hexB)
        {
            (double l1, double a1, double b1) = Lab(hexA);
            (double l2, double a2, double b2) = Lab(hexB);
            return DeltaE2000(l1, a1, b1, l2, a2, b2);
        }

        /// <summary>CIE L*a*b* (D65) of "#RRGGBB".</summary>
        public static (double l, double a, double b) Lab(string hex)
        {
            if (!PlayerColours.TryParse(hex, out (byte r, byte g, byte b) c)) throw new ArgumentException("not a colour: " + hex);
            double r = Linear(c.r), g = Linear(c.g), b = Linear(c.b);
            double x = (0.4124564 * r + 0.3575761 * g + 0.1804375 * b) / 0.95047;
            double y = 0.2126729 * r + 0.7151522 * g + 0.0721750 * b;
            double z = (0.0193339 * r + 0.1191920 * g + 0.9503041 * b) / 1.08883;
            double fx = F(x), fy = F(y), fz = F(z);
            return (116 * fy - 16, 500 * (fx - fy), 200 * (fy - fz));
        }

        private static double Linear(byte v)
        {
            double c = v / 255.0;
            return c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
        }

        private static double F(double t) => t > 216.0 / 24389 ? Math.Pow(t, 1.0 / 3) : (24389.0 / 27 * t + 16) / 116;

        private static double Rad(double deg) => deg * Math.PI / 180;

        /// <summary>CIEDE2000 (Sharma, Wu, Dalal 2005) of two L*a*b* colours.</summary>
        public static double DeltaE2000(double l1, double a1, double b1, double l2, double a2, double b2)
        {
            double c1 = Math.Sqrt(a1 * a1 + b1 * b1), c2 = Math.Sqrt(a2 * a2 + b2 * b2), cb = (c1 + c2) / 2;
            double g = 0.5 * (1 - Math.Sqrt(Math.Pow(cb, 7) / (Math.Pow(cb, 7) + Math.Pow(25, 7))));
            double a1p = (1 + g) * a1, a2p = (1 + g) * a2;
            double c1p = Math.Sqrt(a1p * a1p + b1 * b1), c2p = Math.Sqrt(a2p * a2p + b2 * b2);
            double h1p = c1p == 0 ? 0 : (Math.Atan2(b1, a1p) * 180 / Math.PI + 360) % 360;
            double h2p = c2p == 0 ? 0 : (Math.Atan2(b2, a2p) * 180 / Math.PI + 360) % 360;
            double dLp = l2 - l1, dCp = c2p - c1p, dhp;
            if (c1p * c2p == 0) dhp = 0;
            else if (Math.Abs(h2p - h1p) <= 180) dhp = h2p - h1p;
            else if (h2p - h1p > 180) dhp = h2p - h1p - 360;
            else dhp = h2p - h1p + 360;
            double dHp = 2 * Math.Sqrt(c1p * c2p) * Math.Sin(Rad(dhp / 2));
            double lbp = (l1 + l2) / 2, cbp = (c1p + c2p) / 2, hbp;
            if (c1p * c2p == 0) hbp = h1p + h2p;
            else if (Math.Abs(h1p - h2p) <= 180) hbp = (h1p + h2p) / 2;
            else if (h1p + h2p < 360) hbp = (h1p + h2p + 360) / 2;
            else hbp = (h1p + h2p - 360) / 2;
            double t = 1 - 0.17 * Math.Cos(Rad(hbp - 30)) + 0.24 * Math.Cos(Rad(2 * hbp)) + 0.32 * Math.Cos(Rad(3 * hbp + 6)) - 0.20 * Math.Cos(Rad(4 * hbp - 63));
            double dTheta = 30 * Math.Exp(-Math.Pow((hbp - 275) / 25, 2));
            double rc = 2 * Math.Sqrt(Math.Pow(cbp, 7) / (Math.Pow(cbp, 7) + Math.Pow(25, 7)));
            double sl = 1 + 0.015 * Math.Pow(lbp - 50, 2) / Math.Sqrt(20 + Math.Pow(lbp - 50, 2));
            double sc = 1 + 0.045 * cbp, sh = 1 + 0.015 * cbp * t;
            double rt = -Math.Sin(Rad(2 * dTheta)) * rc;
            double dl = dLp / sl, dc = dCp / sc, dh = dHp / sh;
            return Math.Sqrt(dl * dl + dc * dc + dh * dh + rt * dc * dh);
        }
    }
}
