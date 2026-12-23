using System;
using System.Collections.Generic;
using System.Linq;
using NOPings.Core;
using UnityEngine;
using UnityEngine.EventSystems;

namespace NOPings.Game
{
    // The bindings of the three actions (ping, unping last, clear all); each config text may list several, separated
    // by ','. A press counts in one of two contexts (Gerry, 2026-12-20: not map-only), decided at the press:
    // - Map: DynamicMap.mapMaximized, the cursor in the map (IsCursorInMapRectangle) and on the map rather than on a
    //   side panel above it. Ping marks what is under the cursor (HoverPick).
    // - Cockpit: the map closed and the local player flying: his aircraft alive and the one CombatHUD shows (the game's
    //   own test before it reacts to Select, CombatHUD.LateUpdate), with GameManager.flightControlsEnabled (off while
    //   the pause or join menu or a dialogue is up). Ping marks what the game's Target Select would pick (CockpitPick).
    // Neither while typing (InputFieldChecker.InsideInputField), with the chat (CursorFlags.Chat) or the game menu open.
    // Bindings on the left or right mouse button (Fire and Free Look in the cockpit) count on the map only.
    // Game actions are read from the game's Rewired player (GameManager.playerInput), keys and mouse buttons from Unity's
    // input; modifiers must match exactly. The hold time is the player's own press delay (PlayerSettings.pressDelay).
    // While a press is owned, InputPatches skip the game's own reaction to the same input, in both contexts.
    internal static class PingInput
    {
        private static List<BindingGroup> groups = new List<BindingGroup>();
        private static readonly Dictionary<BindingGroup, InputContext> pressContext = new Dictionary<BindingGroup, InputContext>();
        private static readonly PointerEventData pointerData = new PointerEventData(null);
        private static readonly List<RaycastResult> raycastResults = new List<RaycastResult>();
        private static EventSystem pointerSystem;
        private static readonly Dictionary<string, KeyCode> keyCodes = new Dictionary<string, KeyCode>();
        private static bool warnedModUnbound;

        private static bool IsKeyName(string name) => Enum.IsDefined(typeof(KeyCode), name);

        internal static void Rebuild()
        {
            var bindings = new List<KeyValuePair<PingAction, Binding>>();
            Add(bindings, PingAction.Ping, Plugin.PingBinding.Value);
            Add(bindings, PingAction.UnpingLast, Plugin.UnpingLastBinding.Value);
            Add(bindings, PingAction.ClearAll, Plugin.ClearAllBinding.Value);
            Add(bindings, PingAction.PlaceWaypoint, Plugin.WaypointBinding.Value);
            // The mod's own actions in the game's controls settings, each a binding of its own.
            if (RewiredActions.Available)
            {
                bindings.Add(new KeyValuePair<PingAction, Binding>(PingAction.Ping, Binding.Direct(RewiredActions.Ping)));
                bindings.Add(new KeyValuePair<PingAction, Binding>(PingAction.UnpingLast, Binding.Direct(RewiredActions.UnpingLast)));
                // Phase 22 (Seb, 2026-12-21): like the game's unlock key, held to the press delay it clears all own pings;
                // a short press then removes the last one on release (ChordTracker).
                bindings.Add(new KeyValuePair<PingAction, Binding>(PingAction.ClearAll, Binding.Direct(RewiredActions.UnpingLast, hold: true)));
                bindings.Add(new KeyValuePair<PingAction, Binding>(PingAction.ClearAll, Binding.Direct(RewiredActions.ClearAll)));
                bindings.Add(new KeyValuePair<PingAction, Binding>(PingAction.PlaceWaypoint, Binding.Direct(RewiredActions.PlaceWaypoint)));
                bindings.Add(new KeyValuePair<PingAction, Binding>(PingAction.LockPings, Binding.Direct(RewiredActions.LockPings)));
            }
            var warnings = new List<string>();
            groups = BindingSet.Build(bindings, warnings);
            pressContext.Clear();
            foreach (string w in warnings) Plugin.Log.LogWarning("Bindings: " + w);
            foreach (BindingGroup g in groups)
                Plugin.Debug("binding " + g.Chord + " ->" + (g.ShortAction.HasValue ? " short " + g.ShortAction : "") +
                             (g.HoldAction.HasValue ? " hold " + g.HoldAction : "") + (g.Chord.WorksIn(InputContext.Cockpit) ? "" : " (map only)"));
        }

