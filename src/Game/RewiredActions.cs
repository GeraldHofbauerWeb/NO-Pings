using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using NuclearOption.SceneLoading;
using Rewired;
using Rewired.Data;
using Rewired.Data.Mapping;
using UnityEngine;
using Object = UnityEngine.Object;

namespace NOPings.Game
{
    // The mod's controls live in the game's own controls settings (Gerry, 2026-12-20: "bindings should be in the
    // control settings"), as Rewired actions in an action category "NO-Pings":
    // - "Ping modifier" (default Left Alt and Right Alt): held with the game's own Select or Cancel it pings,
    //   unpings the last or clears all; with the left mouse button on the map it pings. Rewired's mouse maps carry no
    //   modifier keys, so "Alt + mouse 5" cannot be one Rewired binding; a modifier action plus the game's own action is.
    // - "Ping", "Unping last", "Clear all pings": unbound by default, for players who want a key of their own.
    // How (0.35 IL): MainMenuResourceLoader.CreateRewiredInstance reads the Rewired prefab's InputManager userData and
    // only then instantiates it, which is when Rewired initialises; BepInEx has loaded the mod long before (Player.log:
    // chainloader done, then "Rewired Windows input source"). A prefix adds the category and the actions to that
    // userData, and the category to the ControlMapper's mapping set that shows the game's Select, so the rows appear
    // with the game's own. ControlMapper names rows by InputAction.descriptiveName.
    // The default keys cannot go into that data: a keyboard ActionElementMap looks its key up through Rewired.Keyboard,
    // which does not exist before Rewired runs (0.2.2: NullReferenceException in the prefix). So they are added at run
    // time with the public ControllerMap.CreateElementMap(action, pole, KeyCode, modifiers), after the saved bindings are
    // in: Rewired's start (inside Instantiate) calls UserDataStore.Initialize, whose OnInitialize loads every player's
    // maps synchronously, so a postfix on CreateRewiredInstance comes after the load. Only the changed keyboard map is
    // saved (UserDataStore.SaveControllerMap, which writes the data store's file), one frame later, never a full Save
    // that could write joystick data not loaded yet. Controls.DefaultKeysApplied remembers it, so a deliberate unbind
    // stays; "Restore defaults" (ControlMapper -> MapHelper.LoadDefaultMaps, its only caller) adds them again.
    // The ids are fixed and far above the game's own, so a game update that adds actions does not take them over.
    internal static class RewiredActions
    {
        internal const string Modifier = "NOPingsModifier";
        internal const string Ping = "NOPingsPing";
        internal const string UnpingLast = "NOPingsUnpingLast";
        internal const string ClearAll = "NOPingsClearAll";
        /// <summary>Seb (2026-12-20): a waypoint without a modifier, for HOTAS and extra mouse buttons; unbound.</summary>
        internal const string PlaceWaypoint = "NOPingsWaypoint";
        /// <summary>Gerry (2026-12-23): the pinged units become targets (phase 25); unbound.</summary>
        internal const string LockPings = "NOPingsLockPings";
        private const string CategoryName = "NOPings";
        private const int CategoryId = 4096;

        private static readonly (int id, string name, string label)[] Definitions =
        {
            // Short, the menu wraps long labels; the PNG tab's settings page says how it combines.
            (4097, Modifier, "Ping modifier"),
            (4098, Ping, "Ping"),
            (4099, UnpingLast, "Unping last"),
            (4100, ClearAll, "Clear all pings"),
            // Gerry (2026-12-20): every click action rebindable. They act only with the Ping modifier held and on the map.
            (4101, Core.ClickActions.MapPing, "Map ping (click)"),
            (4102, Core.ClickActions.Waypoint, "Place waypoint (click)"),
            (4103, PlaceWaypoint, "Place waypoint"),
            (4104, LockPings, "Lock pings"),
        };

        /// <summary>The mouse buttons the click actions get by default, by Rewired's element names (phase 0 dump).</summary>
        private static readonly (int id, string element)[] ClickDefaults =
        {
            (4101, "Left Mouse Button"),
            (4102, "Right Mouse Button"),
        };

        /// <summary>The prefix ran and added the actions to the Rewired data.</summary>
        internal static bool Injected { get; private set; }
        /// <summary>Why the injection did not happen, for the log.</summary>
        internal static string Problem { get; private set; }

