---
kind: class
title: PingLock, HudSizes, PingRows, MapPickRules
summary: "Core rules of 0.10.0: lock wins, the targetInfo-like label, the HUD size rules, the PNG row tint and sharing line, two-line labels, the map pick."
anchors:
  - path: src/Core/LockLook.cs
    symbol: PingLock
    lines: [12, 34]
    hash: sha256:985baf4ab61a9328
    quote: public static class PingLock
  - path: src/Core/LockLook.cs
    symbol: HudSizes
    lines: [44, 61]
    hash: sha256:d96264d19967f805
    quote: public static class HudSizes
  - path: src/Core/LockLook.cs
    symbol: MapPickRules
    lines: [107, 110]
    hash: sha256:2e47b34190d735e4
    quote: public static class MapPickRules
tags: [core, phase-12]
updated: 2026-12-21T01:33:08Z
author: claude
---

## What (0.10.0)
- `PingLock.ShowsPingLook(pinged, known, locked)`, `LabelText(player, code, range)` ("code\n\n\nrange" with a player's name line), `HudLabelInSenderColour` false.
- `HudSizes.TextSize(physical, hud, hmd)` (legacy hmdTextSize, physical hudTextSize), `IconFactor` (hmdIconSize / 30, or Clamp(unitIconScaling, 75, 150) / 100).
- `PingRows.IconTint`, `ShareLine` ("Pings: wingmen (2)"), `TwoLines` (break at the middle space).
- `MapPickRules.Pickable(active, image, disabled)`: no raycast condition (locked and highlighted icons count).
