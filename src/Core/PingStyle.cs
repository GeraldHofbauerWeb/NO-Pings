using System;
using System.Collections.Generic;
using System.Linq;

namespace NOPings.Core
{
    /// <summary>How a ping is drawn (phase 11, Seb 2026-12-21): a ground ping, or a unit ping seen as enemy or friendly.</summary>
    public enum PingLookKind
    {
        Ground,
        EnemyUnit,
        FriendlyUnit,
        /// <summary>A unit ping whose unit this client does not know (not spotted, gone): the target look of before.</summary>
        UnknownUnit,
    }

    /// <summary>What a ping marker shows, the same on the HUD and the map: a text above, the range below, the icon's frame.</summary>
    public sealed class PingLabelLayout
    {
        public PingLookKind Kind;
        /// <summary>Above the icon: the pinging player's name for a ground ping, the unit's short code for a unit ping.</summary>
        public string Top;
        /// <summary>Below the icon: the range, or empty without a viewer.</summary>
        public string Bottom;
        /// <summary>The unit's NATO icon is drawn (or framed on the map); a ground ping keeps the ring.</summary>
        public bool UnitIcon;
        /// <summary>The thick frame's colour ("#RRGGBB"), null for a ground ping.</summary>
        public string Frame;
        /// <summary>Icon size relative to a ground ping's: unit pings are "bigger and highlighted".</summary>
        public double IconScale;
    }

    /// <summary>The phase 11 look rules: friend or foe by the viewer's side, the labels, the frame colours.</summary>
    public static class PingStyle
    {
        /// <summary>
        /// The frame of an enemy unit ping: an orange that keeps at least ΔE 30 (CIE Lab) from the hostile reds, the
        /// selected and designation yellows, the outdated red, the wingman cyan, the player palette and the faction colours
        /// (see the tests). The default of the "NO-Pings Enemy Unit Ping" colour (phase 5).
        /// </summary>
        public const string EnemyFrame = "#FF7A00";

        /// <summary>
        /// A friendly unit ping (phase 14, Seb 2026-12-21: teal on the HUD, the map and the PNG list): a teal near Seb's
        /// #00B39E, a little darker to keep apart from the cyans. CIEDE2000 21 from the wingman cyan #00FFFF and the
        /// palette cyan #40FFFF, 24 from the palette spring green, 32 from the HUD and selection green #00FF00, 36 from the
        /// map's friendly blue it flashes with; CIE76 at least 30 from every meaning colour (see the tests). The default of
        /// the "NO-Pings Friendly Unit Ping" colour.
        /// </summary>
        public const string FriendlyFrame = "#00AE9A";

        /// <summary>The friendly ping's default until 0.10.1 (a strong blue); a theme file that still holds it moves to the teal.</summary>
        public const string RetiredFriendlyFrame = "#2F5BFF";

        /// <summary>
        /// The one place that decides the label colour of a unit ping: false (phase 14, Seb: "enemy pings orange
        /// everywhere", friendly teal) takes the ping colour on the map and in the PNG list; true would keep the sender's.
        /// A ground ping's label is the sender's colour either way.
        /// </summary>
        public const bool LabelInSenderColour = false;

        /// <summary>Unit pings are drawn this much bigger than a ground ping's ring.</summary>
        public const double UnitIconScale = 1.5;

        /// <summary>
        /// Friend or foe, decided by each viewer (the wire carries only the unit's id): a unit on the viewer's side is
        /// friendly, any other side or none is an enemy; a unit this client does not know keeps the old target look.
        /// </summary>
        public static PingLookKind SideOf(bool unitKnown, bool sameSideAsViewer) =>
            !unitKnown ? PingLookKind.UnknownUnit : sameSideAsViewer ? PingLookKind.FriendlyUnit : PingLookKind.EnemyUnit;

        /// <summary>The label colour: the sender's, or the frame's (see <see cref="LabelInSenderColour"/>).</summary>
        public static string LabelColour(string senderColour, string frame) => LabelInSenderColour || frame == null ? senderColour : frame;