        private static bool? available;
        private static int mapCategoryId;
        private static bool ensured;
        /// <summary>Maps that got defaults, saved a frame later (keyboard and mouse may both be waiting).</summary>
        private static readonly List<(int player, ControllerMap map, int frame)> pendingSaves = new List<(int, ControllerMap, int)>();
        private static readonly int ModifierId = 4097;

        /// <summary>How "Mod" is held; decided once the saved bindings are loaded.</summary>
        internal static Core.ModifierState State { get; private set; } = Core.ModifierState.Unknown;

        /// <summary>Whether the click actions have their mouse buttons (Fallback: the config's mouse buttons stand in).</summary>
        internal static Core.ModifierState ClickState { get; private set; } = Core.ModifierState.Unknown;

        /// <summary>Rewired is up and knows the mod's actions.</summary>
        internal static bool Available
        {
            get
            {
                if (available.HasValue) return available.Value;
                if (!ReInput.isReady) return false;
                available = ReInput.mapping.GetAction(Modifier) != null;
                if (available.Value) Plugin.Log.LogInfo("Controls: the NO-Pings actions are in the game's controls settings.");
                else Plugin.Log.LogWarning("Controls: the NO-Pings actions are not in Rewired (" + (Problem ?? "the prefix did not run") +
                                           "); \"Mod\" falls back to the Alt keys.");
                return available.Value;
            }
        }

        [HarmonyPatch(typeof(MainMenuResourceLoader), "CreateRewiredInstance")]
        internal static class CreateRewiredInstancePatch
        {
            private static void Prefix(Object prefabObj)
            {
                // The off switch: should the added actions ever upset Rewired (all game input runs through it), the player
                // sets Controls.InGameControls = false and the mod falls back to its config bindings, without uninstalling.
                if (Plugin.InGameControls != null && !Plugin.InGameControls.Value)
                {
                    Problem = "switched off in the config (Controls.InGameControls = false)";
                    return;
                }
                try
                {
                    Inject(prefabObj as GameObject);
                }
                catch (Exception e)
                {
                    Problem = e.Message;
                    Plugin.Log.LogError("Controls: could not add the NO-Pings actions: " + e);
                }
            }

            // Rewired has started and the game's data store has loaded the saved bindings by now.
            private static void Postfix()
            {
                EnsureDefaultKeys(restore: false, why: "start");
                EnsureDefaultClicks(restore: false, why: "start");
            }
        }

        // "Restore defaults" in the controls menu: the game's default maps do not carry the mod's keys.
        [HarmonyPatch(typeof(Rewired.Player.ControllerHelper.MapHelper), nameof(Rewired.Player.ControllerHelper.MapHelper.LoadDefaultMaps), typeof(ControllerType))]
        internal static class LoadDefaultMapsPatch
        {
            private static void Postfix(ControllerType controllerType)
            {
                if (controllerType == ControllerType.Keyboard) EnsureDefaultKeys(restore: true, why: "restore defaults");
                if (controllerType == ControllerType.Mouse) EnsureDefaultClicks(restore: true, why: "restore defaults");
            }
        }

        /// <summary>Each frame: the deferred save, and the defaults if the postfix could not decide yet.</summary>
        internal static void Tick()
        {
            if (!ensured && ReInput.isReady)
            {
                EnsureDefaultKeys(restore: false, why: "first frame with Rewired");
                EnsureDefaultClicks(restore: false, why: "first frame with Rewired");
            }
            for (int i = pendingSaves.Count - 1; i >= 0; i--)
            {
                (int player, ControllerMap map, int frame) = pendingSaves[i];
                if (Time.frameCount <= frame) continue;
                pendingSaves.RemoveAt(i);
                try
                {
                    if (ReInput.userDataStore is UserDataStore store && map != null)
                    {
                        store.SaveControllerMap(player, map);
                        Plugin.Debug("controls: " + map.controllerType + " map with the mod's defaults saved");
                    }
                }
                catch (Exception e)
                {
                    Plugin.Log.LogWarning("Controls: could not save the mod's default bindings: " + e.Message);
                }
            }
        }