        private static void Add(List<KeyValuePair<PingAction, Binding>> into, PingAction action, string text)
        {
            var invalid = new List<string>();
            List<Binding> list = Binding.ParseList(text, IsKeyName, invalid);
            foreach (string bad in invalid) Plugin.Log.LogWarning($"Bindings: \"{bad}\" for {action} is not a valid binding; ignored.");
            foreach (Binding listed in list)
            {
                Binding b = listed;
                // The click actions ("Map ping (click)", "Place waypoint (click)") stand in for the left and right mouse
                // button; without them in the game's controls, or without their default buttons, the buttons themselves.
                int fallback = b.Kind == TriggerKind.GameAction ? ClickActions.FallbackMouseButton(b.Trigger) : -1;
                if (fallback >= 0 && (!RewiredActions.Available || RewiredActions.ClickState == ModifierState.Fallback ||
                                      (Rewired.ReInput.isReady && Rewired.ReInput.mapping.GetAction(b.Trigger) == null)))
                {
                    b = b.OnMouse(fallback);
                    Plugin.Log.LogInfo($"Bindings: \"{listed}\" for {action} uses Mouse{fallback} (the click action is not in the game's controls).");
                }
                if (b.Kind == TriggerKind.GameAction && Rewired.ReInput.isReady && Rewired.ReInput.mapping.GetAction(b.Trigger) == null)
                {
                    Plugin.Log.LogWarning($"Bindings: the game has no action \"{b.Trigger}\" ({action}); \"{b}\" ignored.");
                    continue;
                }
                into.Add(new KeyValuePair<PingAction, Binding>(action, b));
            }
            if (list.Count == 0) Plugin.Log.LogWarning($"Bindings: {action} has no valid binding (\"{text}\").");
        }

        internal static void Tick(double now)
        {
            if (groups.Count == 0) return;
            float delay = Mathf.Max(0.05f, PlayerSettings.pressDelay);
            Modifiers held = HeldModifiers();
            InputContext? context = null;
            string block = null;
            foreach (BindingGroup g in groups)
            {
                bool down = IsDown(g.Chord);
                bool armed = false;
                if (down && !g.Tracker.WasDown && !g.Tracker.Active && g.Chord.ModifiersMatch(held))
                {
                    if (context == null) context = CurrentContext(out block);
                    if (context == InputContext.None) Plugin.Debug("binding " + g.Chord + " pressed but not armed: " + block);
                    else if (!WorksIn(g.Chord, context.Value)) Plugin.Debug("binding " + g.Chord + " pressed but not armed: left and right mouse bindings work on the map only");
                    else
                    {
                        armed = true;
                        pressContext[g] = context.Value;
                    }
                }
                if (down && !g.Tracker.WasDown && !armed && (g.Chord.Modifiers & Modifiers.Mod) != 0 && (held & Modifiers.Mod) == 0 && !warnedModUnbound &&
                    RewiredActions.State != ModifierState.Fallback && !RewiredActions.ModifierBound())
                {
                    warnedModUnbound = true;
                    Plugin.Debug("binding " + g.Chord + " pressed: the Ping modifier has no key (Controls > Edit bindings > NO-Pings), so Mod bindings cannot fire");
                }
                PressEvent e = g.Tracker.Update(down, armed, now, delay);
                PingAction? action = g.ActionFor(e);
                if (action.HasValue) Run(action.Value, pressContext.TryGetValue(g, out InputContext c) ? c : InputContext.Map);
            }
        }

        /// <summary>Forgets presses in progress, e.g. when the bindings were changed.</summary>
        internal static void Reset()
        {
            foreach (BindingGroup g in groups) g.Tracker.Reset();
            pressContext.Clear();
        }

