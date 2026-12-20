---
kind: component
title: WingmanTips
summary: "A wingman's map info by the game's own tooltip mode: the game's tooltip all the time for INFO and AMMO, his name only for ORDERS, nothing extra for HIDE."
anchors:
  - path: src/Game/WingmanTips.cs
    symbol: WingmanTips
    lines: [27, 208]
    hash: sha256:5c1d2f5fe21bb302
    quote: internal static class WingmanTips
tags: [client]
updated: 2026-12-20T22:02:49Z
author: claude
---

## What (0.3.7, verified in the 0.35 IL)
- The game shows one tooltip for the hovered icon (`DynamicMap.toolTip`, `ShowTooltip`); `Refresh` places it at the icon and fills it by `MapOptions.tooltipType` (None, Info, Ammo, Order); for aircraft `RefreshAirUnitTooltip` writes speed, altitude, heading or the weapons and draws the line to the locked target (`WeaponManager.GetTargetList`) and range circles. `OnEnable` subscribes to `DynamicMap.onMapChanged`, so a tooltip keeps itself current.
- Per wingman (online, flying, his icon on the map): a copy of the game's tooltip next to it, inactive until `ShowTooltip(icon)`; no raycasts. Hidden while the game's own tooltip shows the same icon, on the minimap and with the switch off. Checked every 0.25 s.
- Aircraft only: the order mode asks the server for a ground unit's command (`UnitCommand.CmdTryGetCommand`); the air tooltip sends nothing.

## Why
Seb (2026-12-20): the green buddy aircraft's hover info permanently, following the selected mode.

**0.5.0 (phase 6):** no switch of the mod's (the MAP-tab row and `Map.WingmanInfo` are gone). `Core.WingmanInfo.DisplayFor(MapOptions.tooltipType)`: HIDE nothing, INFO and AMMO the copies as before, ORDERS the name only: the copy's `icon` stays null so the game's `Refresh` returns at once (it never reaches `RefreshOrderFromServer`), the mod clears it with `ResetAll`, writes the player's name into `infoText` in the icon's colour and places it every frame like `Refresh` (icon position, scale 1 / mapImage.localScale).
