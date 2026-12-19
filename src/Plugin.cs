using BepInEx;
using BepInEx.Configuration;
using UnityEngine;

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
        internal static ConfigEntry<KeyboardShortcut> PingKey;
        internal static ConfigEntry<KeyboardShortcut> CancelKey;
        internal static ConfigEntry<bool> DebugOutput;
        internal static ConfigEntry<bool> RuntimeDump;

        private void Awake()
        {
            Log = Logger;
            // Defaults are placeholders until the runtime check of which mouse buttons the game leaves free.
            PingKey = Config.Bind("Bindings", "Ping", new KeyboardShortcut(KeyCode.Mouse2),
                "Ping what is under the cursor on the map: ground pings your team, an enemy is designated, a friendly " +
                "player is asked to become your wingman, your own aircraft sets a follow waypoint. A key or mouse button, " +
                "optionally with modifiers.");
            CancelKey = Config.Bind("Bindings", "CancelAll", new KeyboardShortcut(KeyCode.Mouse2, KeyCode.LeftControl),
                "Removes all your pings.");
            DebugOutput = Config.Bind("Debug", "DebugOutput", false, "Logs what the mod sends and receives.");
            RuntimeDump = Config.Bind("Debug", "RuntimeDump", true,
                "Once per game start, when the map is first maximized: writes the map's UI layout, its side panels, the faction " +
                "colours and the mouse bindings to BepInEx/NO-Pings-dump.txt, plus a screenshot NO-Pings-map.png (phase 0).");
            Log.LogInfo($"{MyPluginInfo.PLUGIN_NAME} {MyPluginInfo.PLUGIN_VERSION} loaded (scaffold).");
        }

        private void Update() => Game.RuntimeDump.Tick(this);
    }
}
