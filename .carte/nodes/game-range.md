---
kind: class
title: GameRange
summary: "Every range NO-Pings shows, the game's way: UnitConverter.DistanceReading(FastMath.Distance(CombatHUD.aircraft, PingPositions.RangePoint(p)))."
anchors:
  - path: src/Game/GameRange.cs
    symbol: GameRange
    lines: [12, 58]
    hash: sha256:6cbc4fbfe28793ba
    quote: internal static class GameRange
tags: [client, phase-15]
updated: 2026-12-21T04:32:22Z
author: claude
---

## What (0.11.1, Seb 2026-12-21)
- `TryAircraft`, `Metres(p)` (null without an own aircraft), `Text(p)` ("" then).
- Used by the PNG and WP lists (`rangeOf`), the cockpit labels (both HUDs, arrows, overlay waypoints) and the map labels.

## 0.13.0 (phase 17)
`Accurate(p)`: the viewer side's `IsTargetPositionAccurate(unit, 20)` for a unit ping (buildings, scenery, containers, own-side and sideless units count as accurate); `ListText(p)` gives "-" while outdated.
