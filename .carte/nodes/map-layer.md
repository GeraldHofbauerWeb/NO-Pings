---
kind: component
title: Map layer
summary: "Draws the active pings on the maximized map: markers under DynamicMap.iconLayer with the sender's name, a pulse and a fade."
anchors:
  - path: src/Game/MapLayer.cs
    symbol: MapLayer
    lines: [27, 245]
    hash: sha256:ec16640e4c7e7759
    quote: internal static class MapLayer
tags: [client]
updated: 2026-12-20T03:39:55Z
author: claude
---

## What (phase 1, built)
One container under `DynamicMap.iconLayer` with a marker per ping, placed like the game places unit icons (`UnitMapIcon.UpdateIcon`: `(x, z, 0) * mapDisplayFactor`).
- Size is compensated each frame by the icon layer's scale, so markers stay the same on screen at every zoom.
- Ground pings: a ring in the friendly map blue `#2AA3FF`; target designations: a diamond in `#FFEE2F`.
- A label with the sender's name ("You" for own pings), a pulse when new, a fade with age ([PingLook](../nodes/ping-look.md)).
- Targets follow the unit's known position ([PingPositions](../nodes/ping-positions.md)).
- Kept drawn above unit icons (moved to the last sibling twice a second).

## Why
`DynamicMap.ClearMap` only removes MapIcons (0.35 IL), so the container survives a side change; a new map is noticed each frame and the container rebuilt. The game's `MapControls` stays untouched (it changed in 0.35). The measuring line (phase 3) will live here too.

**0.3.0:** pings only; waypoints are drawn by [WaypointMap](../nodes/waypoint-map.md).

**0.3.6:** on the minimap too: in the same icon layer (the game moves the map into the HUD's anchor and turns it heading-up), upright, sized relative to the maximized map by the map's scale without the zoom (`MapBase`: iconLayer's lossy scale / mapImage.localScale), 0.6 until the maximized map was measured; no labels there. Colour = the sender's player colour; markers are rebuilt when a colour changes.

**0.3.8:** labels are a copy of the waypoint labels' UI Text (the objective marker's `objName`, `WaypointMap.LabelTemplate`) at their size on screen (scale `MapBase / size`), in the owner's colour with a dark outline; the lifetime fade dims ring and dot only. Until the template is known, the mod's bold text; markers are rebuilt once it is.

**0.4.0:** server pings with their label in the server colour; lifetimes per ping.
