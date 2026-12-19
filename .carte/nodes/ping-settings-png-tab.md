---
kind: component
title: Ping settings (PNG tab)
summary: "The \"PNG\" tab on the map's left side panel with two pages: Pings (the active pings) and Settings (what shows, lifetimes, pings per player, sounds)."
anchors:
  - path: src/Game/SettingsTab.cs
    symbol: SettingsTab
    lines: [24, 613]
    hash: sha256:c9cffdaf87df65af
    quote: internal static class SettingsTab
tags: [client]
updated: 2026-12-19T23:48:55Z
author: claude
---

Anchors now:
  src/Game/SettingsTab.cs SettingsTab: changed 24-604
Relations:
  -> calls game-dynamic-map [ping-settings.calls.game-dynamic-map]: SetMapTarget when a ping row is clicked.
  -> calls ping-service [ping-settings.calls.ping-service]: Clear my pings; display toggles re-applied.
  -> configures map-layer [ping-settings.configures.map-layer]: Which ping types the layer and the cockpit show.
  -> extends game-virtual-mfd [ping-settings.extends.game-virtual-mfd]: A settings screen on the map's side panels, like the WP tab.
  -> uses ping-list [ping-settings.uses.ping-list]: Rows and steppers.
  -> writes wingman-store [ping-settings.writes.wingman-store]: Accepts and declines friend requests, sets colours.
  <- calls plugin [plugin.calls.ping-settings]: EarlyDriver: installs the tab late if needed, keeps its text current.

## What (2026-12-20)
- **Pings**, the page it opens on: up to 8 rows ([PingList](../nodes/ping-list.md)): shape, kind, sender, distance from the own aircraft, time left. A click centres the map on the ping with `DynamicMap.SetMapTarget`, as the game's objective and unit group lists do; own pings have a remove button (a drawn cross). "Clear my pings" and the status line ("Your pings", "Teammates with NO-Pings") below.
- **Settings:** the toggles for player pings, mission targets, accepted requests and objectives (the last three need a server with NO-Pings, phase 4); steppers for the ground ping and target designation lifetimes and the pings per player; the sound switch; one hint where the keys are: "Controls > Edit bindings > NO-Pings" ([RewiredActions](../nodes/rewired-actions.md)). Stored in the BepInEx config; changes apply at once, also to the pings already there.
- **Phase 2 (planned):** the friends list, open requests, each friend's colour.

## How
On the first free left button (index 3 to 5). A copy of the HUD tab's screen, cloned under an inactive holder so none of its scripts wake up (`HUDOptions` is a scene singleton), stripped of the game's scripts and rows, then put into `leftScreens`, with the button enabled again. The tab button's label and highlight sit on the button, so they come from the new button (or a copy of the HUD button's). Rows are the mod's own, in the game's font and the HUD toggles' on/off colours; the page tabs highlight in the on colour. Installed by a postfix on `VirtualMFD.Start`, or later when the map is first opened.

## Why
Gerry (2026-12-20): "bindings should be in the control settings, not shown here; two tabs: Pings [default] and Settings, where you set what is shown and also the duration" (his words).
