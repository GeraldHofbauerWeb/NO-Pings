---
kind: class
title: Plugin
summary: "BepInEx entry point: config (bindings, lifetimes, display, debug), Harmony patches one class at a time, and the frame loop on its own GameObject."
anchors:
  - path: src/Plugin.cs
    symbol: Plugin
    lines: [15, 163]
    hash: sha256:71849e6e820eca47
    quote: "public class Plugin : BaseUnityPlugin"
  - path: src/Game/Drivers.cs
    symbol: EarlyDriver
    lines: [10, 30]
    hash: sha256:0daaf7dedde6d3e1
    quote: "internal sealed class EarlyDriver : MonoBehaviour"
tags: [entry]
updated: 2026-12-19T23:48:55Z
author: claude
---

Anchors now:
  src/Plugin.cs Plugin: changed 15-155
  src/Game/Drivers.cs EarlyDriver: changed 10-29
Relations:
  -> calls cockpit-overlay [plugin.calls.cockpit-overlay]: LateDriver: draws the cockpit markers after the camera moved.
  -> calls map-layer [plugin.calls.map-layer]: LateDriver: draws the map markers.
  -> calls ping-input [plugin.calls.ping-input]: EarlyDriver: reads the bindings every frame, before the game's scripts.
  -> calls ping-service [plugin.calls.ping-service]: EarlyDriver: mission check and sweep every frame.
  -> calls ping-settings [plugin.calls.ping-settings]: EarlyDriver: installs the tab late if needed, keeps its text current.
  -> calls runtime-dump [plugin.calls.runtime-dump]: Update() lets the dump check whether the map is maximized.
  -> calls steam-transport [plugin.calls.steam-transport]: EarlyDriver: roster, hellos, receive every frame.
  -> configures map-layer [plugin.configures.map-layer]: The ping and cancel bindings.
  -> configures ping-input [plugin.configures.ping-input]: The three binding texts; rebuilt when they change.
  -> configures ping-service [plugin.configures.ping-service]: Lifetimes, cap and display toggles.
  -> configures rewired-actions [plugin.configures.rewired-actions]: Its prefix is one of the Harmony patches.
  -> documents plan [plugin.documents.plan]: The plan describes what the plugin will grow into.
  -> uses binding [plugin.uses.binding]: The Ping, UnpingLast and ClearAll config texts are bindings.

Anchors now:
  src/Plugin.cs Plugin: changed 15-144
  src/Game/Drivers.cs EarlyDriver: ok 10-29
Relations:
  -> calls cockpit-overlay [plugin.calls.cockpit-overlay]: LateDriver: draws the cockpit markers after the camera moved.
  -> calls map-layer [plugin.calls.map-layer]: LateDriver: draws the map markers.
  -> calls ping-input [plugin.calls.ping-input]: EarlyDriver: reads the bindings every frame, before the game's scripts.
  -> calls ping-service [plugin.calls.ping-service]: EarlyDriver: mission check and sweep every frame.
  -> calls ping-settings [plugin.calls.ping-settings]: EarlyDriver: installs the tab late if needed, keeps its text current.
  -> calls runtime-dump [plugin.calls.runtime-dump]: Update() lets the dump check whether the map is maximized.
  -> calls steam-transport [plugin.calls.steam-transport]: EarlyDriver: roster, hellos, receive every frame.
  -> configures map-layer [plugin.configures.map-layer]: The ping and cancel bindings.
  -> configures ping-input [plugin.configures.ping-input]: The three binding texts; rebuilt when they change.
  -> configures ping-service [plugin.configures.ping-service]: Lifetimes, cap and display toggles.
  -> documents plan [plugin.documents.plan]: The plan describes what the plugin will grow into.
  -> uses binding [plugin.uses.binding]: The Ping, UnpingLast and ClearAll config texts are bindings.

Anchors now:
  src/Plugin.cs Plugin: changed 15-130
  src/Game/Drivers.cs EarlyDriver: ok 10-29
Relations:
  -> calls cockpit-overlay [plugin.calls.cockpit-overlay]: LateDriver: draws the cockpit markers after the camera moved.
  -> calls map-layer [plugin.calls.map-layer]: LateDriver: draws the map markers.
  -> calls ping-input [plugin.calls.ping-input]: EarlyDriver: reads the bindings every frame, before the game's scripts.
  -> calls ping-service [plugin.calls.ping-service]: EarlyDriver: mission check and sweep every frame.
  -> calls ping-settings [plugin.calls.ping-settings]: EarlyDriver: installs the tab late if needed, keeps its text current.
  -> calls runtime-dump [plugin.calls.runtime-dump]: Update() lets the dump check whether the map is maximized.
  -> calls steam-transport [plugin.calls.steam-transport]: EarlyDriver: roster, hellos, receive every frame.
  -> configures map-layer [plugin.configures.map-layer]: The ping and cancel bindings.
  -> configures ping-input [plugin.configures.ping-input]: The three binding texts; rebuilt when they change.
  -> configures ping-service [plugin.configures.ping-service]: Lifetimes, cap and display toggles.
  -> documents plan [plugin.documents.plan]: The plan describes what the plugin will grow into.
  -> uses binding [plugin.uses.binding]: The Ping, UnpingLast and ClearAll config texts are bindings.

Anchors now:
  src/Plugin.cs Plugin: changed 15-126
  src/Game/Drivers.cs EarlyDriver: ok 10-29
Relations:
  -> calls cockpit-overlay [plugin.calls.cockpit-overlay]: LateDriver: draws the cockpit markers after the camera moved.
  -> calls map-layer [plugin.calls.map-layer]: LateDriver: draws the map markers.
  -> calls ping-input [plugin.calls.ping-input]: EarlyDriver: reads the bindings every frame, before the game's scripts.
  -> calls ping-service [plugin.calls.ping-service]: EarlyDriver: mission check and sweep every frame.
  -> calls ping-settings [plugin.calls.ping-settings]: EarlyDriver: installs the tab late if needed, keeps its text current.
  -> calls runtime-dump [plugin.calls.runtime-dump]: Update() lets the dump check whether the map is maximized.
  -> calls steam-transport [plugin.calls.steam-transport]: EarlyDriver: roster, hellos, receive every frame.
  -> configures map-layer [plugin.configures.map-layer]: The ping and cancel bindings.
  -> configures ping-input [plugin.configures.ping-input]: The three binding texts; rebuilt when they change.
  -> configures ping-service [plugin.configures.ping-service]: Lifetimes, cap and display toggles.
  -> documents plan [plugin.documents.plan]: The plan describes what the plugin will grow into.
  -> uses binding [plugin.uses.binding]: The Ping, UnpingLast and ClearAll config texts are bindings.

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

`Sound.PingSounds` (on by default) switches the ping sounds.

**Controls (2026-12-20):** `Bindings.Ping` defaults to `Alt+Select, Alt+Mouse0`; every binding text may list several, separated by ','. `General.ConfigVersion` updates a config saved by 0.2.0 with the old ping default once.

**0.2.2:** binding defaults use `Mod` (the modifier from the game's controls settings); `ConfigVersion` 3 migrates the 0.2.x Alt defaults once. The lifetimes, the cap, the display toggles and the sound switch are set on the PNG tab's settings page.

**0.2.3:** `Controls.DefaultKeysApplied` remembers that the Ping modifier got its default keys once; `EarlyDriver` also runs `RewiredActions.Tick` (deferred save, late Rewired).
