---
kind: class
title: Plugin
summary: "BepInEx entry point: config (bindings, display, debug, the migrations), Harmony patches one class at a time, and the frame loop on its own GameObject."
anchors:
  - path: src/Plugin.cs
    symbol: Plugin
    lines: [16, 281]
    hash: sha256:4a78775142aa2b74
    quote: "public class Plugin : BaseUnityPlugin"
  - path: src/Game/Drivers.cs
    symbol: EarlyDriver
    lines: [10, 40]
    hash: sha256:f6c95a50b2aa1786
    quote: "internal sealed class EarlyDriver : MonoBehaviour"
tags: [entry]
updated: 2026-12-22T15:31:59Z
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

`Sound.PingSounds` (on by default) switches the ping sounds.

**Controls (2026-12-20):** `Bindings.Ping` defaults to `Alt+Select, Alt+Mouse0`; every binding text may list several, separated by ','. `General.ConfigVersion` updates a config saved by 0.2.0 with the old ping default once.

**0.2.2:** binding defaults use `Mod` (the modifier from the game's controls settings); `ConfigVersion` 3 migrates the 0.2.x Alt defaults once. The lifetimes, the cap, the display toggles and the sound switch are set on the PNG tab's settings page.

**0.2.3:** `Controls.DefaultKeysApplied` remembers that the Ping modifier got its default keys once; `EarlyDriver` also runs `RewiredActions.Tick` (deferred save, late Rewired).

**0.3.0:** `ConfigVersion` 4 turns the 0.2 default `Mod+Select, Mod+Mouse0` into `Mod+Select, Mod+NOPingsMapClick`; new entries `Bindings.Waypoint`, `Wingmen.List`, `Wingmen.ShareWithTeam`, `Waypoints.Height`, `Waypoints.ArrivalRadius`, `Display.StaleContacts`, `Controls.DefaultClicksApplied`. The drivers also run the wingmen, the waypoints, the WP tab and the waypoint map.

**0.3.4:** `Display.StaleFadeSeconds` (60) and `Waypoints.RouteLines` (on); `Display.StaleContacts` now switches the fade of unseen enemies.

**0.3.6:** `Colours.Players` (picked player colours, own included).

**0.3.7:** `Map.WingmanInfo` (on); the drivers also run the MAP-tab toggle and the wingman info.

**0.4.0:** no `BepInProcess` filter (the Linux dedicated server is another process); `Headless` (batch mode): no patches, no client parts, only the server half.

**0.5.0:** `Wingmen.ShareWithTeam` defaults to off, `Wingmen.TeamDefault` resets older files once; `Wingmen.NamesOnHud`, `Display.WingmanColour`; `Map.WingmanInfo` is gone.

## 0.6.0
`Pings.Lifetime` (one for both kinds) replaces `GroundLifetime`/`TargetLifetime`; `MigrateChoices` runs ConfigVersion 5 once (the old entries are read, migrated and removed from the file) and snaps lifetime, pings per player and arrival radius into their sets at every start. `Debug.PanelDump` (on) arms the panel dump.

## 0.7.0
`Waypoints.ArrivalRadius` is the radius for new waypoints (each waypoint keeps its own); the Ping binding text no longer promises a follow waypoint.

## 0.8.0
ConfigVersion 6: the arrival radius moves onto 1, 3, 5, 8 nm. The config's change hooks refresh PNG and WING.

## 0.9.0
`Display.WingmanColour` is read once, moved by `ColourStore.MigrateWingman` and removed.

## 0.15.0 (phase 24)
The config keys `Display.AcceptedRequests` / `Display.Objectives` are kept but unused; `Display.MissionTargets` is the COMMANDER switch.

## 0.17.0 (phase 26)
`Pings.Lifetime`, `Pings.MaxPerPlayer` and `Controls.DefaultClicksApplied` leave the config (`ConfigVersion` 7, `Forget`); `Controls.DefaultActionKeysApplied` is new.

## 0.17.1 (phase 27)
`Display.PlayerPings`, `MissionTargets`, `AcceptedRequests` and `Objectives` leave the config (`ConfigVersion` 8).
