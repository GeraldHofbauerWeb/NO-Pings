---
kind: class
title: GameRange
summary: "Every range NO-Pings shows, the game's way: UnitConverter.DistanceReading(FastMath.Distance(CombatHUD.aircraft, PingPositions.RangePoint(p)))."
anchors:
  - path: src/Game/GameRange.cs
    symbol: GameRange
    lines: [12, 38]
    hash: sha256:74dcbbc8b85dbf89
    quote: internal static class GameRange
tags: [client, phase-15]
updated: 2026-12-21T03:39:32Z
author: claude
---

## What (0.11.1, Seb 2026-12-21)
- `TryAircraft`, `Metres(p)` (null without an own aircraft), `Text(p)` ("" then).
- Used by the PNG and WP lists (`rangeOf`), the cockpit labels (both HUDs, arrows, overlay waypoints) and the map labels.