        /// <summary>
        /// True while the game's own reaction to this game action must not fire: a press of it is owned, or it is being
        /// pressed right now with a binding's modifiers where that binding counts (this frame's press may not have reached
        /// the tracker yet when game code runs first).
        /// </summary>
        internal static bool OwnsAction(string actionName)
        {
            foreach (BindingGroup g in groups)
            {
                if (g.Chord.Kind != TriggerKind.GameAction || !string.Equals(g.Chord.Trigger, actionName, StringComparison.OrdinalIgnoreCase)) continue;
                if (OwnsNow(g)) return true;
            }
            return false;
        }

        /// <summary>The same for a mouse button bound directly (e.g. "Alt+Mouse0").</summary>
        internal static bool OwnsMouse(int button)
        {
            foreach (BindingGroup g in groups)
            {
                if (g.Chord.Kind != TriggerKind.Mouse || g.Chord.MouseButton != button) continue;
                if (OwnsNow(g)) return true;
            }
            return false;
        }

        private static bool OwnsNow(BindingGroup g)
        {
            if (g.Tracker.Owned) return true;
            if (g.Tracker.WasDown || !IsDown(g.Chord) || !g.Chord.ModifiersMatch(HeldModifiers())) return false;
            return WorksIn(g.Chord, CurrentContext(out _));
        }

        /// <summary>Binding.WorksIn, plus: a mod action bound in the controls settings to the left or right mouse button
        /// counts on the map only, like a Mouse0/Mouse1 binding in the config.</summary>
        private static bool WorksIn(Binding b, InputContext context)
        {
            if (!b.WorksIn(context)) return false;
            return !(b.AnyModifiers && context == InputContext.Cockpit && RewiredActions.FromLeftOrRightMouse(b.Trigger));
        }

        private static void Run(PingAction action, InputContext context)
        {
            Plugin.Debug("binding fired: " + action + " (" + context + ")");
            switch (action)
            {
                // The game's target select and deselect sounds, only when something happened (as the game does).
                case PingAction.Ping:
                    if (context == InputContext.Cockpit ? PingInCockpit() : PingOnMap()) Sounds.Play(PingSound.Ping);
                    break;
                case PingAction.UnpingLast:
                    if (PingService.UnpingLast()) Sounds.Play(PingSound.UnpingLast);
                    break;
                case PingAction.ClearAll:
                    if (PingService.ClearOwn() > 0) Sounds.Play(PingSound.ClearAll);
                    break;
                case PingAction.LockPings:
                    if (TargetPings.LockAll() > 0) Sounds.PlayLock();
                    break;
                case PingAction.PlaceWaypoint:
                    // The click actions are map-only (WorksIn); the direct "Place waypoint" action (Seb, 2026-12-20) and
                    // key bindings also work in the cockpit, at the point the cockpit ping would mark.
                    if (context == InputContext.Map ? WaypointOnMap() : WaypointInCockpit()) Sounds.Play(PingSound.Ping);
                    break;
            }
        }

        /// <summary>Pings what is under the cursor on the map; true when a ping was placed.</summary>
        private static bool PingOnMap()
        {
            DynamicMap map = DynamicMap.i;
            if (map == null) return false;
            HoverTarget hover = HoverPick.Pick(map, out Unit unit, out GlobalPosition ground);
            return Place(hover, unit, ground, "map");
        }

        /// <summary>Places a waypoint on the map at the cursor, on the ground position under it.</summary>
        private static bool WaypointOnMap()
        {
            DynamicMap map = DynamicMap.i;
            if (map == null) return false;
            HoverPick.Pick(map, out _, out GlobalPosition ground);
            return Waypoints.PlaceAt(ground);
        }

