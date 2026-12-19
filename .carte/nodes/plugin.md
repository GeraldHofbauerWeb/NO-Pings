---
kind: class
title: Plugin
summary: "BepInEx entry point: config (bindings, lifetimes, display, debug), Harmony patches one class at a time, and the frame loop on its own GameObject."
anchors:
  - path: src/Plugin.cs
    symbol: Plugin
    lines: [15, 126]
    hash: sha256:16c99aec3cfec2c2
    quote: "public class Plugin : BaseUnityPlugin"
  - path: src/Game/Drivers.cs
    symbol: EarlyDriver
    lines: [10, 29]
    hash: sha256:75611efb1935acdb
    quote: "internal sealed class EarlyDriver : MonoBehaviour"
tags: [entry]
updated: 2026-12-19T22:26:13Z
author: claude
---

## What
Config entries:
- `Bindings.Ping` (`Alt+Select`), `Bindings.UnpingLast` (`Alt+Cancel`), `Bindings.ClearAll` (`Alt+Cancel:hold`), each a [Binding](../nodes/binding.md) text;
- `Pings.GroundLifetime` (90 s), `Pings.TargetLifetime` (300 s), `Pings.MaxPerPlayer` (5): assumed defaults for Gerry and Seb;
- `Display.PlayerPings`, `MissionTargets`, `AcceptedRequests`, `Objectives`;
- `Debug.DebugOutput` (sends, receives, rejections, routes, bindings), `Debug.RuntimeDump`.

Harmony patches go class by class, so one that misses its target after a game update costs only itself.

`EarlyDriver.Update` (execution order -1000): ping service, Steam transport, input, settings tab, runtime dump. `LateDriver.LateUpdate` (30000): map layer and cockpit overlay. Each part catches its own errors.

## Why
Running input early lets a binding own a press before the game's scripts read the same input. The defaults use the game's own Select and Cancel actions, so they follow the player's game bindings (Gerry, 2026-12-19).
