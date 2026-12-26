using System.Collections.Generic;
using System.Linq;
using NuclearOption.Networking;
using Steamworks;
using UnityEngine;

namespace NOPings.Game
{
    // The aircraft of the wingmen on this server (phase 6, Gerry and Seb 2026-12-20): every wingman in Wingmen.Online(),
    // ticked or not, through the game's player table (UnitRegistry.playerLookupSteamId -> Player.Aircraft). They get one
    // colour of their own on the map (StaleColours) and the HUD (WingmanHud), and their names on the HUD (WingmanNames).
    // Checked twice a second; a change repaints the icons and HUD markers of the aircraft that came or went.
    internal static class WingmanUnits
    {
        private static Dictionary<Unit, ulong> owners = new Dictionary<Unit, ulong>();
        private static float next;
        private static Color colour = new Color32(0x00, 0xB4, 0x00, 255);
        private static string parsedFrom;

        internal static int Revision { get; private set; }

        /// <summary>The wingman colour (sRGB): the "NO-Pings Map Icon Wingman" colour of the active theme (phase 5).</summary>
        internal static Color Colour
        {
            get
            {
                string hex = Core.PingColours.Current.WingmanColour;
                if (hex != parsedFrom)
                {
                    parsedFrom = hex;
                    (byte r, byte g, byte b) = Core.WingmanColour.Parse(hex);
                    colour = new Color32(r, g, b, 255);
                }
                return colour;
            }
        }

        internal static bool Contains(Unit unit) => unit != null && owners.ContainsKey(unit);

        /// <summary>The wingmen's aircraft with their Steam IDs.</summary>
        internal static IEnumerable<KeyValuePair<Unit, ulong>> All => owners;

        internal static void Tick()
        {
            if (Time.unscaledTime < next) return;
            next = Time.unscaledTime + 0.5f;
            var now = new Dictionary<Unit, ulong>();
            if (GameContext.InMatch)
            {
                foreach (Core.FriendEntry e in Wingmen.Online())
                {
                    if (!UnitRegistry.playerLookupSteamId.TryGetValue(new CSteamID(e.SteamId), out Player p) || p == null) continue;
                    Aircraft aircraft = p.Aircraft;
                    if (aircraft != null && !aircraft.disabled) now[aircraft] = e.SteamId;
                }
            }
            var changed = new List<Unit>();
            foreach (Unit u in owners.Keys) if (u != null && !now.ContainsKey(u)) changed.Add(u);
            foreach (Unit u in now.Keys) if (!owners.ContainsKey(u)) changed.Add(u);
            owners = now;
            if (changed.Count == 0) return;
            Revision++;
            Repaint(changed);
        }

        /// <summary>The colour setting changed: every wingman aircraft again.</summary>
        internal static void ColourChanged()
        {
            parsedFrom = null;
            Revision++;
            Repaint(owners.Keys.ToList());
        }

        private static void Repaint(List<Unit> units)
        {
            StaleColours.RepaintUnits(units);
            WingmanHud.Repaint(units);
        }

        internal static void Clear()
        {
            if (owners.Count == 0) return;
            List<Unit> gone = owners.Keys.ToList();
            owners = new Dictionary<Unit, ulong>();
            Revision++;
            Repaint(gone);
        }
    }
}
