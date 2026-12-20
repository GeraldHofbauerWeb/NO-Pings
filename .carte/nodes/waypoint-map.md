---
kind: component
title: WaypointMap
summary: "Draws the waypoints on the maximized map with the game's own pieces: copies of the objective marker (waypoint sprite) and the move-order line placed by MapWaypoint."
anchors:
  - path: src/Game/WaypointMap.cs
    symbol: WaypointMap
    lines: [27, 333]
    hash: sha256:db5075a13f215633
    quote: internal static class WaypointMap
tags: [client]
updated: 2026-12-20T02:17:59Z
author: claude
---

## What (0.3.0, verified in the 0.35 IL)
- **Marker:** a copy of `ObjectiveMarkerManager.markerPrefab` (private field `DynamicMap.objectiveMarkerManager`) with its `waypointObjective` sprite and `objName` label ("WP1 30k ft", "WP2 Seb 20k ft", "Follow Seb"). Fallback `DynamicMap.mapWaypoint`, then a drawn ring.
- **Route line:** a copy of `DynamicMap.mapWaypointVector`, placed each frame by the game's own `MapWaypoint.PlaceMarker` (position, angle and length toward the previous waypoint, zoom compensation `1 / mapImage.localScale.x`).
- **Look:** own route in the ping blue, a wingman's in his colour; the current waypoint 1.35x and bold; done ones in `ObjectiveMarker.Mask`'s look (half colour, half alpha); hidden ones not drawn.

## Why this way
Gerry and Seb (2026-12-20): reuse the vanilla waypoint system, client-side only. The copies are made under an inactive holder and lose every game script; nothing goes into `DynamicMap.waypoints` (the unit move orders) or the objective marker manager's list, so mission objectives, move orders and server state stay untouched. `ObjectiveMarker.SetObjective/UpdateMarker` would dereference `Objective.SavedObjective` without a check, so the copies are never handed to the manager.

**0.3.4:** the route lines follow the WP tab's "Route lines" switch; the markers always show.
