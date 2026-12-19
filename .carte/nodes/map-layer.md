---
kind: component
title: Map layer
summary: "Planned: draws pings, waypoints and the measuring line on the in-game map and picks what is under the cursor."
tags: [planned, client]
updated: 2026-12-19T21:20:07Z
author: claude
---

## What (planned, phases 1-3)
Child objects of `DynamicMap.iconLayer`, placed at `(x, z) * mapDisplayFactor`. The measuring line clones the game's `mapWaypointVector`.

## How
- The cursor ground position comes from `DynamicMap.TryGetCursorCoordinates`.
- The unit under the cursor comes from the same nearest-icon search the game's `SelectFromMap` uses.
- The result goes through [PingRules](../nodes/ping-rules.md).

## Why
Gerry: map interface only. The layer must not replace the game's `MapControls`, which changed in 0.35.
