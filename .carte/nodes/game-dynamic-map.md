---
kind: external
title: DynamicMap (game)
summary: "The game's in-game map: icons, layers, cursor coordinates."
tags: [game]
updated: 2026-12-21T02:16:16Z
author: claude
---

Nuclear Option's map singleton: `iconLayer`, `mapDisplayFactor`, `TryGetCursorCoordinates`, `mapIcons`, the waypoint prefabs.

`mapWaypoint`/`mapWaypointVector` are the move-order marker and line (`MapControls` instantiates them on a right click with friendly units selected, into `waypoints`); the private `objectiveMarkerManager` draws the mission's objectives.

## 0.10.1
`DynamicMap.gridLabels.GetGridPosition(GlobalPosition)`: the grid label "Hc76" (capital per 10 km, "a"-"j" per km, two digits; "" outside), as TargetListSelector_UnitItem.Update writes it; used for the PNG rows.