        /// <summary>A waypoint at the ground point the cockpit ping would use (where the view meets the ground), at the
        /// WP tab's height.</summary>
        private static bool WaypointInCockpit()
        {
            HoverTarget hover = CockpitPick.Pick(out Unit unit, out GlobalPosition ground, out string how);
            Plugin.Debug("waypoint (cockpit, " + how + "): " + hover);
            if (hover == HoverTarget.Nothing) return false;
            // On a unit the point under it (an enemy's as the side knows it, like a target ping); else the ground in view.
            GlobalPosition at = ground;
            if (unit != null)
            {
                FactionHQ hq = GameContext.LocalHQ;
                at = hq != null && hq.TryGetKnownPosition(unit, out GlobalPosition known) ? known : unit.GlobalPosition();
            }
            return Waypoints.PlaceAt(at);
        }

        /// <summary>Pings what the game's target select would pick in the cockpit, else the ground in view.</summary>
        private static bool PingInCockpit()
        {
            HoverTarget hover = CockpitPick.Pick(out Unit unit, out GlobalPosition ground, out string how);
            return Place(hover, unit, ground, "cockpit, " + how);
        }

        private static bool Place(HoverTarget hover, Unit unit, GlobalPosition ground, string where)
        {
            // Phase 9 (Seb, 2026-12-21): a ping on the own aircraft marks the ground below it, on the map and in the
            // cockpit (the cockpit pick gives no ground point for a unit it picked).
            if (hover == HoverTarget.Self && unit != null) ground = unit.GlobalPosition();
            PingKind kind = PingRules.KindFor(hover);
            Plugin.Debug("ping (" + where + "): " + hover + (unit != null ? " (" + unit.unitName + ", id " + unit.persistentID.Id + ")" : "") + " -> " + kind);
            switch (kind)
            {
                case PingKind.Ground:
                    return PingService.PlaceOwn(PingKind.Ground, ground, 0);
                case PingKind.Target:
                    // Phase 11 (Seb, 2026-12-21): any unit, an enemy or a friendly one, players included; a friendly
                    // player is no longer asked to be a wingman (that is ASK on the WING tab).
                    FactionHQ hq = GameContext.LocalHQ;
                    GlobalPosition at = hq != null && hq.TryGetKnownPosition(unit, out GlobalPosition known) ? known : unit.GlobalPosition();
                    return PingService.PlaceOwn(PingKind.Target, at, unit.persistentID.Id);
                default:
                    return false;
            }
        }

        /// <summary>The context a press would count in right now.</summary>
        internal static InputContext CurrentContext(out string block)
        {
            var s = new InputState
            {
                MapMaximized = DynamicMap.mapMaximized,
                Typing = NuclearOption.MissionEditorScripts.InputFieldChecker.InsideInputField,
                ChatOpen = CursorManager.GetFlag(CursorFlags.Chat),
                MenuOpen = CursorManager.GetFlag(CursorFlags.GameMenu),
            };
            if (s.MapMaximized)
            {
                DynamicMap map = DynamicMap.i;
                s.HasMap = map != null;
                s.CursorInMap = s.HasMap && map.IsCursorInMapRectangle();
                // The UI raycast only when it can still matter.
                s.CursorOnMapUi = s.CursorInMap && !s.Typing && !s.ChatOpen && !s.MenuOpen && CursorOverMap(map);
            }
            else
            {
                s.Flying = Flying();
                s.FlightControls = GameManager.flightControlsEnabled;
            }
            return InputGate.Resolve(s, out block);
        }

        /// <summary>The local player flies: his aircraft exists, is alive, and is the one the combat HUD shows.</summary>
        private static bool Flying()
        {
            if (!GameManager.GetLocalAircraft(out Aircraft aircraft) || aircraft == null || aircraft.disabled) return false;
            return CombatHUD.i != null && CombatHUD.i.aircraft == aircraft;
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
            bool alt = Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt) || Input.GetKey(KeyCode.AltGr);
            if (alt) m |= Modifiers.Alt;
            if (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl)) m |= Modifiers.Ctrl;
            if (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)) m |= Modifiers.Shift;
            // "Mod": the "Ping modifier" action from the game's controls settings; the Alt keys only in the fallback
            // (actions not injected, or the default keys could not be added).
            if (RewiredActions.ModifierHeld(alt)) m |= Modifiers.Mod;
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
