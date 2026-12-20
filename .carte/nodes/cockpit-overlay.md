---
kind: component
title: Cockpit overlay
summary: Shows the active pings in the 3D view on an own screen-space canvas, pinned to the screen edge with an arrow when off screen.
anchors:
  - path: src/Game/CockpitOverlay.cs
    symbol: CockpitOverlay
    lines: [18, 161]
    hash: sha256:cbe0bbb4d75ebc16
    quote: internal static class CockpitOverlay
tags: [client]
updated: 2026-12-20T01:31:38Z
author: claude
---

## What (phase 1, built)
While the map is not maximized: `mainCamera.WorldToScreenPoint(position.ToLocalPosition())`, then [ScreenEdge](../nodes/ping-look.md) pins points off screen or behind the camera to the edge and turns an arrow toward them.
- Each marker shows the sender and the horizontal distance from the own aircraft (else the camera), as [Distance.Label](../nodes/distance.md).
- Ground pings sit just above the terrain, targets at their known 3D position ([PingPositions](../nodes/ping-positions.md)).
- Canvas sorting order -10: above the world, below the game's own HUD texts and menus.

## Why
The game has two HUD modes (legacy canvas and physical 3D). The physical one is GPU-instanced and cannot be extended, so an own overlay covers both.

**0.3.0:** pings only, with the game's distance reading (one unit, no "km / nm"). Waypoints go to the game's objective markers ([WaypointHud](../nodes/waypoint-hud.md)); only when those do not run does this overlay draw the current waypoints, as "WP1 - 2.1nm".
