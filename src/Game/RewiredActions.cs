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
    // chainloader done, then "Rewired Windows input source"). A prefix adds the category, the actions and the default
    // keyboard bindings to that userData, and the category to the ControlMapper's mapping set that shows the game's
    // Select, so the rows appear with the game's own. ControlMapper names rows by InputAction.descriptiveName; saving
    // goes through the game's UserDataStore (Close -> userDataStore.Save), whose loader adds the defaults of actions it
    // has not seen yet to saved maps (AddDefaultMappingsForNewActions), and "Restore defaults" reloads the default maps.
    // The ids are fixed and far above the game's own, so a game update that adds actions does not take them over.
    internal static class RewiredActions
    {
        internal const string Modifier = "NOPingsModifier";
        internal const string Ping = "NOPingsPing";
        internal const string UnpingLast = "NOPingsUnpingLast";
        internal const string ClearAll = "NOPingsClearAll";
        private const string CategoryName = "NOPings";
        private const int CategoryId = 4096;

        private static readonly (int id, string name, string label)[] Definitions =
        {
            (4097, Modifier, "Ping modifier (with Select, Cancel or left click)"),
            (4098, Ping, "Ping"),
            (4099, UnpingLast, "Unping last"),
            (4100, ClearAll, "Clear all pings"),
        };

        /// <summary>The prefix ran and added the actions to the Rewired data.</summary>
        internal static bool Injected { get; private set; }
        /// <summary>Why the injection did not happen, for the log.</summary>
        internal static string Problem { get; private set; }

        private static bool? available;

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

            int mapCategory = ShowInControlMapper(prefab, select, out string shown);
            int bound = AddDefaultKeys(data, mapCategory);
            Injected = true;
            Plugin.Log.LogInfo("Controls: NO-Pings actions added (map category " + mapCategory + ", " + shown + ", " + bound +
                               " default key(s) for the modifier).");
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

        /// <summary>Left Alt and Right Alt for the modifier in every keyboard map of that map category.</summary>
        private static int AddDefaultKeys(UserData data, int mapCategory)
        {
            var keyboardMaps = Field<List<ControllerMap_Editor>>(data, "keyboardMaps");
            int modifierId = Definitions[0].id;
            int added = 0;
            foreach (ControllerMap_Editor map in keyboardMaps.Where(m => m != null && m.categoryId == mapCategory))
            {
                foreach (KeyboardKeyCode key in new[] { KeyboardKeyCode.LeftAlt, KeyboardKeyCode.RightAlt })
                {
                    var element = new ActionElementMap(modifierId, ControllerElementType.Button, Pole.Positive, key, ModifierKey.None, ModifierKey.None, ModifierKey.None);
                    AccessTools.Field(typeof(ActionElementMap), "_actionCategoryId")?.SetValue(element, CategoryId);
                    map.actionElementMaps.Add(element);
                    added++;
                }
            }
            return added;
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
