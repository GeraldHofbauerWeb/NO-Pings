---
kind: component
title: Ping settings
summary: "The \"PNG\" tab on the map's left side panel: which ping types show, clear my pings, the bindings, status; friends follow in phase 2."
anchors:
  - path: src/Game/SettingsTab.cs
    symbol: SettingsTab
    lines: [20, 376]
    hash: sha256:de1ba3efd611515f
    quote: internal static class SettingsTab
tags: [client]
updated: 2026-12-19T22:26:13Z
author: claude
---

## What
- **Phase 1 (built):** toggles for player pings, mission targets, accepted requests and objectives (the last three need a server with NO-Pings, phase 4), a "Clear my pings" row, the current bindings, own ping count and the number of modded teammates. Stored in the BepInEx config (`Display.*`).
- **Phase 2 (planned):** the friends list, open requests, each friend's colour.

## How
On the first free left button (index 3 to 5; the dump shows PALA, MAP, HUD and three free ones). A copy of the HUD tab's screen, cloned under an inactive holder so none of its scripts wake up (`HUDOptions` is a scene singleton), stripped of the game's scripts and rows, then put into `leftScreens`, with the button enabled again. The tab button's label and highlight sit on the button, not in the screen, so they are taken from the new button (or copied from the HUD button). Rows are the mod's own, in the game's font and the HUD toggles' on/off colours. Installed by a postfix on `VirtualMFD.Start`, or later when the map is first opened.

## Why
Gerry (2026-12-19): server pings from Claude must be switchable on the client, and the settings belong on the NO map. `rightButtons[5]` stays free for the WP tab.