        /// <summary>
        /// Gives the "Ping modifier" Left Alt and Right Alt unless the player has a binding for it or removed the defaults
        /// on purpose (Core.ModifierDefaults), and logs the outcome in one line.
        /// </summary>
        internal static void EnsureDefaultKeys(bool restore, string why)
        {
            if (!ReInput.isReady) return;
            ensured = true;
            try
            {
                Rewired.Player player = ReInput.players.GetPlayer(0);
                bool bound = player != null && Available && player.controllers.maps.GetAllMaps().Any(m => m != null && m.ContainsAction(ModifierId));
                Core.DefaultKeysDecision decision = Core.ModifierDefaults.Decide(Available && player != null, bound, Plugin.DefaultKeysApplied.Value, restore);
                switch (decision)
                {
                    case Core.DefaultKeysDecision.Fallback:
                        State = Core.ModifierState.Fallback;
                        Plugin.Log.LogInfo("Controls (" + why + "): " + (Injected ? "no Rewired player" : "actions not injected: " + (Problem ?? "the prefix did not run")) +
                                           "; \"Mod\" is the Alt keys.");
                        return;
                    case Core.DefaultKeysDecision.SkipBound:
                        State = Core.ModifierState.Bound;
                        if (!Plugin.DefaultKeysApplied.Value) Plugin.DefaultKeysApplied.Value = true;
                        Plugin.Log.LogInfo("Controls (" + why + "): injected; Ping modifier already bound, defaults skipped.");
                        return;
                    case Core.DefaultKeysDecision.SkipUnbound:
                        State = Core.ModifierState.Unbound;
                        Plugin.Log.LogInfo("Controls (" + why + "): injected; Ping modifier unbound on purpose (defaults given once before), " +
                                           "so \"Mod\" bindings do not fire until it gets a key again in Controls > Edit bindings > NO-Pings.");
                        return;
                }
                ControllerMap map = player.controllers.maps.GetAllMaps(ControllerType.Keyboard)
                    .Where(m => m != null && m.categoryId == mapCategoryId).OrderBy(m => m.layoutId).FirstOrDefault();
                if (map == null) throw new InvalidOperationException("the player has no keyboard map in map category " + mapCategoryId);
                bool left = map.CreateElementMap(ModifierId, Pole.Positive, KeyCode.LeftAlt, ModifierKey.None, ModifierKey.None, ModifierKey.None);
                bool right = map.CreateElementMap(ModifierId, Pole.Positive, KeyCode.RightAlt, ModifierKey.None, ModifierKey.None, ModifierKey.None);
                if (!left && !right) throw new InvalidOperationException("CreateElementMap refused both keys");
                Plugin.DefaultKeysApplied.Value = true;
                State = Core.ModifierState.Added;
                pendingSaves.Add((player.id, map, Time.frameCount));
                Plugin.Log.LogInfo("Controls (" + why + "): injected; defaults added to the Ping modifier (" + (left ? "Left Alt" : "") +
                                   (left && right ? ", " : "") + (right ? "Right Alt" : "") + ", keyboard map category " + mapCategoryId + ").");
            }
            catch (Exception e)
            {
                State = Core.ModifierState.Fallback;
                Plugin.Log.LogWarning("Controls (" + why + "): could not add the default keys (" + e.Message + "); \"Mod\" is the Alt keys until the " +
                                      "Ping modifier gets a key in Controls > Edit bindings > NO-Pings.");
            }
        }

        /// <summary>
        /// Gives "Map ping (click)" the left and "Place waypoint (click)" the right mouse button, in the player's mouse map
        /// of the controls menu's map category, unless they have bindings or the player removed them (Controls.
        /// DefaultClicksApplied). Rewired allows several actions on one mouse button, so the game's own Fire and Free
        /// Look stay as they are; the mod's actions only act with the Ping modifier held on the map.
        /// </summary>
        internal static void EnsureDefaultClicks(bool restore, string why)
        {
            if (!ReInput.isReady) return;
            Core.ModifierState before = ClickState;
            EnsureDefaultClicksCore(restore, why);
            // The bindings were built before this was known: in the fallback the click actions stand in for the mouse
            // buttons themselves (PingInput.Add).
            if (ClickState == Core.ModifierState.Fallback && before != Core.ModifierState.Fallback) PingInput.Rebuild();
        }

