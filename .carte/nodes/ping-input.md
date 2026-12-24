---
kind: class
title: PingInput
summary: Reads the bindings each frame (the game's controls settings via the Ping modifier, direct and click actions, plus the config combinations), decides map or cockpit at the press, runs ping, unping, clear, waypoint, wingman request and follow; tells the patches when the mod owns an input.
anchors:
  - path: src/Game/PingInput.cs
    symbol: PingInput
    lines: [22, 336]
    hash: sha256:337a07f96dae4cc6
    quote: internal static class PingInput
tags: [client]
updated: 2026-12-21T17:28:15Z
author: claude
---

## What
- Each config text may list several bindings, separated by ','. Defaults: ping `Alt+Select, Alt+Mouse0`, unping last `Alt+Cancel`, clear all `Alt+Cancel:hold`.
- Game actions through the game's Rewired player (`GameManager.playerInput.GetButton`), keys and mouse buttons through Unity's input; modifiers exact; hold time `PlayerSettings.pressDelay`.
- **Context at the press** ([InputGate](../nodes/input-gate.md)):
  - map: maximized, cursor in the map rectangle and on the map itself (an EventSystem raycast, so not on a side panel above it);
  - cockpit: map closed, the local aircraft alive and the one `CombatHUD` shows, `GameManager.flightControlsEnabled`;
  - neither while typing (`InputFieldChecker.InsideInputField`), with the chat (`CursorFlags.Chat`) or the game menu open.
  Bindings on Mouse0/Mouse1 (Fire and Free Look in the cockpit) count on the map only. Each refused press logs its reason.
- Ping: on the map [HoverPick](../nodes/hover-pick.md), in the cockpit [CockpitPick](../nodes/cockpit-pick.md), then [PingRules](../nodes/ping-rules.md); Wingman and Follow only log (phase 2).
- `OwnsAction`/`OwnsMouse`: a press is owned, or is being made right now with the binding's modifiers where it counts (for game code that runs before the tracker this frame).

**Sounds (2026-12-20):** a ping that was placed, a last ping that was removed and a clear that removed something play the game's target sounds through [Sounds](../nodes/sounds.md).

## Why
Gerry (2026-12-20): the controls are not map-only; Alt+Select also pings in the cockpit, Alt+left click on the map.

**Keys in the game's controls (2026-12-20):** `Mod` in a binding text is the "Ping modifier" action from [RewiredActions](../nodes/rewired-actions.md) (the Alt keys if the actions are missing); the direct actions "Ping", "Unping last", "Clear all pings" are bindings of their own.

**0.2.3:** `Mod` is held as [ModifierDefaults](../nodes/modifier-defaults.md) says (the action, or the Alt keys in the fallback); a Mod binding pressed while the modifier has no key logs that once.

**0.3.0:** the `Waypoint` binding (`Mod+NOPingsWaypointClick`) places a waypoint at the cursor on the map; Mod+Select on a friendly player asks him to be a wingman, on the own aircraft toggles the follow waypoint ([Waypoints](../nodes/waypoints.md), [Wingmen](../nodes/wingman-store.md)). A click action that is not in the game's controls, or whose default could not be added, stands in as Mouse0/Mouse1.

**0.3.7:** the direct "Place waypoint" action places a waypoint on the map at the cursor and in the cockpit at the cockpit ping's point (an enemy at his known position), at the WP tab's height.

## 0.7.0 (phase 9)
`Place` takes the own aircraft's position for a `Self` hover (map and cockpit) and places a ground ping; the follow case is gone.

## 0.8.0 (phase 11)
A friendly unit or player gives a unit ping (`Target`) like an enemy; the wingman request by ping is gone.

## 0.14.2-0.14.4
The "Unping last" action has the game's press-and-hold: a hold clears all own pings (0.14.4, the coordinator).

## 0.16.0 (phase 25)
The direct action "Lock pings" (`NOPingsLockPings`, unbound) and the PNG tab's LOCK PINGS button call `TargetPings.LockAll` (`src/Game/TargetPings.cs`): the visible pinged enemy units join the target list, chosen and ordered by `Core.LockPings`. Gerry (2026-12-23): all visible pings, added to the current targets.

## 0.17.0 (phase 26)
`GroundPing`: the ground under the map cursor, or `CockpitPick.PickGround`, never a unit. Waypoints are placed on the map only: `BindingGroup.WorksIn` does not arm them in the cockpit, and the cockpit placement is gone. The click actions are plain `Mod+Mouse0` / `Mod+Mouse1` again.
