---
kind: component
title: WingmanTips
summary: "Shows each online wingman's map info all the time: one copy of the game's hover tooltip (MapToolTip) per wingman, following the MAP tab's mode."
anchors:
  - path: src/Game/WingmanTips.cs
    symbol: WingmanTips
    lines: [23, 160]
    hash: sha256:c912e2d02eb44f2d
    quote: internal static class WingmanTips
tags: [client]
updated: 2026-12-20T02:51:22Z
author: claude
---

## What (0.3.7, verified in the 0.35 IL)
- The game shows one tooltip for the hovered icon (`DynamicMap.toolTip`, `ShowTooltip`); `Refresh` places it at the icon and fills it by `MapOptions.tooltipType` (None, Info, Ammo, Order); for aircraft `RefreshAirUnitTooltip` writes speed, altitude, heading or the weapons and draws the line to the locked target (`WeaponManager.GetTargetList`) and range circles. `OnEnable` subscribes to `DynamicMap.onMapChanged`, so a tooltip keeps itself current.
- Per wingman (online, flying, his icon on the map): a copy of the game's tooltip next to it, inactive until `ShowTooltip(icon)`; no raycasts. Hidden while the game's own tooltip shows the same icon, on the minimap and with the switch off. Checked every 0.25 s.
- Aircraft only: the order mode asks the server for a ground unit's command (`UnitCommand.CmdTryGetCommand`); the air tooltip sends nothing.

## Why
Seb (2026-12-20): the green buddy aircraft's hover info permanently, following the selected mode.
