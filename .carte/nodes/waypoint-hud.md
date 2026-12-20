---
kind: component
title: WaypointHud
summary: Shows each route's current waypoint (and wingmen's follow waypoints) through the game's own objective markers on the HUD, labelled "WP1 - 2.1nm".
anchors:
  - path: src/Game/WaypointHud.cs
    symbol: WaypointHud
    lines: [21, 188]
    hash: sha256:d460407096a89238
    quote: internal static class WaypointHud
tags: [client]
updated: 2026-12-20T01:53:10Z
author: claude
---

## What (0.3.0, verified in the 0.35 IL)
- **Lists:** postfixes on `ObjectiveOverlayManager.GetAllPositions()` (classic HUD) and `PhysicalObjectiveOverlay.GetAllPositions(Aircraft)` (physical HUD) append `MissionPosition.ResultForPosition(waypoint, aircraft, null)` per target. Both lists are cleared by the game on every call, so nothing piles up.
- **Text:** the game writes "Waypoint" + `UnitConverter.DistanceReading` for a result without an objective. A postfix on `ObjectiveOverlay.UpdateOverlay` and a prefix on `PhysicalObjectiveOverlayItem.UpdateText` rename the mod's results (matched by position this frame) to "WP1 - 2.1nm"; the physical item's 100 m bucket is reset when it changes back to an objective.
- **Fallback:** when neither list was asked for within a second (no `MissionManager.Runner`, no aircraft), [CockpitOverlay](../nodes/cockpit-overlay.md) draws the current waypoints itself.
- The game draws the marker, the off-screen pointer and the size indicator as for any objective.

## Missions with their own waypoints
Only the HUD's local result lists grow; the mission's objectives, their order and completion are untouched. With the HUD limited to one objective, the mod's current waypoints come on top of it.

The text patches log once and leave the game's text when anything fails.
