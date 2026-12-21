---
kind: class
title: PingPositions
summary: "Where a ping is now: targets at the side's known position of the unit, ground pings at terrain height in 3D."
anchors:
  - path: src/Game/PingPositions.cs
    symbol: PingPositions
    lines: [15, 133]
    hash: sha256:211385568ec639b6
    quote: internal static class PingPositions
tags: [client]
updated: 2026-12-21T00:54:45Z
author: claude
---

## What
- Targets: the unit by PersistentID (`UnitRegistry.TryGetUnit`), then `FactionHQ.TryGetKnownPosition`, the same for every teammate; until found, the position sent. A destroyed unit removes the designation.
- Ground pings in 3D: `PathfindingAgent.RaycastTerrain`, the game's own ray onto `PhysicsLayers.StaticsMask`; without a hit after 5 tries, sea level.

**0.3.0:** a follow waypoint moves with its aircraft like a target designation; a waypoint with a height sits at that height in the world (GRD on the ground).

## 0.7.0 (phase 9)
Only target designations track a unit; `World` reads a waypoint's height each call, so a changed height shows at once.

## 0.8.0
`UnitOf(ping)`: a unit ping's unit, looked up at most once a second until found.
