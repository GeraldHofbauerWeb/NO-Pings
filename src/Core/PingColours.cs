using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace NOPings.Core
{
    /// <summary>How a slot's default comes about: a fixed colour, or derived from the active theme.</summary>
    public enum ColourDefault
    {
        Fixed,
        /// <summary>The theme's Map Icon Hostile mixed half with light grey (<see cref="StaleFade.Outdated"/>).</summary>
        OutdatedFromHostile,
    }

    /// <summary>One NO-Pings colour in the game's colour menu (phase 5, Seb 2026-12-20).</summary>
    public sealed class ColourSlot
    {
        public string Id;
        /// <summary>The row's name, in the game's style ("Map Icon Hostile" there).</summary>
        public string Name;
        /// <summary>The one-line tooltip, in the game's style ("Color of hostile unit icons on the map." there).</summary>
        public string Tooltip;
        /// <summary>"#RRGGBB" for a fixed default; unused for a derived one.</summary>
        public string Default;
        public ColourDefault Kind;
        /// <summary>
        /// Earlier defaults and the file version that retired each: a theme file older than that version which holds one
        /// takes the new default (it was never chosen on purpose).
        /// </summary>
        public (string hex, int until)[] Retired = Array.Empty<(string, int)>();
    }

    /// <summary>
    /// The NO-Pings colour slots (phase 5, Seb 2026-12-20/21): the four player colours (phase 29; eight before), the wingman's aircraft, outdated
    /// contacts, the two unit ping frames (phase 11) and the commander's targets (phase 24; three marker types before). The defaults are today's
    /// colours; the outdated one is derived from the active theme's hostile colour until the player sets it.
    /// </summary>
    public static class ColourSlots
    {
        public const string Wingman = "wingman", Outdated = "outdated", EnemyFrame = "enemyFrame", FriendlyFrame = "friendlyFrame",
            CommanderMission = "commanderMission";

        /// <summary>
        /// Phase 29: a new id, so a shade stored for one of the eight old "player1" to "player8" rows is skipped on load
        /// and everyone starts with the new defaults.
        /// </summary>
        public static string Player(int index) => "playerColour" + (index + 1).ToString(CultureInfo.InvariantCulture);

        public static readonly IReadOnlyList<ColourSlot> All = Build();

        private static List<ColourSlot> Build()
        {
            var list = new List<ColourSlot>();
            for (int i = 0; i < PlayerColours.Palette.Length; i++)
                list.Add(new ColourSlot
                {
                    Id = Player(i),
                    Name = "NO-Pings Player Color " + (i + 1).ToString(CultureInfo.InvariantCulture),
                    Tooltip = "Color of the ground pings and waypoints of players who chose color " + (i + 1).ToString(CultureInfo.InvariantCulture) +
                              " on the WING tab.\n\n<i>(A change here is for your screen only.)</i>",
                    Default = PlayerColours.Palette[i],
                });
            list.Add(new ColourSlot
            {
                Id = Wingman, Name = "NO-Pings Map Icon Wingman", Default = Core.WingmanColour.Default,
                Tooltip = "Color of your wingmen's aircraft on the map and the HUD.",
            });
            list.Add(new ColourSlot
            {
                Id = Outdated, Name = "NO-Pings Map Icon Outdated", Kind = ColourDefault.OutdatedFromHostile,
                Tooltip = "Color of enemy contacts whose position is no longer accurate.\n\n<i>(Follows Map Icon Hostile until changed.)</i>",
            });
            list.Add(new ColourSlot
            {
                Id = EnemyFrame, Name = "NO-Pings Enemy Unit Ping", Default = PingStyle.EnemyFrame, Retired = new[] { (PingStyle.RetiredEnemyFrame, 3) },
                Tooltip = "Color of a pinged enemy unit: its HUD icon and label, the frame and label on the map, the PNG list.",
            });
            list.Add(new ColourSlot
            {
                Id = FriendlyFrame, Name = "NO-Pings Friendly Unit Ping", Default = PingStyle.FriendlyFrame,
                Retired = new[] { (PingStyle.RetiredFriendlyFrame, 2), (PingStyle.RetiredFriendlyFrame2, 3) },
                Tooltip = "Color of a pinged friendly unit: its HUD icon and label, the frame and label on the map, the PNG list.",
            });
            list.Add(new ColourSlot
            {
                // Phase 24 (Seb, 2026-12-22): one commander slot, for its mission targets only (the objective and request
                // markers are gone); the id stays, so a colour chosen for mission targets is kept.
                Id = CommanderMission, Name = "NO-Pings Commander Target", Default = PingColours.CommanderDefault,
                Retired = new[] { (PingColours.RetiredCommanderDefault, 4) },
                Tooltip = "Color of the commander's mission targets: CMD PRIO TGT on a unit, RECON on the ground, and their PNG rows.",
            });
            return list;
        }

        public static ColourSlot Get(string id) => All.FirstOrDefault(s => s.Id == id);

        /// <summary>The commander slot of a server marker (phase 24: one for every source); null for a player's.</summary>
        public static string CommanderOf(PingSource source) => source == PingSource.Player ? null : CommanderMission;
    }

    /// <summary>
    /// The NO-Pings colours of one theme group: what the player set (stored), over the install-wide defaults (a colour
    /// moved from an older config), over the slots' own defaults. Only values that differ from the default are stored, so
    /// a derived default keeps following the theme. Opaque "#RRGGBB" only, as the game's colour picker.
    /// </summary>
    public sealed class PingColourSet
    {
        private readonly Dictionary<string, string> values = new Dictionary<string, string>();

        /// <summary>Install-wide defaults over the slots' own (shared by every set; the migrated wingman colour).</summary>
        public Dictionary<string, string> InstallDefaults { get; set; } = new Dictionary<string, string>();

        /// <summary>The active theme's Map Icon Hostile, for the derived outdated default.</summary>
        public string ThemeHostile { get; set; } = "#FF140A";

        public int Revision { get; private set; }

        public IReadOnlyDictionary<string, string> Stored => values;

        public string DefaultOf(string id)
        {
            ColourSlot slot = ColourSlots.Get(id);
            if (slot == null) return null;
            if (slot.Kind == ColourDefault.OutdatedFromHostile) return PingColours.OutdatedOf(ThemeHostile);
            return InstallDefaults != null && InstallDefaults.TryGetValue(id, out string d) && PingColours.TryHex(d, out string hex) ? hex : slot.Default;
        }

        public bool IsSet(string id) => values.ContainsKey(id);

        /// <summary>The colour of a slot: the stored one, else its default.</summary>
        public string Get(string id) => values.TryGetValue(id, out string v) ? v : DefaultOf(id);

        /// <summary>Sets a slot; a value equal to the default is not stored (a derived default goes on following the theme).</summary>
        public void Set(string id, string hex)
        {
            if (ColourSlots.Get(id) == null || !PingColours.TryHex(hex, out string clean)) return;
            string was = Get(id);
            if (clean == DefaultOf(id)) values.Remove(id);
            else values[id] = clean;
            if (Get(id) != was) Revision++;
        }

        public void Reset(string id)
        {
            if (values.Remove(id)) Revision++;
        }

        public string Player(int index) => Get(ColourSlots.Player(((index % PlayerColours.Palette.Length) + PlayerColours.Palette.Length) % PlayerColours.Palette.Length));
        public string WingmanColour => Get(ColourSlots.Wingman);
        /// <summary>The player's own outdated colour, or null while it follows the theme (each icon derives it from its hostile colour).</summary>
        public string OutdatedOverride => values.TryGetValue(ColourSlots.Outdated, out string v) ? v : null;
        public string EnemyFrame => Get(ColourSlots.EnemyFrame);
        public string FriendlyFrame => Get(ColourSlots.FriendlyFrame);

        /// <summary>A server marker's colour by its source; the mission target slot for an unknown one.</summary>
        public string Commander(PingSource source) => Get(ColourSlots.CommanderOf(source) ?? ColourSlots.CommanderMission);

        public string ToJson() => PingColours.ToJson(values);

        /// <summary>Takes the stored values of a file; unknown slots and broken colours are skipped. Returns how many were taken.</summary>
        public int Load(string json, out List<string> skipped)
        {
            values.Clear();
            int taken = 0;
            skipped = new List<string>();
            int version = PingColours.VersionOf(json);
            foreach (KeyValuePair<string, string> kv in PingColours.ParsePairs(json))
            {
                ColourSlot slot = ColourSlots.Get(kv.Key);
                if (slot == null || !PingColours.TryHex(kv.Value, out string hex))
                {
                    skipped.Add(kv.Key);
                    continue;
                }
                if (hex == DefaultOf(kv.Key)) continue;
                // Phase 14/15: an older file holding a default retired since takes the new default.
                if (slot.Retired.Any(r => r.hex == hex && version < r.until)) continue;
                values[kv.Key] = hex;
                taken++;
            }
            Revision++;
            return taken;
        }

        public void Clear()
        {
            if (values.Count == 0) return;
            values.Clear();
            Revision++;
        }
    }

    /// <summary>The colour file of a theme group and the active set.</summary>
    public static class PingColours
    {
        /// <summary>
        /// Phase 24 (Seb, 2026-12-22): lemon, the commander's own colour: CIEDE2000 7.4 from the game's map lock yellow,
        /// 21 from the HUD green, 31 from the ping orange, 33 from the ping teal (see the tests).
        /// </summary>
        public const string CommanderDefault = "#F2FF00";

        /// <summary>The commander colours' default until 0.14.5 (the game's HUD objective green).</summary>
        public const string RetiredCommanderDefault = "#00FF00";
        /// <summary>The file next to the game's COLOR.json, HUD.json, TAC.json and MENU.json.</summary>
        public const string FileName = "NOPINGS.json";
        /// <summary>The install-wide defaults (BepInEx/config), the wingman colour moved from Display.WingmanColour.</summary>
        public const string InstallFileName = "NO-Pings-colours.json";
        /// <summary>
        /// 2 since 0.11.0 (the friendly ping's default turned teal), 3 since 0.11.1 (both ping colours brighter), 4 since
        /// 0.15.0 (the commander's lemon); older files may hold the old defaults.
        /// </summary>
        public const int Version = 4;

        /// <summary>The set of the active theme group; the game side loads it on a theme switch.</summary>
        public static PingColourSet Current { get; set; } = new PingColourSet();

        /// <summary>
        /// The game's theme folder: persistentDataPath + "/themes/" + the theme group's name (not its id; ColorTheme.SaveToJson,
        /// 0.35 IL). Rename moves and Delete removes that folder, so the file goes with the theme by itself.
        /// </summary>
        public static string FilePath(string persistentDataPath, string themeName) =>
            persistentDataPath + "/themes/" + themeName + "/" + FileName;

        /// <summary>
        /// Only a theme the game stores as JSON (ThemeGroup.Origin JSON) gets a file; a built-in one (vanilla, premade, Origin
        /// Scriptable_Object) cannot be saved, renamed or deleted in the game either (AccessibilityMenu.RefreshButtons).
        /// </summary>
        public static bool Writes(bool themeIsJson) => themeIsJson;

        public static string OutdatedOf(string hostileHex)
        {
            if (!PlayerColours.TryParse(Clean(hostileHex), out (byte r, byte g, byte b) h)) h = (0xFF, 0x14, 0x0A);
            (double r, double g, double b) o = StaleFade.Outdated((h.r / 255.0, h.g / 255.0, h.b / 255.0));
            return PlayerColours.Hex(Byte(o.r), Byte(o.g), Byte(o.b));
        }

        private static byte Byte(double v) => (byte)Math.Max(0, Math.Min(255, Math.Round(v * 255)));

        private static string Clean(string hex) => hex?.Trim().ToUpperInvariant();

        /// <summary>"#RRGGBB" (any case, spaces around, also without the '#'); anything else fails.</summary>
        public static bool TryHex(string text, out string hex)
        {
            hex = null;
            string t = Clean(text);
            if (string.IsNullOrEmpty(t)) return false;
            if (t[0] != '#') t = "#" + t;
            if (!PlayerColours.TryParse(t, out (byte r, byte g, byte b) c)) return false;
            hex = PlayerColours.Hex(c.r, c.g, c.b);
            return true;
        }

        /// <summary>
        /// The colour a Display.WingmanColour of 0.5-0.8 moves to (the install-wide wingman default), or null when it is the
        /// default (the cyan of that time and today, or 0.18.0's green) or no colour.
        /// </summary>
        public static string MigrateWingman(string configValue) =>
            TryHex(configValue, out string hex) && hex != Core.WingmanColour.Default && hex != Core.WingmanColour.RetiredDefault ? hex : null;

        public static string ToJson(IReadOnlyDictionary<string, string> values)
        {
            var sb = new StringBuilder();
            sb.Append("{\n  \"version\": ").Append(Version.ToString(CultureInfo.InvariantCulture)).Append(",\n  \"colours\": {");
            bool first = true;
            foreach (ColourSlot slot in ColourSlots.All)
            {
                if (values == null || !values.TryGetValue(slot.Id, out string v)) continue;
                sb.Append(first ? "\n" : ",\n").Append("    \"").Append(slot.Id).Append("\": \"").Append(v).Append('"');
                first = false;
            }
            sb.Append(first ? "}\n}\n" : "\n  }\n}\n");
            return sb.ToString();
        }

        private static readonly Regex VersionField = new Regex("\"version\"\\s*:\\s*(\\d+)", RegexOptions.CultureInvariant);

        /// <summary>The file's "version" (1 for a file without one).</summary>
        public static int VersionOf(string json)
        {
            if (string.IsNullOrEmpty(json) || json.Length > 64 * 1024) return 1;
            Match m = VersionField.Match(json);
            return m.Success && int.TryParse(m.Groups[1].Value, NumberStyles.None, CultureInfo.InvariantCulture, out int v) ? v : 1;
        }

        private static readonly Regex Pair = new Regex("\"([A-Za-z0-9_]+)\"\\s*:\\s*\"([^\"]*)\"", RegexOptions.CultureInvariant);

        /// <summary>Every "key": "text" pair of a file, tolerant of whatever else is in it; nothing for an empty or broken file.</summary>
        public static List<KeyValuePair<string, string>> ParsePairs(string json)
        {
            var pairs = new List<KeyValuePair<string, string>>();
            if (string.IsNullOrEmpty(json) || json.Length > 64 * 1024) return pairs;
            foreach (Match m in Pair.Matches(json)) pairs.Add(new KeyValuePair<string, string>(m.Groups[1].Value, m.Groups[2].Value));
            return pairs;
        }
    }
}
