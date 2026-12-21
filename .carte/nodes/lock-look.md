---
kind: class
title: PingLock, HudSizes, PingRows, MapPickRules
summary: "Core rules of 0.10.0: lock wins, the targetInfo-like label, the HUD size rules, the PNG row tint and sharing line, two-line labels, the map pick."
anchors:
  - path: src/Core/LockLook.cs
    symbol: PingLock
    lines: [13, 35]
    hash: sha256:f2d610bbbb18bbd3
    quote: public static class PingLock
  - path: src/Core/LockLook.cs
    symbol: HudSizes
    lines: [45, 70]
    hash: sha256:e84ec06dd3af1cab
    quote: public static class HudSizes
  - path: src/Core/LockLook.cs
    symbol: MapPickRules
    lines: [116, 146]
    hash: sha256:f4daac5609c2a56f
    quote: public static class MapPickRules
tags: [core, phase-12]
updated: 2026-12-21T17:28:15Z
author: claude
---

## What (0.10.0)
- `PingLock.ShowsPingLook(pinged, known, locked)`, `LabelText(player, code, range)` ("code\n\n\nrange" with a player's name line), `HudLabelInSenderColour` false.
- `HudSizes.TextSize(physical, hud, hmd)` (legacy hmdTextSize, physical hudTextSize), `IconFactor` (hmdIconSize / 30, or Clamp(unitIconScaling, 75, 150) / 100).
- `PingRows.IconTint`, `ShareLine` ("Pings: wingmen (2)"), `TwoLines` (break at the middle space).
- `MapPickRules.Pickable(active, image, disabled)`: no raycast condition (locked and highlighted icons count).

## 0.11.0
`HudSizes.LabelSize(game, physical, hud, hmd)`: the game text's size, else the setting floored like RefreshSettings. `PingLock.HudLabelInSenderColour` false now means the ping colour.

## 0.14.2-0.14.4
`MapPickRules.Choose(candidates, radiusSquared)` (0.14.4, the coordinator).
