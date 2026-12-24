using System;
using System.Collections.Generic;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace NOPings
{
    // Tactical pings on the in-game map (Seb's spec, 2026-12-19); see docs/plan.md.
    // Phase 1: player pings (ground and target designations) over Steam between modded teammates, on the map and in
    // the cockpit view, with the bindings, the suppression of the game's own select/deselect, and a settings tab.
    // Phase 4: the server half (Server/, PingApi). No BepInProcess filter: the Linux dedicated server is another process
    // than NuclearOption.exe (NO-Commander loads there without one too). On a headless server only the server half runs.
    [BepInPlugin(MyPluginInfo.PLUGIN_GUID, MyPluginInfo.PLUGIN_NAME, MyPluginInfo.PLUGIN_VERSION)]
    public class Plugin : BaseUnityPlugin
    {
        internal static BepInEx.Logging.ManualLogSource Log;

        /// <summary>A dedicated server (batch mode, no graphics): no map, HUD, input or Steam client; only the server half.</summary>
        internal static bool Headless { get; private set; }
        internal static ConfigEntry<string> PingBinding;
        internal static ConfigEntry<string> UnpingLastBinding;
        internal static ConfigEntry<string> ClearAllBinding;
        internal static ConfigEntry<bool> ShowPlayerPings;
        internal static ConfigEntry<bool> ShowMissionTargets;
        internal static ConfigEntry<bool> ShowAcceptedRequests;
        internal static ConfigEntry<bool> ShowObjectives;
        internal static ConfigEntry<bool> PingSounds;
        internal static ConfigEntry<bool> InGameControls;
        internal static ConfigEntry<bool> DefaultKeysApplied;
        internal static ConfigEntry<int> ConfigVersion;
        internal static ConfigEntry<string> WaypointBinding;
        internal static ConfigEntry<bool> DefaultActionKeysApplied;
        internal static ConfigEntry<bool> StaleContacts;
        internal static ConfigEntry<bool> RouteLines;
        internal static ConfigEntry<bool> WingmanNames;
        internal static ConfigEntry<int> TeamDefault;
        internal static ConfigEntry<string> FriendList;
        internal static ConfigEntry<string> PlayerColours;
        internal static ConfigEntry<bool> ShareWithTeam;
        internal static ConfigEntry<int> WaypointHeight;
        internal static ConfigEntry<float> ArrivalRadius;

        // Phase 26 (Seb, 2026-12-24): the map clicks are the fixed left and right mouse button again; their two "(click)"
        // actions left the controls menu.
        private const string DefaultPing = "Mod+Select, Mod+Mouse0";
        private const string DefaultWaypoint = "Mod+Mouse1";
        private const string DefaultUnpingLast = "Mod+Cancel";
        private const string DefaultClearAll = "Mod+Cancel:hold";
        internal static ConfigEntry<bool> DebugOutput;
        internal static ConfigEntry<bool> RuntimeDump;
        internal static ConfigEntry<bool> PanelDump;

        /// <summary>
        /// Older config files: an untouched old arrival radius gets the new default (0.6.0, 0.8.0) and the settings phase 26
        /// removed go (0.17.0). At every start a radius outside its set (the file allows any) snaps to the nearest offered one.
        /// </summary>
        private void MigrateChoices()
        {
            if (ConfigVersion.Value < 6) ArrivalRadius.Value = (float)Core.PanelChoices.MigrateArrivalRadius(ArrivalRadius.Value);
            if (ConfigVersion.Value < 7)
            {
                Forget("Pings", "GroundLifetime", 0f);
                Forget("Pings", "TargetLifetime", 0f);
                Forget("Pings", "Lifetime", 0f);
                Forget("Pings", "MaxPerPlayer", 0);
                Forget("Controls", "DefaultClicksApplied", false);
                ConfigVersion.Value = 7;
                Log.LogInfo("Config 0.17.0: pings stay until removed, at most 10 per player; the lifetime and per-player settings are gone.");
            }
            ArrivalRadius.Value = (float)Core.PanelChoices.Snap(Core.PanelChoices.ArrivalRadii, ArrivalRadius.Value);
        }

        /// <summary>Takes a setting that no longer exists out of the player's file.</summary>
        private void Forget<T>(string section, string key, T any) => Config.Remove(Config.Bind(section, key, any, "Removed.").Definition);

        private void Awake()
        {
            Log = Logger;
            Headless = Application.isBatchMode;
            BindConfig();
            Game.PingService.ApplyConfig();
            if (!Headless)
            {
                Game.Wingmen.Load();
                Game.PingInput.Rebuild();
            }
            ApplyPatches();
            var host = new GameObject("NO-Pings");
            DontDestroyOnLoad(host);
            host.hideFlags = HideFlags.HideAndDontSave;
            host.AddComponent<Game.EarlyDriver>();
            host.AddComponent<Game.LateDriver>();
            Log.LogInfo($"{MyPluginInfo.PLUGIN_NAME} {MyPluginInfo.PLUGIN_VERSION} loaded" + (Headless ? " (headless: server half only)." : "."));
        }

        private void BindConfig()
        {
            // Gerry (2026-12-19): a modifier plus the game's own select/deselect actions by default, so the pings follow
            // the player's game bindings; a keyboard key or a mouse button works as well. Format: modifiers and one trigger
            // joined by '+' (see Core/Binding.cs). The game's own actions (runtime dump, 2026-12-19): "Select" (Target Select)
            // and "Cancel" (Target Cancel; a short press deselects the last target, a hold deselects all). The hold time is
            // the player's own press delay from the game settings.
            // Gerry (2026-12-20): not map-only. Several bindings per action, separated by ','; Alt+Select also pings in the
            // cockpit, Alt+left click on the map; bindings on the left or right mouse button act on the map only.
            // Gerry (2026-12-20, later): the keys belong in the game's controls settings. "Mod" is the "Ping modifier" action
            // there (category NO-Pings, default Left/Right Alt), next to actions of their own ("Set ping", "Remove ping" ...); these texts only say how the modifier combines with the game's own Select and Cancel.
            const string format = " Normally set in the game: Controls > Edit bindings > NO-Pings. Format here: modifiers and one trigger, " +
                "joined by '+': \"Mod\" is the Ping modifier from the game's controls settings, or Alt, Ctrl, Shift for fixed keys; the " +
                "trigger is a game action (\"Mod+Select\"), a key (\"Ctrl+P\") or a mouse button (\"Mod+Mouse2\"); \":hold\" at the end " +
                "fires on a long press. Several bindings are separated by ','. Game actions: Select (Target Select), Cancel (Target " +
                "Cancel). Bindings work on the open map (cursor on the map) and in the cockpit, except Mouse0 and Mouse1 (Fire and " +
                "Free Look in the cockpit), which work on the map only.";
            PingBinding = Config.Bind("Bindings", "Ping", DefaultPing,
                "Ping: on the map what is under the cursor, in the cockpit what the game's target select would pick there (else the " +
                "ground in view). Ground pings go to your team (or your wingmen), an enemy is designated, a friendly player who runs " +
                "NO-Pings is asked to be your wingman; on your own aircraft it is a ground ping there." + format);
            UnpingLastBinding = Config.Bind("Bindings", "UnpingLast", DefaultUnpingLast, "Removes your last ping." + format);
            ClearAllBinding = Config.Bind("Bindings", "ClearAll", DefaultClearAll, "Removes all your pings." + format);
            WaypointBinding = Config.Bind("Bindings", "Waypoint", DefaultWaypoint,
                "Places a waypoint at the cursor, on the map only (default: the Ping modifier with a right click)." + format);
            ConfigVersion = Config.Bind("General", "ConfigVersion", 1, "Lets the mod update old defaults once; leave it alone.");
            if (ConfigVersion.Value < 3)
            {
                // 0.2.0 and 0.2.1 saved their Alt defaults; the defaults now use the modifier from the game's controls.
                string ping = PingBinding.Value.Replace(" ", "");
                if (ping == "Alt+Select" || ping == "Alt+Select,Alt+Mouse0") PingBinding.Value = DefaultPing;
                if (UnpingLastBinding.Value.Trim() == "Alt+Cancel") UnpingLastBinding.Value = DefaultUnpingLast;
                if (ClearAllBinding.Value.Trim() == "Alt+Cancel:hold") ClearAllBinding.Value = DefaultClearAll;
                ConfigVersion.Value = 3;
            }
            if (ConfigVersion.Value < 7)
            {
                // 0.17.0 (phase 26): the click actions of 0.3 to 0.16 become their mouse buttons, the rest of the text stays.
                foreach (ConfigEntry<string> b in new[] { PingBinding, UnpingLastBinding, ClearAllBinding, WaypointBinding })
                {
                    string without = Core.Binding.WithoutClickActions(b.Value);
                    if (without != b.Value) b.Value = without;
                }
            }

            ShowPlayerPings = Config.Bind("Display", "PlayerPings", true, "Show other players' pings (your own always show).");
            ShowMissionTargets = Config.Bind("Display", "MissionTargets", true, "Show the commander's mission targets (CMD PRIO TGT, RECON; a server with NO-Pings).");
            ShowAcceptedRequests = Config.Bind("Display", "AcceptedRequests", true, "Unused since 0.15.0: accepted-request markers are not shown.");
            ShowObjectives = Config.Bind("Display", "Objectives", true, "Unused since 0.15.0: objective markers are not shown.");
            StaleContacts = Config.Bind("Display", "StaleContacts", true,
                "Mark outdated enemies: an enemy contact on the map whose known position the game no longer calls accurate (not seen " +
                "for 4 s and more than 20 m from where it was seen, the game's own test for outdated HUD targets) turns a light " +
                "grey-red. Parked units seen once stay red; buildings and emplacements are never marked.");

            FriendList = Config.Bind("Wingmen", "List", "",
                "Your wingmen, kept by the mod: Steam ID, sharing on (1) or off (0), colour (empty: from the Steam ID). Edit in the WP tab.");
            PlayerColours = Config.Bind("Colours", "Players", "",
                "The colours you picked for players (yourself included): Steam ID and a palette colour. Players not listed get the " +
                "colour from their Steam ID. Set with the swatches on the WP tab's Wingmen page.");
            ShareWithTeam = Config.Bind("Wingmen", "ShareWithTeam", false,
                "Pings go to the whole team (on) or only to the selected wingmen (off, the default since 0.5.0). Waypoints always go " +
                "only to the selected wingmen.");
            TeamDefault = Config.Bind("Wingmen", "TeamDefault", 0,
                "Set by the mod; leave it alone. Phase 6 (0.5.0) made pings go to the wingmen only by default, and an older file is " +
                "set to that once.");
            if (Core.TeamDefault.NeedsReset(TeamDefault.Value))
            {
                // Seb (2026-12-20): wingmen first. BepInEx keeps the value an older file holds, so it is reset once.
                ShareWithTeam.Value = false;
                TeamDefault.Value = Core.TeamDefault.Marker;
            }
            WingmanNames = Config.Bind("Wingmen", "NamesOnHud", false,
                "Shows each wingman's name next to his aircraft in the cockpit view all the time, while the aircraft is in view " +
                "(the game shows an ally's name only while you look at him). Switch on the WP tab's Wingmen page.");
            // Phase 5 (0.9.0): the wingman colour is "NO-Pings Map Icon Wingman" in the game's colour menu now; a colour set
            // here moves to the install-wide default once and the entry goes.
            ConfigEntry<string> oldWingman = Config.Bind("Display", "WingmanColour", Core.WingmanColour.Default, "Replaced by the colour menu.");
            if (!Headless) Game.ColourStore.MigrateWingman(oldWingman.Value);
            Config.Remove(oldWingman.Definition);
            WaypointHeight = Config.Bind("Waypoints", "Height", Core.WaypointHeights.DefaultIndex,
                "The height the next waypoint gets, the last placed one's: 0 ground, 1-5 = 10k-50k ft (imperial) or 3k-15k m " +
                "(metric). Set in the WP tab.");
            RouteLines = Config.Bind("Waypoints", "RouteLines", true, "Draws the lines between a route's waypoints on the map.");
            ArrivalRadius = Config.Bind("Waypoints", "ArrivalRadius", (float)Core.RouteState.DefaultArrivalRadius,
                "The arrival radius the next waypoint gets, the last placed one's, in metres (horizontal, height ignored): within it the active waypoint " +
                "counts as reached and the next becomes current. 1852, 5556, 9260 or 14816 (1, 3, 5, 8 nm); other values snap " +
                "to the nearest. Each waypoint keeps the radius it was placed with, changed on the WP tab while it is active, " +
                "and its wingmen complete it at that radius (0.7.0).");

            MigrateChoices();

            InGameControls = Config.Bind("Controls", "InGameControls", true,
                "Adds the NO-Pings keys (Ping modifier, Set ping, Remove ping, Set ground ping, Lock all pings, Set waypoint, Clear all pings) to the game's own controls settings. " +
                "Set to false if the game's controls ever misbehave with them; the bindings below then work as they are.");
            DefaultActionKeysApplied = Config.Bind("Controls", "DefaultActionKeysApplied", false,
                "Set by the mod once it has offered \"Set ping\" (P) and \"Set waypoint\" (O) their default keys; an action that has a " +
                "binding, or whose key is in use, keeps what it has. \"Restore defaults\" in the controls settings offers them again.");
            DefaultKeysApplied = Config.Bind("Controls", "DefaultKeysApplied", false,
                "Set by the mod once it has given the Ping modifier its default keys (Left Alt, Right Alt), so a player who removes " +
                "them in the controls settings does not get them back at every start. \"Restore defaults\" there adds them again.");
            PingSounds = Config.Bind("Sound", "PingSounds", true,
                "Plays the game's own target sounds: the select sound on a ping, the deselect sound when you remove your last " +
                "ping and the deselect-all sound when you clear all your pings (Gerry, 2026-12-20).");
            DebugOutput = Config.Bind("Debug", "DebugOutput", false, "Logs what the mod sends, receives and rejects, and what the bindings do.");
            RuntimeDump = Config.Bind("Debug", "RuntimeDump", false,
                "Once per game start, when the map is first maximized: writes the map's UI layout, its side panels, the faction " +
                "colours and the mouse bindings to BepInEx/NO-Pings-dump.txt, plus a screenshot NO-Pings-map.png (phase 0).");
            PanelDump = Config.Bind("Debug", "PanelDump", true,
                "Once per game start, two seconds after the map's side panels with the PNG and WP tabs are first built: writes the " +
                "game's TGT, MAP and HUD screens, the TGT row and button prefabs and the two NO-Pings panels (hierarchy, sizes, " +
                "layout, sprites, fonts, colours, theme styles) to BepInEx/NO-Pings-panels.txt, for checking the panels' look " +
                "(phase 7). On by default while the look is being tuned.");

            foreach (ConfigEntry<string> b in new[] { PingBinding, UnpingLastBinding, ClearAllBinding, WaypointBinding })
                b.SettingChanged += (_, __) =>
                {
                    Game.PingInput.Rebuild();
                    Game.PingsTab.Refresh();
                    Game.WingTab.Refresh();
                };
            EventHandler apply = (_, __) =>
            {
                Game.PingService.ApplyConfig();
                Game.PingsTab.Refresh();
                Game.WingTab.Refresh();
            };
            // Pings stay now, so whoever joins the receivers gets the ones already placed (phase 26).
            ShareWithTeam.SettingChanged += (_, __) => { if (ShareWithTeam.Value) Game.PingService.SendOwnToTeam(); };
            foreach (ConfigEntry<bool> d in new[] { ShowPlayerPings, ShowMissionTargets, ShowAcceptedRequests, ShowObjectives })
                d.SettingChanged += apply;
            StaleContacts.SettingChanged += (_, __) => Game.StaleColours.RepaintAll();
        }

        // Each patch class on its own, so one that no longer finds its target after a game update costs only itself.
        private static void ApplyPatches()
        {
            // Every patch is for the map, the HUD or the input; a dedicated server has none of them.
            if (Headless)
            {
                Log.LogInfo("Harmony: no patches on a headless server.");
                return;
            }
            var harmony = new Harmony(MyPluginInfo.PLUGIN_GUID);
            var classes = new List<Type>();
            foreach (Type t in AccessTools.GetTypesFromAssembly(typeof(Plugin).Assembly))
                if (t.GetCustomAttributes(typeof(HarmonyPatch), false).Length > 0) classes.Add(t);
            int ok = 0;
            foreach (Type t in classes)
            {
                try
                {
                    harmony.CreateClassProcessor(t).Patch();
                    ok++;
                }
                catch (Exception e)
                {
                    Log.LogError("Patch " + t.Name + " failed: " + e.Message);
                }
            }
            Log.LogInfo("Harmony: " + ok + " of " + classes.Count + " patches applied.");
        }

        /// <summary>Logs only with Debug.DebugOutput on.</summary>
        internal static void Debug(string message)
        {
            if (DebugOutput != null && DebugOutput.Value) Log.LogInfo("[debug] " + message);
        }
    }
}
