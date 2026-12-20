---
kind: class
title: WingmanUnits
summary: The aircraft of the wingmen on this server and the wingman colour; a change repaints map icons and HUD markers.
anchors:
  - path: src/Game/WingmanUnits.cs
    symbol: WingmanUnits
    lines: [13, 88]
    hash: sha256:a144c3444f577fd4
    quote: internal static class WingmanUnits
tags: [client]
updated: 2026-12-20T22:02:49Z
author: claude
---

## What (0.5.0)
Every wingman in `Wingmen.Online()`, ticked or not, through `UnitRegistry.playerLookupSteamId` and `Player.Aircraft`, checked twice a second. The colour is `Display.WingmanColour` (`#00FFFF`, `Core.WingmanColour`) until phase 5 makes it a slot. Aircraft that come or go are repainted on the map (`StaleColours.RepaintUnits`) and the legacy HUD (`WingmanHud.Repaint`).
