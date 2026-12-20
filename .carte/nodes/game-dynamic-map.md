---
kind: external
title: DynamicMap (game)
summary: "The game's in-game map: icons, layers, cursor coordinates."
tags: [game]
updated: 2026-12-20T01:31:38Z
author: claude
---

Nuclear Option's map singleton: `iconLayer`, `mapDisplayFactor`, `TryGetCursorCoordinates`, `mapIcons`, the waypoint prefabs.

`mapWaypoint`/`mapWaypointVector` are the move-order marker and line (`MapControls` instantiates them on a right click with friendly units selected, into `waypoints`); the private `objectiveMarkerManager` draws the mission's objectives.
