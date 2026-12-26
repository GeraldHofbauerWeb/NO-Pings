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
    }

    /// <summary>
    /// The map's unit icon (phase 17, Seb: box-only map pings): the game's selected colour > wingman > outdated > side; a
    /// ping never recolours it (the ping box and its texts carry the ping colour), so a locked or outdated unit stays
    /// recognisable while pinged.
    /// </summary>
    public static class MapIconTint
    {
        public static HudTint Pick(bool selected, bool pinged, bool wingman, bool outdatedEnemy) =>
            HudColours.Pick(false, selected, false, wingman, outdatedEnemy);
    }

    /// <summary>
    /// The ping's own lines (phase 17, Seb 2026-12-21; the fresh-ping flash of 0.11.0 is gone): a unit ping gets a top line
    /// above its code, "TGT" on an enemy, "PNG" on a friendly ("TGT" on a friendly could read as "shoot this"); a ground
    /// ping none. Phase 18 (Seb's try): the line stays while the player has the unit locked, alone above the game's lock
    /// text (the rest is the game's look), so the unit reads as pinged and locked.
    /// </summary>
    public static class PingLines
    {
        public const string Enemy = "TGT", Friendly = "PNG";
        /// <summary>Phase 24 (Seb): the commander's mission target on a unit, and its recon point on the ground.</summary>
        public const string Commander = "CMD PRIO TGT", Recon = "RECON";

        public static string TopLine(PingLookKind kind) =>
            kind == PingLookKind.EnemyUnit ? Enemy : kind == PingLookKind.FriendlyUnit ? Friendly : null;

        /// <summary>The top line with the sender in mind: a commander target on a unit reads "CMD PRIO TGT".</summary>
        public static string TopLine(PingLookKind kind, bool commander) =>
            commander && (kind == PingLookKind.EnemyUnit || kind == PingLookKind.FriendlyUnit) ? Commander : TopLine(kind);

        /// <summary>
        /// The HUD label of a pinged unit the player has locked (phase 18): only the top line, in the place it has above the
        /// code in <see cref="HudText"/>; every other line kept as a blank, so it sits above the game's own lock text.
        /// </summary>
        public static string LockedHudText(string top, bool hasPlayer) =>
            string.IsNullOrEmpty(top) ? null : HudText(top, hasPlayer ? " " : null, " ", " ");

        /// <summary>
        /// The HUD label as the game's lock text (CombatHUD.ShowTargetInfo: "[player]\ncode\n\n\nrange"), with the top line
        /// one line above the code and one blank line added at the bottom to balance it, so the code, the gap for the icon
        /// and the range stay where the game puts them; an empty range keeps its line (a space), so nothing moves when an
        /// outdated contact loses its range.
        /// </summary>
        public static string HudText(string top, string player, string code, string range)
        {
            string game = PingLock.LabelText(player, code, string.IsNullOrEmpty(range) ? " " : range);
            return string.IsNullOrEmpty(top) ? game : top + "\n" + game + "\n ";
        }

        /// <summary>The one-line label at an edge arrow: the top line, then the code and the range.</summary>
        public static string EdgeText(string top, string code, string range)
        {
            string line = (code ?? "") + (string.IsNullOrEmpty(range) ? "" : " " + range);
            return string.IsNullOrEmpty(top) ? line : top + "\n" + line;
        }
    }

    /// <summary>
    /// The map's top line while the game's lock box is on the unit (phase 18): our box is hidden and the line sits above the
    /// game's name text; hidden with the game's texts (TargetMarker.Show(false)), at half strength while the game masks
    /// that box (TargetMarker.Mask).
    /// </summary>
    public static class LockedTopLine
    {
        /// <summary>The line's strength over the game's lock box: 0 hidden, 0.5 masked, 1 full.</summary>
        public static double Alpha(bool lockTextsShown, bool lockBoxMasked) => !lockTextsShown ? 0 : lockBoxMasked ? 0.5 : 1;
    }

    /// <summary>The full-name buttons of the tabs (phase 18, Seb): no caption column, upper case like the game's buttons.</summary>
    public static class PanelLabels
    {
        /// <summary>The PNG tab's header, after the game's "TARGET SELECTION" (phase 28, Seb).</summary>
        public const string PingsTitle = "TARGET PINGS";
        public const string PingEntireTeam = "PING ENTIRE TEAM", PingSounds = "PING SOUNDS", LockPings = "LOCK PINGS";
        /// <summary>The WP tab's switch, on two lines like its neighbours CLEAR WAYPOINTS and DONE (phase 27).</summary>
        public const string ShowRouteLines = "SHOW\nROUTE LINES";
        public const string HighlightOutdated = "HIGHLIGHT OUTDATED CONTACTS", WingmanNamesOnHud = "WINGMAN NAMES ON HUD", MyColour = "MY COLOR";
    }

    /// <summary>
    /// An outdated contact's ping shows no range (phase 17, Seb): the game's 20 m test (FactionHQ.IsTargetPositionAccurate,
    /// as the outdated colour and the "?" icon), checked at every label update, so the range is back as soon as the game
    /// calls the contact accurate again.
    /// </summary>
    public static class PingRange
    {
        /// <summary>The map box's line, as TargetMarker.Update writes infoRange: "RNG -" while outdated.</summary>
        public static string Map(bool accurate, string reading) => accurate ? MapBoxRules.RangeText(reading) : "RNG -";

        /// <summary>The HUD label's range: none while outdated (the line stays, empty).</summary>
        public static string Hud(bool accurate, string reading) => accurate && !string.IsNullOrEmpty(reading) ? reading : null;

    }

    /// <summary>A label's place on screen, its rank and how new its ping is.</summary>
    public struct LabelSpot
    {
        public double X, Y;
        /// <summary>Larger is newer (the ping's creation time).</summary>
        public double Created;
        /// <summary>Phase 24: 1 for a commander mark, which ranks above every player mark (0).</summary>
        public int Rank;

        public LabelSpot(double x, double y, double created, int rank = 0)
        {
            X = x;
            Y = y;
            Created = created;
            Rank = rank;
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
            // Phase 24 (Seb): commander marks first, then the newest within each rank.
            foreach (int i in Enumerable.Range(0, n).OrderByDescending(i => spots[i].Rank).ThenByDescending(i => spots[i].Created).ThenBy(i => i))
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

namespace NOPings.Core
{
    /// <summary>Why the game hides a unit's icon (0.35 IL).</summary>
    public enum GameHide
    {
        None,
        /// <summary>Legacy HUD (HUDUnitMarker.UpdateHidden) and physical HUD: the own gear is down, the unit no aircraft.</summary>
        GearDown,
        /// <summary>Physical HUD: CombatHUD.landingMode, the unit no aircraft.</summary>
        LandingMode,
        /// <summary>Both HUDs and the map: a downed pilot while MapOptions.showPilotIcons is off.</summary>
        PilotIconsOff,
    }

    /// <summary>
    /// Phase 19 (Seb, 2026-12-21): a pinged unit is always fully visible while its ping lasts and is shown here (not
    /// unticked in the PNG list), whatever hides it in the game; when the ping ends or is unticked the game's rules apply
    /// again at once. Ground pings and units this side does not know are not affected; the lock keeps the game's look.
    /// </summary>
    public static class PingVisibilityRules
    {
        /// <summary>The game's reason to hide a unit's icon on the HUD (legacy: gear only; physical: gear or landing mode).</summary>
        public static GameHide HudReason(bool gearDown, bool landingMode, bool isAircraft, bool isPilot, bool pilotIconsOn)
        {
            if ((gearDown || landingMode) && !isAircraft) return gearDown ? GameHide.GearDown : GameHide.LandingMode;
            if (isPilot && !pilotIconsOn) return GameHide.PilotIconsOff;
            return GameHide.None;
        }

        /// <summary>The map's only reason (UnitMapIcon.UpdateIcon / SetIcon, MapOptions.ToggleShowPilotIcons).</summary>
        public static GameHide MapReason(bool isPilot, bool pilotIconsOn) => isPilot && !pilotIconsOn ? GameHide.PilotIconsOff : GameHide.None;

        /// <summary>A unit ping forces its unit visible: active, not unticked here, the unit known to this side.</summary>
        public static bool Forced(bool pingActive, bool unticked, bool unitKnown) => pingActive && !unticked && unitKnown;

        /// <summary>Whether the icon stays hidden: the game hides it and no ping forces it.</summary>
        public static bool Hidden(GameHide reason, bool forced) => reason != GameHide.None && !forced;

        /// <summary>A unit forced before and not any more: the game's own rule must run again now.</summary>
        public static bool Restore(bool wasForced, bool forcedNow) => wasForced && !forcedNow;

        /// <summary>Never a label without its icon: our label shows only where the unit's icon is drawn (else our own icon).</summary>
        public static bool LabelNeedsOwnIcon(bool gameIconDrawn) => !gameIconDrawn;
    }
}
