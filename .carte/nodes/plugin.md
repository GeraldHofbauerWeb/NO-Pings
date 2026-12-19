---
kind: class
title: Plugin
summary: "BepInEx entry point: the ping, unping-last and clear-all bindings, the debug switches, and the phase 0 dump."
anchors:
  - path: src/Plugin.cs
    symbol: Plugin
    lines: [11, 42]
    hash: sha256:6cae56c1b86f685f
    quote: "public class Plugin : BaseUnityPlugin"
tags: [entry]
updated: 2026-12-19T21:51:09Z
author: claude
---

## What
Loads with the game and creates these config entries:
- `Bindings.Ping` (default `Alt+Select`), `Bindings.UnpingLast` (`Alt+Deselect`), `Bindings.ClearAll` (`Alt+Deselect All`), each a [Binding](../nodes/binding.md) text;
- `Debug.DebugOutput`;
- `Debug.RuntimeDump`, on in 0.1.0.

`Update()` hands every frame to [RuntimeDump](../nodes/runtime-dump.md).

## Why
- The defaults use the game's own select and deselect actions, so they follow the player's game bindings (Gerry, 2026-12-19). The two deselect names are placeholders until the dump shows the game's action names.
- Adding actions to Rewired's controls menu at runtime is fragile, so the mod keeps its bindings in its own config.