        private static void EnsureDefaultClicksCore(bool restore, string why)
        {
            try
            {
                Rewired.Player player = ReInput.players.GetPlayer(0);
                bool available = Available && player != null;
                int added = 0, skipped = 0;
                ControllerMap map = null;
                foreach ((int id, string element) in ClickDefaults)
                {
                    bool bound = available && player.controllers.maps.GetAllMaps().Any(m => m != null && m.ContainsAction(id));
                    Core.DefaultKeysDecision decision = Core.ModifierDefaults.Decide(available, bound, Plugin.DefaultClicksApplied.Value, restore);
                    if (decision == Core.DefaultKeysDecision.Fallback)
                    {
                        ClickState = Core.ModifierState.Fallback;
                        Plugin.Log.LogInfo("Controls (" + why + "): click actions not in Rewired; the config's mouse buttons stand in.");
                        return;
                    }
                    if (decision != Core.DefaultKeysDecision.Add)
                    {
                        skipped++;
                        continue;
                    }
                    map = map ?? player.controllers.maps.GetAllMaps(ControllerType.Mouse)
                        .Where(m => m != null && m.categoryId == mapCategoryId).OrderBy(m => m.layoutId).FirstOrDefault();
                    if (map == null) throw new InvalidOperationException("the player has no mouse map in map category " + mapCategoryId);
                    ControllerElementIdentifier button = ReInput.controllers.Mouse.ElementIdentifiers.FirstOrDefault(e => e != null && e.name == element);
                    if (button == null) throw new InvalidOperationException("the mouse has no element \"" + element + "\"");
                    if (map.CreateElementMap(id, Pole.Positive, button.id, ControllerElementType.Button, AxisRange.Positive, false)) added++;
                }
                if (added > 0)
                {
                    Plugin.DefaultClicksApplied.Value = true;
                    pendingSaves.Add((player.id, map, Time.frameCount));
                }
                else if (skipped == ClickDefaults.Length && !Plugin.DefaultClicksApplied.Value) Plugin.DefaultClicksApplied.Value = true;
                ClickState = added > 0 ? Core.ModifierState.Added : Core.ModifierState.Bound;
                Plugin.Log.LogInfo("Controls (" + why + "): click actions " + (added > 0 ? "got their mouse buttons (left: map ping, right: waypoint)" : "already set, defaults skipped") + ".");
            }
            catch (Exception e)
            {
                ClickState = Core.ModifierState.Fallback;
                Plugin.Log.LogWarning("Controls (" + why + "): could not give the click actions their mouse buttons (" + e.Message +
                                      "); the config's mouse buttons stand in.");
            }
        }

        /// <summary>Whether "Mod" is held now (Core.ModifierDefaults.ModHeld).</summary>
        internal static bool ModifierHeld(bool altHeld)
        {
            bool action = false;
            if (Available)
            {
                Rewired.Player player = GameManager.playerInput;
                action = player != null && player.GetButton(Modifier);
            }
            return Core.ModifierDefaults.ModHeld(Available ? State : Core.ModifierState.Fallback, altHeld, action);
        }

        /// <summary>The modifier has a key, button or axis in any of the local player's maps.</summary>
        internal static bool ModifierBound()
        {
            if (!Available) return false;
            Rewired.Player player = GameManager.playerInput ?? ReInput.players.GetPlayer(0);
            return player != null && player.controllers.maps.GetAllMaps().Any(m => m != null && m.ContainsAction(ModifierId));
        }

        private static void Inject(GameObject prefab)
        {
            if (prefab == null) throw new InvalidOperationException("no Rewired prefab");
            InputManager_Base manager = prefab.GetComponentInChildren<InputManager_Base>(true);
            UserData data = manager != null ? manager.userData : null;
            if (data == null) throw new InvalidOperationException("the Rewired prefab has no InputManager data");
            var actions = Field<List<InputAction>>(data, "actions");
            var categories = Field<List<InputActionCategory>>(data, "actionCategories");
            var categoryMap = Field<ActionCategoryMap>(data, "actionCategoryMap");
            if (actions.Any(a => a != null && a.name == Modifier))
            {
                // A second main menu load: already there.
                Injected = true;
                return;
            }
            if (categories.Any(c => c != null && c.id == CategoryId) || actions.Any(a => a != null && Definitions.Any(d => d.id == a.id)))
                throw new InvalidOperationException("the ids " + CategoryId + "-" + Definitions.Last().id + " are taken");

            InputAction select = actions.FirstOrDefault(a => a != null && a.name == "Select");
            // The setters are internal; the serialized fields are what Rewired reads at its start.
            var category = new InputActionCategory();
            Set(typeof(InputCategory), category, "_id", CategoryId);
            Set(typeof(InputCategory), category, "_name", CategoryName);
            Set(typeof(InputCategory), category, "_descriptiveName", "NO-Pings");
            Set(typeof(InputCategory), category, "_userAssignable", true);
            categories.Add(category);
            categoryMap.AddCategory(category.id);
            foreach ((int id, string name, string label) in Definitions)
            {
                var action = new InputAction();
                Set(typeof(InputAction), action, "_id", id);
                Set(typeof(InputAction), action, "_name", name);
                Set(typeof(InputAction), action, "_descriptiveName", label);
                Set(typeof(InputAction), action, "_type", InputActionType.Button);
                Set(typeof(InputAction), action, "_userAssignable", true);
                Set(typeof(InputAction), action, "_behaviorId", select != null ? select.behaviorId : 0);
                Set(typeof(InputAction), action, "_categoryId", CategoryId);
                actions.Add(action);
                categoryMap.AddAction(category.id, id);
            }

            mapCategoryId = ShowInControlMapper(prefab, select, out string shown);
            Injected = true;
            Plugin.Log.LogInfo("Controls: NO-Pings actions added (map category " + mapCategoryId + ", " + shown + "); the default keys follow once Rewired runs.");
        }

