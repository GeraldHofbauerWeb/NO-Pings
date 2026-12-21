using System.Collections.Generic;
using System;
using System.Globalization;
using System.Linq;

namespace NOPings.Core
{
    /// <summary>
    /// Phase 12 (Seb, 2026-12-21): a pinged unit on the HUD looks like a locked target in its side colour; the player's own
    /// lock wins. The look is the game's (HUDUnitMarker.SelectMarker, PhysicalHUDMarkerManager.SetupMarkerForUnit's
    /// selected branch), the label is built like CombatHUD.targetInfo (CombatHUD.ShowTargetInfo, 0.35 IL).
    /// </summary>
    public static class PingLock
    {
        /// <summary>
        /// The HUD label's colour: false (phase 14, Seb: the label turns orange or teal with the unit, as a lock turns it
        /// green) takes the ping colour, true the sender's.
        /// </summary>
        public const bool HudLabelInSenderColour = false;

        /// <summary>
        /// Lock wins: NO-Pings shows its lock look only for a pinged unit this client knows and the player has not locked
        /// or selected himself; while he has, the game's own lock shows alone, and the ping's comes back when it ends.
        /// </summary>
        public static bool ShowsPingLook(bool pinged, bool unitKnown, bool lockedByPlayer) => pinged && unitKnown && !lockedByPlayer;

        /// <summary>
        /// The label as CombatHUD.ShowTargetInfo writes targetInfo: a player's name and a line break for an aircraft with a
        /// player, then the code, three line breaks (the marker sits between), the range.
        /// </summary>
        public static string LabelText(string playerName, string code, string range) =>
            (string.IsNullOrEmpty(playerName) ? "" : playerName + "\n") + (code ?? "") + "\n\n\n" + (range ?? "");

        public static string LabelColour(string pingColour, string senderColour) => HudLabelInSenderColour ? senderColour : pingColour;
    }

    /// <summary>
    /// The game's HUD size settings (0.35 IL), for the cockpit overlay's labels and icons:
    /// - the legacy (canvas) HUD: its target label CombatHUD.targetInfo takes PlayerSettings.hmdTextSize
    ///   (CombatHUD.RefreshSettings), its unit markers hmdIconSize (HUDUnitMarker.CustomizeIcon: scale * hmdIconSize);
    /// - the physical HUD: its texts hudTextSize (HUDApp.RefreshSettings for the HUD app), its unit icons
    ///   Clamp(unitIconScaling, 75, 150) / 100 (PhysicalHUDScaling.UnitIconFactor).
    /// Defaults (PlayerSettings.LoadPrefs): hmdIconSize 30, hudTextSize 40, hmdTextSize 40, unitIconScaling 100.
    /// </summary>
    public static class HudSizes
    {
        public const double DefaultHmdIconSize = 30, DefaultTextSize = 40, DefaultUnitIconScaling = 100;

        /// <summary>
        /// Phase 14 (2a): a ping label is a copy of the game's lock text and takes its size as the game set it
        /// (CombatHUD.RefreshSettings: (int)hmdTextSize; the physical HUD's PhysicalTextScaler); without the game's text,
        /// the setting as RefreshSettings rounds it.
        /// </summary>
        public static double LabelSize(double gameTextSize, bool physical, double hudTextSize, double hmdTextSize) =>
            gameTextSize > 0 && !double.IsNaN(gameTextSize) ? gameTextSize : Math.Floor(TextSize(physical, hudTextSize, hmdTextSize));

        /// <summary>The text size in the HUD's own units: hmdTextSize on the legacy HUD, hudTextSize on the physical one.</summary>
        public static double TextSize(bool physical, double hudTextSize, double hmdTextSize)
        {
            double v = physical ? hudTextSize : hmdTextSize;
            return double.IsNaN(v) || v <= 0 ? DefaultTextSize : v;
        }

