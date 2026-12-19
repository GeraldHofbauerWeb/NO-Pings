---
kind: class
title: Plugin
summary: "BepInEx entry point: the ping, unping-last and clear-all bindings, the debug switches, and the phase 0 dump."
anchors:
  - path: src/Plugin.cs
    symbol: Plugin
    lines: [11, 44]
    hash: sha256:260f8c2add97d9f1
    quote: "public class Plugin : BaseUnityPlugin"
tags: [entry]
updated: 2026-12-19T21:54:08Z
author: claude
---

## What
Loads with the game and creates these config entries:
- `Bindings.Ping` (default `Alt+Select`), `Bindings.UnpingLast` (`Alt+Cancel`), `Bindings.ClearAll` (`Alt+Cancel:hold`), each a [Binding](../nodes/binding.md) text;
- `Debug.DebugOutput`;
- `Debug.RuntimeDump`, off since the phase 0 dump is done (switch on again after a game update).

`Update()` hands every frame to [RuntimeDump](../nodes/runtime-dump.md).

## Why
The defaults use the game's own Select and Cancel actions, so they follow the player's game bindings (Gerry, 2026-12-19). Adding actions to Rewired's controls menu at runtime is fragile, so the mod keeps its bindings in its own config.
