---
kind: component
title: Ping settings
summary: "The \"PNG\" tab on the map's left side panel: which ping types show, clear my pings, the bindings, status; friends follow in phase 2."
anchors:
  - path: src/Game/SettingsTab.cs
    symbol: SettingsTab
    lines: [20, 376]
    hash: sha256:bf211f6caf52cc95
    quote: internal static class SettingsTab
tags: [client]
updated: 2026-12-19T22:55:29Z
author: claude
---

Anchors now:
  src/Game/SettingsTab.cs SettingsTab: changed 20-376
Relations:
  -> calls ping-service [ping-settings.calls.ping-service]: Clear my pings; display toggles re-applied.
  -> configures map-layer [ping-settings.configures.map-layer]: Which ping types the layer and the cockpit show.
  -> extends game-virtual-mfd [ping-settings.extends.game-virtual-mfd]: A settings screen on the map's side panels, like the WP tab.
  -> writes wingman-store [ping-settings.writes.wingman-store]: Accepts and declines friend requests, sets colours.
  <- calls plugin [plugin.calls.ping-settings]: EarlyDriver: installs the tab late if needed, keeps its text current.

Anchors now:
  src/Game/SettingsTab.cs SettingsTab: changed 20-376
Relations:
  -> calls ping-service [ping-settings.calls.ping-service]: Clear my pings; display toggles re-applied.
  -> configures map-layer [ping-settings.configures.map-layer]: Which ping types the layer and the cockpit show.
  -> extends game-virtual-mfd [ping-settings.extends.game-virtual-mfd]: A settings screen on the map's side panels, like the WP tab.
  -> writes wingman-store [ping-settings.writes.wingman-store]: Accepts and declines friend requests, sets colours.
  <- calls plugin [plugin.calls.ping-settings]: EarlyDriver: installs the tab late if needed, keeps its text current.

## What
- **Phase 1 (built):** toggles for player pings, mission targets, accepted requests and objectives (the last three need a server with NO-Pings, phase 4), a "Clear my pings" row, the current bindings, own ping count and the number of modded teammates. Stored in the BepInEx config (`Display.*`).
- **Phase 2 (planned):** the friends list, open requests, each friend's colour.

## How
On the first free left button (index 3 to 5; the dump shows PALA, MAP, HUD and three free ones). A copy of the HUD tab's screen, cloned under an inactive holder so none of its scripts wake up (`HUDOptions` is a scene singleton), stripped of the game's scripts and rows, then put into `leftScreens`, with the button enabled again. The tab button's label and highlight sit on the button, not in the screen, so they are taken from the new button (or copied from the HUD button). Rows are the mod's own, in the game's font and the HUD toggles' on/off colours. Installed by a postfix on `VirtualMFD.Start`, or later when the map is first opened.

## Why
Gerry (2026-12-19): server pings from Claude must be switchable on the client, and the settings belong on the NO map. `rightButtons[5]` stays free for the WP tab.

The "Clear my pings" button plays the game's deselect-all sound when it removed something.

The bindings show as lists ("Alt+Select or Alt+Mouse0 (map)"), map-only ones marked.