        /// <summary>
        /// Adds the category to the ControlMapper mapping set that shows the game's Select action (or the first one) and
        /// returns that set's map category, whose controller maps then carry the mod's bindings.
        /// </summary>
        private static int ShowInControlMapper(GameObject prefab, InputAction select, out string shown)
        {
            shown = "not shown in the controls menu";
            Type type = AccessTools.TypeByName("Rewired.UI.ControlMapper.ControlMapper");
            Component mapper = type != null ? prefab.GetComponentInChildren(type, true) : null;
            if (mapper == null) return 0;
            var sets = Traverse.Create(mapper).Field("_mappingSets").GetValue() as Array;
            if (sets == null || sets.Length == 0) return 0;
            object chosen = null;
            foreach (object set in sets)
            {
                if (set == null || select == null) continue;
                var t = Traverse.Create(set);
                int mode = Convert.ToInt32(t.Field("_actionListMode").GetValue());
                if (mode == 0 && ((int[])t.Field("_actionCategoryIds").GetValue() ?? new int[0]).Contains(select.categoryId)) chosen = set;
                else if (mode != 0 && ((int[])t.Field("_actionIds").GetValue() ?? new int[0]).Contains(select.id)) chosen = set;
                if (chosen != null) break;
            }
            chosen = chosen ?? sets.GetValue(0);
            var c = Traverse.Create(chosen);
            int mapCategory = (int)c.Field("_mapCategoryId").GetValue();
            if (Convert.ToInt32(c.Field("_actionListMode").GetValue()) == 0)
            {
                int[] ids = (int[])c.Field("_actionCategoryIds").GetValue() ?? new int[0];
                c.Field("_actionCategoryIds").SetValue(ids.Concat(new[] { CategoryId }).ToArray());
            }
            else
            {
                int[] ids = (int[])c.Field("_actionIds").GetValue() ?? new int[0];
                c.Field("_actionIds").SetValue(ids.Concat(Definitions.Select(d => d.id)).ToArray());
            }
            shown = "shown with the game's controls in mapping set " + Array.IndexOf(sets, chosen);
            return mapCategory;
        }

        private static void Set(Type type, object o, string field, object value) =>
            (AccessTools.Field(type, field) ?? throw new InvalidOperationException("Rewired field " + type.Name + "." + field + " not found")).SetValue(o, value);

        private static T Field<T>(object o, string name) where T : class =>
            AccessTools.Field(o.GetType(), name)?.GetValue(o) as T ?? throw new InvalidOperationException("Rewired field " + name + " not found");

        /// <summary>
        /// True when a mod action fires from the left or right mouse button right now: those are Fire and Free Look in
        /// the cockpit, so such a press counts on the map only (Gerry, 2026-12-20).
        /// </summary>
        internal static bool FromLeftOrRightMouse(string actionName)
        {
            Rewired.Player player = GameManager.playerInput;
            if (player == null) return false;
            bool left = Input.GetMouseButton(0), right = Input.GetMouseButton(1);
            if (!left && !right) return false;
            foreach (ActionElementMap m in player.controllers.maps.ButtonMapsWithAction(ControllerType.Mouse, actionName, true))
            {
                string n = m.elementIdentifierName ?? "";
                if ((left && n.StartsWith("Left", StringComparison.OrdinalIgnoreCase)) || (right && n.StartsWith("Right", StringComparison.OrdinalIgnoreCase)))
                    return true;
            }
            return false;
        }
    }
}
