---
kind: class
title: PingInput
summary: Reads the three bindings each frame and runs ping, unping last and clear all; tells the patches when the mod owns an input.
anchors:
  - path: src/Game/PingInput.cs
    symbol: PingInput
    lines: [17, 205]
    hash: sha256:fb5cab830280f193
    quote: internal static class PingInput
tags: [client]
updated: 2026-12-19T22:26:13Z
author: claude
---

## What
- Game actions through the game's Rewired player (`GameManager.playerInput.GetButton`), keys and mouse buttons through Unity's input; modifiers exact; hold time `PlayerSettings.pressDelay`.
- Armed only when: map maximized, cursor in the map rectangle and on the map itself (not on a side panel above it, checked by an EventSystem raycast), nobody typing (`InputFieldChecker.InsideInputField`, `CursorFlags.Chat`), no game menu.
- Ping: [HoverPick](../nodes/hover-pick.md), then [PingRules](../nodes/ping-rules.md); Wingman and Follow only log (phase 2).
- `OwnsAction`/`OwnsMouse`: a press is owned, or is being made right now with the binding's modifiers on the open map (for game code that runs before the tracker this frame).
