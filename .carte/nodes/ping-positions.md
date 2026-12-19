---
kind: class
title: PingPositions
summary: "Where a ping is now: targets at the side's known position of the unit, ground pings at terrain height in 3D."
anchors:
  - path: src/Game/PingPositions.cs
    symbol: PingPositions
    lines: [15, 107]
    hash: sha256:869d082a2f9800f2
    quote: internal static class PingPositions
tags: [client]
updated: 2026-12-19T22:26:13Z
author: claude
---

## What
- Targets: the unit by PersistentID (`UnitRegistry.TryGetUnit`), then `FactionHQ.TryGetKnownPosition`, the same for every teammate; until found, the position sent. A destroyed unit removes the designation.
- Ground pings in 3D: `PathfindingAgent.RaycastTerrain`, the game's own ray onto `PhysicsLayers.StaticsMask`; without a hit after 5 tries, sea level.
