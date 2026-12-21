using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace NOPings.Core
{
    /// <summary>
    /// Per-player colours (Gerry, 2026-12-20): every friendly ping and waypoint takes its player's colour, everywhere; the
    /// kind is the shape (ring ground, diamond target, waypoint marker). A curated palette of bright, well separated
    /// colours that read on terrain, on the map and on the HUD, and keep away from the game's meaning colours: the
    /// hostile red, the map's friendly blue, the stale-contact fade from red to yellow, the selected and designation
    /// yellows, the HUD green and the neutral grey (checked in CIE Lab, see the tests).
    /// </summary>
    public static class PlayerColours
    {
        public static readonly string[] Palette =
        {
            "#FFFFFF", // white
            "#40FFFF", // cyan
            "#FF40FF", // magenta
            "#40FF9F", // spring green
            "#A98BFF", // violet
            "#FF8FD0", // pink
            "#A0FF50", // lime
            "#E6C8FF", // lavender
        };

        /// <summary>The game's meaning colours the palette keeps away from.</summary>
        public static readonly string[] Reserved = { "#FF4035", "#2AA3FF", "#FFD23F", "#FFEE2F", "#00FF00", "#808080" };

        /// <summary>The default colour index for a player: a hash of his Steam ID, the same on every client.</summary>
        public static int DefaultIndex(ulong steamId)
        {
            ulong h = steamId;
            // SplitMix64: neighbouring IDs end up far apart.
            h += 0x9E3779B97F4A7C15UL;
            h = (h ^ (h >> 30)) * 0xBF58476D1CE4E5B9UL;
            h = (h ^ (h >> 27)) * 0x94D049BB133111EBUL;
            h ^= h >> 31;
            return (int)(h % (ulong)Palette.Length);
        }

        public static int IndexOf(string hex) =>
            hex == null ? -1 : Array.FindIndex(Palette, c => string.Equals(c, hex.Trim(), StringComparison.OrdinalIgnoreCase));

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
    /// The colours this client shows players in: the default from the Steam ID unless the viewer picked another one (the
    /// swatch on the WP tab cycles through the palette). Kept per Steam ID in the config, own colour included; the choice
    /// is local to the viewer.
    /// </summary>
    public sealed class PlayerColourBook
    {
        private readonly Dictionary<ulong, int> chosen = new Dictionary<ulong, int>();

        public int Revision { get; private set; }

        public int IndexOf(ulong id) => chosen.TryGetValue(id, out int i) ? i : PlayerColours.DefaultIndex(id);

        /// <summary>The player's colour: his palette slot in the active theme's NO-Pings colours (phase 5).</summary>
        public string Of(ulong id) => PingColours.Current.Player(IndexOf(id));

        public bool IsChosen(ulong id) => chosen.ContainsKey(id);

        /// <summary>The next palette colour; coming back to the default forgets the choice.</summary>
        public string Next(ulong id)
        {
            int i = (IndexOf(id) + 1) % PlayerColours.Palette.Length;
            if (i == PlayerColours.DefaultIndex(id)) chosen.Remove(id);
            else chosen[id] = i;
            Revision++;
            return PingColours.Current.Player(i);
        }

        /// <summary>Takes over a colour picked before 0.3.6 (a wingman's), if it is a palette colour and nothing is chosen yet.</summary>
        public bool Migrate(ulong id, string hex)
        {
            int i = PlayerColours.IndexOf(hex);
            if (id == 0 || i < 0 || chosen.ContainsKey(id) || i == PlayerColours.DefaultIndex(id)) return false;
            chosen[id] = i;
            Revision++;
            return true;
        }

        /// <summary>"steamId:#RRGGBB" joined by ';', only the chosen ones.</summary>
        public string Serialize() =>
            string.Join(";", chosen.OrderBy(kv => kv.Key).Select(kv => kv.Key.ToString(CultureInfo.InvariantCulture) + ":" + PlayerColours.Palette[kv.Value]));

        /// <summary>Loads a saved line; entries with a colour that is not in the palette are skipped.</summary>
        public int Load(string text)
        {
            chosen.Clear();
            Revision++;
            if (string.IsNullOrWhiteSpace(text)) return 0;
            int n = 0;
            foreach (string part in text.Split(';'))
            {
                string[] f = part.Trim().Split(':');
                if (f.Length != 2 || !ulong.TryParse(f[0], NumberStyles.None, CultureInfo.InvariantCulture, out ulong id) || id == 0) continue;
                int i = PlayerColours.IndexOf(f[1]);
                if (i < 0 || i == PlayerColours.DefaultIndex(id)) continue;
                chosen[id] = i;
                n++;
            }
            return n;
        }
    }
}