        /// <summary>The frame's colour from the active theme's NO-Pings colours (phase 5; the constants above are the defaults).</summary>
        public static string FrameOf(PingLookKind kind) =>
            kind == PingLookKind.Ground ? null : kind == PingLookKind.FriendlyUnit ? PingColours.Current.FriendlyFrame : PingColours.Current.EnemyFrame;

        /// <summary>
        /// The unit's short code (UnitDefinition.code, "MBT", "SAM R"), else its name, else "UNIT"; trimmed, as the game's
        /// target marker shows it (TargetMarker.infoName = definition.code, 0.35 IL).
        /// </summary>
        public static string UnitCode(string code, string unitName)
        {
            if (!string.IsNullOrWhiteSpace(code)) return code.Trim();
            if (!string.IsNullOrWhiteSpace(unitName)) return unitName.Trim();
            return "UNIT";
        }

        /// <summary>
        /// The label layout of one ping for one viewer. <paramref name="side"/> is <see cref="SideOf"/> for a unit ping;
        /// <paramref name="unitCode"/> the unit's resolved code (<see cref="UnitCode"/>), null when the unit is unknown.
        /// </summary>
        public static PingLabelLayout Layout(PingKind kind, PingLookKind side, string senderName, string unitCode, string range)
        {
            PingLookKind look = kind != PingKind.Target ? PingLookKind.Ground : side == PingLookKind.Ground ? PingLookKind.UnknownUnit : side;
            bool unit = look != PingLookKind.Ground;
            string top = !unit ? senderName
                : !string.IsNullOrWhiteSpace(unitCode) ? unitCode.Trim()
                : look == PingLookKind.UnknownUnit ? senderName
                : "UNIT";
            return new PingLabelLayout
            {
                Kind = look,
                Top = top ?? "",
                Bottom = range ?? "",
                UnitIcon = look == PingLookKind.EnemyUnit || look == PingLookKind.FriendlyUnit,
                Frame = FrameOf(look),
                IconScale = unit ? UnitIconScale : 1,
            };
        }
    }

    /// <summary>What a click on a ping row's checkmark does (phase 11, Seb 2026-12-21).</summary>
    public enum PingCheck
    {
        /// <summary>An own ping unticked: removed for everyone, as unping does.</summary>
        RemoveOwn,
        /// <summary>Someone else's unticked: hidden here only; it stays in the list until it expires.</summary>
        Hide,
        /// <summary>A hidden one ticked again: shown again.</summary>
        Show,
    }

    /// <summary>The pings this viewer has unticked in the PNG list: not drawn, still listed until they expire.</summary>
    public sealed class PingVisibility
    {
        private readonly HashSet<(ulong, uint)> hidden = new HashSet<(ulong, uint)>();

        public int Revision { get; private set; }

        public bool IsHidden(Ping p) => p != null && hidden.Contains((p.Sender, p.Id));

        /// <summary>The rule of a checkmark click: own pings are removed, others hidden or shown.</summary>
        public static PingCheck Click(Ping p, ulong self, bool hiddenNow) =>
            hiddenNow ? PingCheck.Show : p != null && self != 0 && p.Sender == self ? PingCheck.RemoveOwn : PingCheck.Hide;

        public void Hide(Ping p)
        {
            if (p != null && hidden.Add((p.Sender, p.Id))) Revision++;
        }

        public void Show(Ping p)
        {
            if (p != null && hidden.Remove((p.Sender, p.Id))) Revision++;
        }

        /// <summary>Forgets pings that are gone (expired, removed).</summary>
        public void Prune(IEnumerable<Ping> alive)
        {
            var keys = new HashSet<(ulong, uint)>(alive.Select(p => (p.Sender, p.Id)));
            if (hidden.RemoveWhere(k => !keys.Contains(k)) > 0) Revision++;
        }

        public void Clear()
        {
            if (hidden.Count == 0) return;
            hidden.Clear();
            Revision++;
        }
    }
}
