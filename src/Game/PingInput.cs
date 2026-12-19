using System;
using System.Collections.Generic;
using NOPings.Core;
using UnityEngine;
using UnityEngine.EventSystems;

namespace NOPings.Game
{
    // The three bindings (ping, unping last, clear all) on the maximized map.
    // - A press counts only on the maximized map (DynamicMap.mapMaximized), with the cursor in the map
    //   (IsCursorInMapRectangle) and on the map rather than on a side panel, while the player is not typing
    //   (InputFieldChecker.InsideInputField, the chat's CursorFlags.Chat) and no menu is open.
    // - Game actions are read from the game's Rewired player (GameManager.playerInput), keys and mouse buttons from
    //   Unity's input; modifiers must match exactly.
    // - The hold time is the player's own press delay (PlayerSettings.pressDelay), as for the game's Cancel.
    // - While a press is owned, InputPatches skip the game's own reaction to the same input.
    internal static class PingInput
    {
        private static List<BindingGroup> groups = new List<BindingGroup>();
        private static readonly PointerEventData pointerData = new PointerEventData(null);
        private static readonly List<RaycastResult> raycastResults = new List<RaycastResult>();
        private static EventSystem pointerSystem;
        private static readonly Dictionary<string, KeyCode> keyCodes = new Dictionary<string, KeyCode>();

        /// <summary>The bindings as the player set them, for the settings tab.</summary>
        internal static string Describe() =>
            "Ping: " + Plugin.PingBinding.Value + "\nUnping last: " + Plugin.UnpingLastBinding.Value + "\nClear all: " + Plugin.ClearAllBinding.Value;

        internal static void Rebuild()
        {
            var bindings = new List<KeyValuePair<PingAction, Binding>>
            {
                Parse(PingAction.Ping, Plugin.PingBinding.Value),
                Parse(PingAction.UnpingLast, Plugin.UnpingLastBinding.Value),
                Parse(PingAction.ClearAll, Plugin.ClearAllBinding.Value),
            };
            var warnings = new List<string>();
            groups = BindingSet.Build(bindings, warnings);
            foreach (string w in warnings) Plugin.Log.LogWarning("Bindings: " + w);
            foreach (BindingGroup g in groups)
                Plugin.Debug("binding " + g.Chord + " ->" + (g.ShortAction.HasValue ? " short " + g.ShortAction : "") + (g.HoldAction.HasValue ? " hold " + g.HoldAction : ""));
        }

        private static KeyValuePair<PingAction, Binding> Parse(PingAction action, string text)
        {
            Binding b = Binding.Parse(text, name => Enum.IsDefined(typeof(KeyCode), name));
            if (b == null) Plugin.Log.LogWarning($"Bindings: \"{text}\" for {action} is not a valid binding; {action} is unbound.");
            else if (b.Kind == TriggerKind.GameAction && Rewired.ReInput.isReady && Rewired.ReInput.mapping.GetAction(b.Trigger) == null)
            {
                Plugin.Log.LogWarning($"Bindings: the game has no action \"{b.Trigger}\" ({action}); {action} is unbound.");
                b = null;
            }
            return new KeyValuePair<PingAction, Binding>(action, b);
        }

        internal static void Tick(double now)
        {
            if (groups.Count == 0) return;
            float delay = Mathf.Max(0.05f, PlayerSettings.pressDelay);
            Modifiers held = HeldModifiers();
            bool? gate = null;
            foreach (BindingGroup g in groups)
            {
                bool down = IsDown(g.Chord);
                bool armed = false;
                if (down && !g.Tracker.WasDown && !g.Tracker.Active && g.Chord.ModifiersMatch(held))
                {
                    if (gate == null)
                    {
                        string block = GateBlock();
                        gate = block == null;
                        if (block != null) Plugin.Debug("binding " + g.Chord + " pressed but not armed: " + block);
                    }
                    armed = gate.Value;
                }
                PressEvent e = g.Tracker.Update(down, armed, now, delay);
                PingAction? action = g.ActionFor(e);
                if (action.HasValue) Run(action.Value);
            }
        }

        /// <summary>Forgets presses in progress, e.g. when the bindings were changed.</summary>
        internal static void Reset()
        {
            foreach (BindingGroup g in groups) g.Tracker.Reset();
        }

        /// <summary>
        /// True while the game's own reaction to this game action must not fire: a press of it is owned, or it is being
        /// pressed right now with a binding's modifiers on the open map (this frame's press may not have reached the
        /// tracker yet when game code runs first).
        /// </summary>
        internal static bool OwnsAction(string actionName)
        {
            foreach (BindingGroup g in groups)
            {
                if (g.Chord.Kind != TriggerKind.GameAction || !string.Equals(g.Chord.Trigger, actionName, StringComparison.OrdinalIgnoreCase)) continue;
                if (g.Tracker.Owned) return true;
                if (!g.Tracker.WasDown && IsDown(g.Chord) && g.Chord.ModifiersMatch(HeldModifiers()) && GateOpen()) return true;
            }
            return false;
        }

