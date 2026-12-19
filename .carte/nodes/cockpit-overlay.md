---
kind: component
title: Cockpit overlay
summary: "Planned: shows pings and waypoints in the cockpit view."
tags: [planned, client]
updated: 2026-12-19T21:20:07Z
author: claude
---

## What (planned, phase 1)
A screen-space overlay. It places markers with `mainCamera.WorldToScreenPoint` and pins them to the edge when off screen. `CombatHUD.HighlightMarker` can flash a designated enemy.

## Why
The game has two HUD modes (legacy canvas and physical 3D). The physical one is GPU-instanced and cannot be extended, so an own overlay covers both. Gerry: pings show in-game and on the map.