        /// <summary>The icon factor against the defaults: hmdIconSize / 30 on the legacy HUD, the physical UnitIconFactor there.</summary>
        public static double IconFactor(bool physical, double hmdIconSize, double unitIconScaling)
        {
            if (physical) return Math.Max(75, Math.Min(150, double.IsNaN(unitIconScaling) ? DefaultUnitIconScaling : unitIconScaling)) / 100;
            return double.IsNaN(hmdIconSize) || hmdIconSize <= 0 ? 1 : hmdIconSize / DefaultHmdIconSize;
        }
    }

    /// <summary>Which colour a PNG row's icon takes (phase 12: no frame; a unit's icon in its HUD side colour, as on the HUD).</summary>
    public enum RowIconTint
    {
        Sender,
        Hostile,
        Friendly,
    }

    public static class PingRows
    {
        public static RowIconTint IconTint(PingLookKind kind) =>
            kind == PingLookKind.EnemyUnit ? RowIconTint.Hostile : kind == PingLookKind.FriendlyUnit ? RowIconTint.Friendly : RowIconTint.Sender;

        /// <summary>
        /// The PNG tab's one line next to CLEAR PINGS (Seb, 2026-12-21: the rest of the grey text goes): where the own
        /// pings go.
        /// </summary>
        public static string ShareLine(bool wholeTeam, int selectedWingmenOnline) =>
            wholeTeam ? "Pings: whole team"
            : selectedWingmenOnline > 0 ? "Pings: wingmen (" + selectedWingmenOnline.ToString(CultureInfo.InvariantCulture) + ")"
            : "Pings: wingmen (none yet)";

        /// <summary>
        /// A label on two lines like the game's CLEAR / TARGETS button: broken at the space nearest the middle ("CLEAR\nPINGS",
        /// "CLICK AGAIN\nTO CLEAR ALL"); one word stays on one line.
        /// </summary>
        public static string TwoLines(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return text ?? "";
            string t = text.Trim();
            int best = -1;
            for (int i = 0; i < t.Length; i++)
                if (t[i] == ' ' && (best < 0 || Math.Abs(i - t.Length / 2.0) < Math.Abs(best - t.Length / 2.0))) best = i;
            return best < 0 ? t : t.Substring(0, best) + "\n" + t.Substring(best + 1);
        }
    }

    /// <summary>
    /// Which map icons a ping can pick (0.10.0, Seb's bug): the game's own click (DynamicMap.SelectFromMap) also wants the
    /// icon's image to be a raycast target, but the game turns that off for a selected icon (MapIcon.SelectIcon) and a
    /// highlighted one (HighlightIcon, which UpdateColor uses for the local player's aircraft), so it does not click them
    /// again. A ping must hit a locked target and the own aircraft (then a ground ping there, phase 9), so the raycast
    /// flag is not asked: an active icon with an image and a living unit counts.
    /// </summary>
    public static class MapPickRules
    {
        public static bool Pickable(bool iconActive, bool hasImage, bool unitDisabled) => iconActive && hasImage && !unitDisabled;

        /// <summary>
        /// Phase 21 (Seb, 2026-12-21: like the game's map lock, which skips an icon already selected): of the candidates
        /// within the radius the nearest one WITHOUT an active ping; when every one in range has a ping, the nearest of
        /// those (the press then refreshes it or takes it over); -1 when none is in range.
        /// </summary>
        public static int Choose(IList<(double distanceSquared, bool pinged)> candidates, double radiusSquared)
        {
            int free = -1, taken = -1;
            double bestFree = radiusSquared, bestTaken = radiusSquared;
            for (int i = 0; i < (candidates?.Count ?? 0); i++)
            {
                (double d, bool pinged) = candidates[i];
                if (double.IsNaN(d) || d >= radiusSquared) continue;
                if (!pinged && d < bestFree)
                {
                    bestFree = d;
                    free = i;
                }
                else if (pinged && d < bestTaken)
                {
                    bestTaken = d;
                    taken = i;
                }
            }
            return free >= 0 ? free : taken;
        }
    }
}
