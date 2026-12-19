---
kind: class
title: Plugin
summary: "BepInEx entry point: binds the ping and cancel keys and the debug switches, and drives the phase 0 dump."
anchors:
  - path: src/Plugin.cs
    symbol: Plugin
    lines: [12, 38]
    hash: sha256:fb2797789355668e
    quote: "public class Plugin : BaseUnityPlugin"
tags: [entry]
updated: 2026-12-19T21:48:37Z
author: claude
---

## What
Loads with the game and creates these config entries:
- `Bindings.Ping`, `Bindings.CancelAll`;
- `Debug.DebugOutput`;
- `Debug.RuntimeDump`, on in 0.1.0.

`Update()` hands every frame to [RuntimeDump](../nodes/runtime-dump.md), which fires once when the map is first maximized.

## How
The bindings are BepInEx `KeyboardShortcut`s, so a key or a mouse button with modifiers works (Gerry: configurable bindings). The defaults (middle mouse, Ctrl+middle mouse) are placeholders until the dump shows which mouse buttons the game leaves free.

## Why
The game binds its controls with Rewired. Adding actions to Rewired's controls menu at runtime is fragile, so the mod keeps its keys in its own config, as NO-Companion does.
