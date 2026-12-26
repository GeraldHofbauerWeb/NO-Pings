---
kind: component
title: WaypointHud
summary: Shows each route's current waypoint (and wingmen's follow waypoints) through the game's own objective markers on the HUD, labelled "WP1 - 2.1nm".
anchors:
  - path: src/Game/WaypointHud.cs
    symbol: WaypointHud
    lines: [20, 211]
    hash: sha256:e5dfcf4e814dfc27
    quote: internal static class WaypointHud
tags: [client]
updated: 2026-12-21T00:32:53Z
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

**0.3.6:** the game's markers for the mod's waypoints take the player's colour (`ObjectiveOverlay.SetColor` on the classic HUD, the text colour on the physical one) and get the game's colour back when they show an objective again.

## 0.7.0 (phase 9)
The wingmen's follow markers are gone: the HUD shows each route's current waypoint only.

## 0.18.1
Physical HUD: `PhysicalMeshes` (postfix on `PhysicalObjectiveOverlayItem.UpdateOverlay`) paints `objectiveDot`, `objectivePointer` and `sizeIndicator` through `HUDMeshRendererHelper` in the player's colour, keeps the alpha (the game sets the size indicator's every frame), also `_GlowColor` where the material has one, and gives the game's colour back for an objective.
