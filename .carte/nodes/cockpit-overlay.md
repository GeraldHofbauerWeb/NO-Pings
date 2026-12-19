---
kind: component
title: Cockpit overlay
summary: Shows the active pings in the 3D view on an own screen-space canvas, pinned to the screen edge with an arrow when off screen.
anchors:
  - path: src/Game/CockpitOverlay.cs
    symbol: CockpitOverlay
    lines: [15, 149]
    hash: sha256:9f5f57831d905e06
    quote: internal static class CockpitOverlay
tags: [client]
updated: 2026-12-19T22:26:13Z
author: claude
---

## What (phase 1, built)
While the map is not maximized: `mainCamera.WorldToScreenPoint(position.ToLocalPosition())`, then [ScreenEdge](../nodes/ping-look.md) pins points off screen or behind the camera to the edge and turns an arrow toward them.
- Each marker shows the sender and the horizontal distance from the own aircraft (else the camera), as [Distance.Label](../nodes/distance.md).
- Ground pings sit just above the terrain, targets at their known 3D position ([PingPositions](../nodes/ping-positions.md)).
- Canvas sorting order -10: above the world, below the game's own HUD texts and menus.

## Why
The game has two HUD modes (legacy canvas and physical 3D). The physical one is GPU-instanced and cannot be extended, so an own overlay covers both.
