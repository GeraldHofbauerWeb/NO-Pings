---
kind: class
title: PingPositions
summary: "Where a ping is now: targets at the side's known position of the unit, ground pings at terrain height in 3D."
anchors:
  - path: src/Game/PingPositions.cs
    symbol: PingPositions
    lines: [15, 112]
    hash: sha256:59366ee396a371fb
    quote: internal static class PingPositions
tags: [client]
updated: 2026-12-20T01:32:12Z
author: claude
---

## What
- Targets: the unit by PersistentID (`UnitRegistry.TryGetUnit`), then `FactionHQ.TryGetKnownPosition`, the same for every teammate; until found, the position sent. A destroyed unit removes the designation.
- Ground pings in 3D: `PathfindingAgent.RaycastTerrain`, the game's own ray onto `PhysicsLayers.StaticsMask`; without a hit after 5 tries, sea level.

**0.3.0:** a follow waypoint moves with its aircraft like a target designation; a waypoint with a height sits at that height in the world (GRD on the ground).
