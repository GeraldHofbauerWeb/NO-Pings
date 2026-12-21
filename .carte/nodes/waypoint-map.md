---
kind: component
title: WaypointMap
summary: "Draws the waypoints on the maximized map with the game's own pieces: copies of the objective marker (waypoint sprite) and the move-order line placed by MapWaypoint."
anchors:
  - path: src/Game/WaypointMap.cs
    symbol: WaypointMap
    lines: [30, 378]
    hash: sha256:f4653f63469256a6
    quote: internal static class WaypointMap
tags: [client]
updated: 2026-12-21T15:26:30Z
author: claude
---

## What (0.3.0, verified in the 0.35 IL)
- **Marker:** a copy of `ObjectiveMarkerManager.markerPrefab` (private field `DynamicMap.objectiveMarkerManager`) with its `waypointObjective` sprite and `objName` label ("WP1 30k ft", "WP2 Seb 20k ft", "Follow Seb"). Fallback `DynamicMap.mapWaypoint`, then a drawn ring.
- **Route line:** a copy of `DynamicMap.mapWaypointVector`, placed each frame by the game's own `MapWaypoint.PlaceMarker` (position, angle and length toward the previous waypoint, zoom compensation `1 / mapImage.localScale.x`).
- **Look:** own route in the ping blue, a wingman's in his colour; the current waypoint 1.35x and bold; done ones in `ObjectiveMarker.Mask`'s look (half colour, half alpha); hidden ones not drawn.

## Why this way
Gerry and Seb (2026-12-20): reuse the vanilla waypoint system, client-side only. The copies are made under an inactive holder and lose every game script; nothing goes into `DynamicMap.waypoints` (the unit move orders) or the objective marker manager's list, so mission objectives, move orders and server state stay untouched. `ObjectiveMarker.SetObjective/UpdateMarker` would dereference `Objective.SavedObjective` without a check, so the copies are never handed to the manager.

**0.3.4:** the route lines follow the WP tab's "Route lines" switch; the markers always show.

**0.3.6:** on the minimap too (no labels there); markers upright, the line's angle set in the map's own frame because `PlaceMarker` sets a world angle; each route in its player's colour, the own one too.

**0.3.8:** `LabelTemplate` exposes the objective marker's label for the ping labels.

## 0.14.0
The route lines are drawn in placement order (creation time), as `RouteState.Ordered`.

## 0.14.1 (phase 19)
The label is a lock-box name copy (`PingBoxes.MakeTexts`, waypoint kind) placed like the lock box: the title only, " (done)", bold when current; the old objective-name label as the fallback.
