---
kind: class
title: Plugin
summary: "BepInEx entry point: binds the ping and cancel keys and the debug switch."
anchors:
  - path: src/Plugin.cs
    symbol: Plugin
    lines: [12, 32]
    hash: sha256:96a5785cd52b3c4a
    quote: "public class Plugin : BaseUnityPlugin"
tags: [entry]
updated: 2026-12-19T21:20:07Z
author: claude
---

## What
Loads with the game and creates the config entries `Bindings.Ping`, `Bindings.CancelAll` and `Debug.DebugOutput`.

## How
The bindings are BepInEx `KeyboardShortcut`s, so a key or a mouse button with modifiers works (Gerry: configurable bindings). The defaults (middle mouse, Ctrl+middle mouse) are placeholders until a runtime check shows which mouse buttons the game leaves free.

## Why
The game binds its controls with Rewired. Adding actions to Rewired's controls menu at runtime is fragile, so the mod keeps its keys in its own config, as NO-Companion does.
