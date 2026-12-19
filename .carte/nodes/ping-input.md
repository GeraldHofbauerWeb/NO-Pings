---
kind: class
title: PingInput
summary: Reads the bindings each frame (several per action), decides map or cockpit at the press, runs ping, unping last and clear all; tells the patches when the mod owns an input.
anchors:
  - path: src/Game/PingInput.cs
    symbol: PingInput
    lines: [22, 275]
    hash: sha256:18df7efe8eed92db
    quote: internal static class PingInput
tags: [client]
updated: 2026-12-19T22:55:29Z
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
