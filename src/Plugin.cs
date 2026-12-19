using BepInEx;
using BepInEx.Configuration;

namespace NOPings
{
    // Tactical pings and waypoints on the in-game map (Seb's spec, 2026-12-19); see docs/plan.md.
    // Scaffold: the bindings and the debug switch exist, the map, HUD and transport parts follow
    // phase by phase.
    [BepInPlugin(MyPluginInfo.PLUGIN_GUID, MyPluginInfo.PLUGIN_NAME, MyPluginInfo.PLUGIN_VERSION)]
    [BepInProcess("NuclearOption.exe")]
    public class Plugin : BaseUnityPlugin
    {
        internal static BepInEx.Logging.ManualLogSource Log;
        internal static ConfigEntry<string> PingBinding;
        internal static ConfigEntry<string> UnpingLastBinding;
        internal static ConfigEntry<string> ClearAllBinding;
        internal static ConfigEntry<bool> DebugOutput;
        internal static ConfigEntry<bool> RuntimeDump;

        private void Awake()
        {
            Log = Logger;
            // Gerry (2026-12-19): a modifier plus the game's own select/deselect actions by default, so the pings follow
            // the player's game bindings; a keyboard key or a mouse button works as well. Format: modifiers and one trigger
            // joined by '+' (see Core/Binding.cs). The deselect action names are placeholders until the runtime dump shows
            // the game's names.
            const string format = " Format: modifiers (Alt, Ctrl, Shift) and one trigger, joined by '+': a game action (\"Alt+Select\"), " +
                "a key (\"Ctrl+P\") or a mouse button (\"Alt+Mouse2\").";
            PingBinding = Config.Bind("Bindings", "Ping", "Alt+Select",
                "Ping what is under the cursor on the map: ground pings your team, an enemy is designated, a friendly player " +
                "gets a friend request, your own aircraft sets a follow waypoint." + format);
            UnpingLastBinding = Config.Bind("Bindings", "UnpingLast", "Alt+Deselect", "Removes your last ping." + format);
            ClearAllBinding = Config.Bind("Bindings", "ClearAll", "Alt+Deselect All", "Removes all your pings." + format);
            DebugOutput = Config.Bind("Debug", "DebugOutput", false, "Logs what the mod sends and receives.");
            RuntimeDump = Config.Bind("Debug", "RuntimeDump", true,
                "Once per game start, when the map is first maximized: writes the map's UI layout, its side panels, the faction " +
                "colours and the mouse bindings to BepInEx/NO-Pings-dump.txt, plus a screenshot NO-Pings-map.png (phase 0).");
            Log.LogInfo($"{MyPluginInfo.PLUGIN_NAME} {MyPluginInfo.PLUGIN_VERSION} loaded (scaffold).");
        }

        private void Update() => Game.RuntimeDump.Tick(this);
    }
}