        /// <summary>The same for a mouse button bound directly (e.g. "Alt+Mouse0").</summary>
        internal static bool OwnsMouse(int button)
        {
            foreach (BindingGroup g in groups)
            {
                if (g.Chord.Kind != TriggerKind.Mouse || g.Chord.MouseButton != button) continue;
                if (g.Tracker.Owned) return true;
                if (!g.Tracker.WasDown && IsDown(g.Chord) && g.Chord.ModifiersMatch(HeldModifiers()) && GateOpen()) return true;
            }
            return false;
        }

        private static void Run(PingAction action)
        {
            Plugin.Debug("binding fired: " + action);
            switch (action)
            {
                // The game's target select and deselect sounds, only when something happened (as the game does).
                case PingAction.Ping:
                    if (PingHere()) Sounds.Play(PingSound.Ping);
                    break;
                case PingAction.UnpingLast:
                    if (PingService.UnpingLast()) Sounds.Play(PingSound.UnpingLast);
                    break;
                case PingAction.ClearAll:
                    if (PingService.ClearOwn() > 0) Sounds.Play(PingSound.ClearAll);
                    break;
            }
        }

        /// <summary>Pings what is under the cursor; true when a ping was placed.</summary>
        private static bool PingHere()
        {
            DynamicMap map = DynamicMap.i;
            if (map == null) return false;
            HoverTarget hover = HoverPick.Pick(map, out Unit unit, out GlobalPosition ground);
            PingKind kind = PingRules.KindFor(hover);
            Plugin.Debug("ping: hover " + hover + (unit != null ? " (" + unit.unitName + ", id " + unit.persistentID.Id + ")" : "") + " -> " + kind);
            switch (kind)
            {
                case PingKind.Ground:
                    return PingService.PlaceOwn(PingKind.Ground, ground, 0);
                case PingKind.Target:
                    FactionHQ hq = GameContext.LocalHQ;
                    GlobalPosition at = hq != null && hq.TryGetKnownPosition(unit, out GlobalPosition known) ? known : ground;
                    return PingService.PlaceOwn(PingKind.Target, at, unit.persistentID.Id);
                case PingKind.Wingman:
                case PingKind.Follow:
                    Plugin.Debug("ping: " + kind + " comes with friends in phase 2; nothing sent");
                    return false;
                default:
                    return false;
            }
        }

        /// <summary>The map is ready for a ping: maximized, cursor on the map itself, nobody typing, no menu.</summary>
        internal static bool GateOpen() => GateBlock() == null;

        /// <summary>Why a press would not count right now, or null when it would.</summary>
        private static string GateBlock()
        {
            if (!DynamicMap.mapMaximized) return "map not maximized";
            DynamicMap map = DynamicMap.i;
            if (map == null) return "no map";
            if (!map.IsCursorInMapRectangle()) return "cursor outside the map";
            if (NuclearOption.MissionEditorScripts.InputFieldChecker.InsideInputField) return "typing in a text field";
            if (CursorManager.GetFlag(CursorFlags.Chat)) return "chat open";
            if (CursorManager.GetFlag(CursorFlags.GameMenu)) return "game menu open";
            if (!CursorOverMap(map)) return "cursor over a panel above the map";
            return null;
        }

        /// <summary>The topmost UI element under the cursor belongs to the map (not to an open side panel above it).</summary>
        private static bool CursorOverMap(DynamicMap map)
        {
            EventSystem system = EventSystem.current;
            if (system == null) return true;
            if (pointerSystem != system)
            {
                pointerSystem = system;
                pointerData.Reset();
            }
            pointerData.position = Input.mousePosition;
            raycastResults.Clear();
            system.RaycastAll(pointerData, raycastResults);
            if (raycastResults.Count == 0) return true;
            GameObject top = raycastResults[0].gameObject;
            return top != null && top.transform.IsChildOf(map.transform);
        }

        internal static Modifiers HeldModifiers()
        {
            var m = Modifiers.None;
            if (Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt) || Input.GetKey(KeyCode.AltGr)) m |= Modifiers.Alt;
            if (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl)) m |= Modifiers.Ctrl;
            if (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)) m |= Modifiers.Shift;
            return m;
        }

        private static bool IsDown(Binding b)
        {
            switch (b.Kind)
            {
                case TriggerKind.Mouse:
                    return Input.GetMouseButton(b.MouseButton);
                case TriggerKind.Key:
                    if (!keyCodes.TryGetValue(b.Trigger, out KeyCode key))
                        keyCodes[b.Trigger] = key = (KeyCode)Enum.Parse(typeof(KeyCode), b.Trigger);
                    return Input.GetKey(key);
                default:
                    Rewired.Player player = GameManager.playerInput;
                    return player != null && player.GetButton(b.Trigger);
            }
        }
    }
}
