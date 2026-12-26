using System;
using System.Collections.Generic;
using System.Globalization;

namespace NOPings.Core
{
    /// <summary>
    /// Per-player colours (Gerry, 2026-12-20): every player's ground pings and waypoints take his colour, everywhere; the
    /// kind is the shape. Phase 29 (Seb, 2026-12-26): four colours, each player picks his own on the WING tab and everyone
    /// sees that choice. Only the choice (1 to 4) goes over the network; the shade of each number is the viewer's
    /// (<see cref="ColourSlots"/>). The green is the game's default HUD colour, the blue the wingman colour, the yellow the
    /// commander's default, all on purpose; the blue and the pink keep away from the game's meaning colours (CIE Lab, see the tests).
    /// </summary>
    public static class PlayerColours
    {
        public static readonly string[] Palette =
        {
            "#00FF00", // 1 green: PlayerSettings.hudColorR/G/B's default
            WingmanColour.Default, // 2 blue: the wingman blue #00FFFF (0.18.1, Seb)
            PingColours.CommanderDefault, // 3 yellow
            "#FF40FF", // 4 pink/purple
        };

        /// <summary>Everyone starts with green.</summary>
        public const int DefaultIndex = 0;

        /// <summary>The game's meaning colours (hostile, friendly, both yellows, HUD green, neutral).</summary>
        public static readonly string[] Reserved = { "#FF4035", "#2AA3FF", "#FFD23F", "#FFEE2F", "#00FF00", "#808080" };

        public static bool IsIndex(int index) => index >= 0 && index < Palette.Length;

        /// <summary>A stored number (1 to 4) as an index; anything else gives the default.</summary>
        public static int FromNumber(int number) => IsIndex(number - 1) ? number - 1 : DefaultIndex;

        public static string Hex(byte r, byte g, byte b) => "#" + r.ToString("X2") + g.ToString("X2") + b.ToString("X2");

        /// <summary>"#RRGGBB" to bytes; anything else fails.</summary>
        public static bool TryParse(string text, out (byte r, byte g, byte b) rgb)
        {
            rgb = default;
            if (string.IsNullOrEmpty(text) || text.Length != 7 || text[0] != '#') return false;
            if (!byte.TryParse(text.Substring(1, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out byte r)) return false;
            if (!byte.TryParse(text.Substring(3, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out byte g)) return false;
            if (!byte.TryParse(text.Substring(5, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out byte b)) return false;
            rgb = (r, g, b);
            return true;
        }
    }

    /// <summary>
    /// Which of the four colours each player chose: the own choice (saved in the config) and the others' as their mods
    /// sent them. A player who sent none (an older NO-Pings) has the default.
    /// </summary>
    public sealed class PlayerColourBook
    {
        private readonly Dictionary<ulong, int> others = new Dictionary<ulong, int>();

        public int Revision { get; private set; }

        /// <summary>The own choice, an index into <see cref="PlayerColours.Palette"/>.</summary>
        public int Own { get; private set; } = PlayerColours.DefaultIndex;

        public bool SetOwn(int index)
        {
            if (!PlayerColours.IsIndex(index) || index == Own) return false;
            Own = index;
            Revision++;
            return true;
        }

        /// <summary>A teammate's choice, from him or relayed by the server; true when it changed.</summary>
        public bool SetOther(ulong id, int index)
        {
            if (id == 0 || !PlayerColours.IsIndex(index)) return false;
            bool changed = !others.TryGetValue(id, out int was) ? index != PlayerColours.DefaultIndex : was != index;
            others[id] = index;
            if (changed) Revision++;
            return changed;
        }

        /// <summary>He left the team.</summary>
        public void Forget(ulong id)
        {
            if (others.TryGetValue(id, out int was) && others.Remove(id) && was != PlayerColours.DefaultIndex) Revision++;
        }

        public int IndexOf(ulong id, ulong self) =>
            id != 0 && id == self ? Own : others.TryGetValue(id, out int i) ? i : PlayerColours.DefaultIndex;

        /// <summary>The player's colour in this viewer's shades (the active theme's NO-Pings colours).</summary>
        public string Of(ulong id, ulong self) => PingColours.Current.Player(IndexOf(id, self));
    }
}
