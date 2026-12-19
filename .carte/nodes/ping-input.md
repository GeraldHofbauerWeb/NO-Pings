---
kind: class
title: PingInput
summary: Reads the bindings each frame (the game's controls settings via the Ping modifier and direct actions, plus the config combinations), decides map or cockpit at the press, runs ping, unping last and clear all; tells the patches when the mod owns an input.
anchors:
  - path: src/Game/PingInput.cs
    symbol: PingInput
    lines: [22, 289]
    hash: sha256:406888ae94ac72af
    quote: internal static class PingInput
tags: [client]
updated: 2026-12-19T23:48:55Z
author: claude
---

Anchors now:
  src/Game/PingInput.cs PingInput: changed 22-287
Relations:
  <- reads input-patches [input-patches.reads.ping-input]: OwnsAction and OwnsMouse decide whether the game's reaction is skipped.
  -> calls ping-service [ping-input.calls.ping-service]: Place, unping last, clear all.
  -> reads rewired-actions [ping-input.reads.rewired-actions]: The Ping modifier and the direct actions.
  -> uses binding [ping-input.uses.binding]: Parses the config texts.
  -> uses chord-tracker [ping-input.uses.chord-tracker]: One tracker per chord decides short and hold.
  -> uses cockpit-pick [ping-input.uses.cockpit-pick]: What a cockpit ping marks.
  -> uses hover-pick [ping-input.uses.hover-pick]: What is under the cursor when the ping binding fires.
  -> uses input-gate [ping-input.uses.input-gate]: Map or cockpit at the press, with the refusal reason.
  -> uses ping-rules [ping-input.uses.ping-rules]: Hover target to ping kind.
  <- calls plugin [plugin.calls.ping-input]: EarlyDriver: reads the bindings every frame, before the game's scripts.
  <- configures plugin [plugin.configures.ping-input]: The three binding texts; rebuilt when they change.

Anchors now:
  src/Game/PingInput.cs PingInput: changed 22-275
Relations:
  <- reads input-patches [input-patches.reads.ping-input]: OwnsAction and OwnsMouse decide whether the game's reaction is skipped.
  -> calls ping-service [ping-input.calls.ping-service]: Place, unping last, clear all.
  -> uses binding [ping-input.uses.binding]: Parses the config texts.
  -> uses chord-tracker [ping-input.uses.chord-tracker]: One tracker per chord decides short and hold.
  -> uses cockpit-pick [ping-input.uses.cockpit-pick]: What a cockpit ping marks.
  -> uses hover-pick [ping-input.uses.hover-pick]: What is under the cursor when the ping binding fires.
  -> uses input-gate [ping-input.uses.input-gate]: Map or cockpit at the press, with the refusal reason.
  -> uses ping-rules [ping-input.uses.ping-rules]: Hover target to ping kind.
  <- calls plugin [plugin.calls.ping-input]: EarlyDriver: reads the bindings every frame, before the game's scripts.
  <- configures plugin [plugin.configures.ping-input]: The three binding texts; rebuilt when they change.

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
