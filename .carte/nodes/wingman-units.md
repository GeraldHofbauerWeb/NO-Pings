---
kind: class
title: WingmanUnits
summary: The aircraft of the wingmen on this server and the wingman colour; a change repaints map icons and HUD markers.
anchors:
  - path: src/Game/WingmanUnits.cs
    symbol: WingmanUnits
    lines: [13, 88]
    hash: sha256:537fd0d7baafb212
    quote: internal static class WingmanUnits
tags: [client]
updated: 2026-12-21T01:10:26Z
author: claude
---

## What (0.5.0)
Every wingman in `Wingmen.Online()`, ticked or not, through `UnitRegistry.playerLookupSteamId` and `Player.Aircraft`, checked twice a second. The colour is `Display.WingmanColour` (`#00FFFF`, `Core.WingmanColour`) until phase 5 makes it a slot. Aircraft that come or go are repainted on the map (`StaleColours.RepaintUnits`) and the legacy HUD (`WingmanHud.Repaint`).

## 0.9.0
The colour is the "NO-Pings Map Icon Wingman" slot of the active theme (`PingColours.Current.WingmanColour`); `Display.WingmanColour` is gone.

## 0.18.0 (phase 29)
Default colour `#00FFFF` (0.18.0 only: `#00B400`).
