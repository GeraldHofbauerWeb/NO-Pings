---
kind: class
title: PingInput
summary: Reads the three bindings each frame and runs ping, unping last and clear all; tells the patches when the mod owns an input.
anchors:
  - path: src/Game/PingInput.cs
    symbol: PingInput
    lines: [17, 218]
    hash: sha256:3f5ba9bfb2e78fd5
    quote: internal static class PingInput
tags: [client]
updated: 2026-12-19T22:44:29Z
author: claude
---

Anchors now:
  src/Game/PingInput.cs PingInput: changed 17-216
Relations:
  <- reads input-patches [input-patches.reads.ping-input]: OwnsAction and OwnsMouse decide whether the game's reaction is skipped.
  -> calls ping-service [ping-input.calls.ping-service]: Place, unping last, clear all.
  -> uses binding [ping-input.uses.binding]: Parses the config texts.
  -> uses chord-tracker [ping-input.uses.chord-tracker]: One tracker per chord decides short and hold.
  -> uses hover-pick [ping-input.uses.hover-pick]: What is under the cursor when the ping binding fires.
  -> uses ping-rules [ping-input.uses.ping-rules]: Hover target to ping kind.
  <- calls plugin [plugin.calls.ping-input]: EarlyDriver: reads the bindings every frame, before the game's scripts.
  <- configures plugin [plugin.configures.ping-input]: The three binding texts; rebuilt when they change.

## What
- Game actions through the game's Rewired player (`GameManager.playerInput.GetButton`), keys and mouse buttons through Unity's input; modifiers exact; hold time `PlayerSettings.pressDelay`.
- Armed only when: map maximized, cursor in the map rectangle and on the map itself (not on a side panel above it, checked by an EventSystem raycast), nobody typing (`InputFieldChecker.InsideInputField`, `CursorFlags.Chat`), no game menu.
- Ping: [HoverPick](../nodes/hover-pick.md), then [PingRules](../nodes/ping-rules.md); Wingman and Follow only log (phase 2).
- `OwnsAction`/`OwnsMouse`: a press is owned, or is being made right now with the binding's modifiers on the open map (for game code that runs before the tracker this frame).

**Sounds (2026-12-20):** a ping that was placed, a last ping that was removed and a clear that removed something play the game's target sounds through [Sounds](../nodes/sounds.md).
