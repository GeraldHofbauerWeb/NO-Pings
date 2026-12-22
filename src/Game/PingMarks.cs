using NOPings.Core;
using UnityEngine;
using Ping = NOPings.Core.Ping;

namespace NOPings.Game
{
    /// <summary>How one ping is drawn for this viewer, the same in the PNG list, on the map and on the HUD.</summary>
    internal struct PingMark
    {
        public PingLabelLayout Layout;
        /// <summary>A ground ping's ring, a unit's NATO icon, or the diamond for a unit this client does not know.</summary>
        public Sprite Icon;
        public Color IconColour;
        /// <summary>The thick frame (orange enemy, blue friendly), null for a ground ping.</summary>
        public Color? Frame;
        /// <summary>The label's colour (Core.PingStyle.LabelInSenderColour: the sender's).</summary>
        public Color LabelColour;
        /// <summary>The pinged unit, when this client knows it.</summary>
        public Unit Unit;
        public bool Friendly;
        /// <summary>Phase 24: the commander's mission target (lemon, "CMD PRIO TGT" / "RECON", above player marks).</summary>
        public bool Commander;
    }

    // Phase 11 (Seb, 2026-12-21): pings like the game's target lock. A unit ping is the same T line for friend and foe;
    // this viewer decides from the unit's side (Unit.NetworkHQ against its own HQ). The icons are the game's own: the
    // HUD marker's UnitDefinition.hostileIcon or friendlyIcon (HUDUnitMarker.SetFactionIcon, 0.35 IL), and in the list the
    // TGT row's choice (an aircraft's definition.mapIcon, else the side's icon, TargetListSelector_UnitItem.SetUnit). The
    // code above is UnitDefinition.code, as the map's target marker shows it (TargetMarker.infoName).
    internal static class PingMarks
    {
        /// <param name="senderName">The pinging player's name ("You" for one's own), shown above a ground ping.</param>
        /// <param name="listStyle">The TGT row's icon choice (an aircraft's map icon); the HUD takes the side's icon.</param>
        internal static PingMark Of(Ping p, string senderName, string range, bool listStyle, bool hud = false)
        {
            Color sender = Wingmen.ColourOf(p);
            Unit unit = p.Kind == PingKind.Target ? PingPositions.UnitOf(p) : null;
            UnitDefinition definition = unit != null ? unit.definition : null;
            FactionHQ local = GameContext.LocalHQ;
            bool known = definition != null;
            bool friendly = known && local != null && unit.NetworkHQ == local;
            PingLookKind side = p.Kind == PingKind.Target ? PingStyle.SideOf(known, friendly) : PingLookKind.Ground;
            string code = known ? PingStyle.UnitCode(definition.code, definition.unitName) : null;
            PingLabelLayout layout = PingStyle.Layout(p.Kind, side, senderName, code, range);
            Sprite icon;
            Color iconColour;
            if (layout.UnitIcon)
            {
                Sprite s = friendly ? definition.friendlyIcon : definition.hostileIcon;
                if (listStyle && unit is Aircraft && definition.mapIcon != null) s = definition.mapIcon;
                icon = s != null ? s : Ui.Diamond;
                iconColour = hud ? (friendly ? GameLook.HudFriendly : GameLook.HudHostile) : friendly ? GameLook.FriendlyIcon : GameLook.HostileIcon;
            }
            else
            {
                icon = Ui.ShapeFor(p.Kind);
                iconColour = sender;
            }
            Color? frame = layout.Frame != null && ColorUtility.TryParseHtmlString(layout.Frame, out Color f) ? f : (Color?)null;
            // Phase 24 (Seb): a commander target on a unit takes the commander's lemon instead of the ping orange or teal.
            bool commander = CommanderLabels.IsCommander(p);
            if (commander && frame.HasValue) frame = sender;
            Color label = PingStyle.LabelInSenderColour || frame == null ? sender : frame.Value;
            return new PingMark
            {
                Layout = layout, Icon = icon, IconColour = iconColour, Frame = frame, LabelColour = label, Unit = unit, Friendly = friendly,
                Commander = commander,
            };
        }

        /// <summary>
        /// The name above a ground ping: "You", "RECON" for the commander's recon point (phase 24, Seb: instead of "Recon
        /// I9"), the commander's label for another server marker, else the sender's name.
        /// </summary>
        internal static string SenderName(Ping p) =>
            PingService.IsOwn(p) ? "You" : CommanderLabels.IsRecon(p) ? PingLines.Recon : p.IsServer ? PingList.ServerName(p) : GameContext.NameOf(p.Sender);
    }
}
