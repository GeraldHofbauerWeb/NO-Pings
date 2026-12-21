---
kind: class
title: WaypointList
summary: "Unity-free rows of the WP tab's waypoint list: title (WP1, WP1 Seb, Follow Seb), height, range, own, current, done, hidden."
anchors:
  - path: src/Core/WaypointList.cs
    symbol: WaypointList
    lines: [21, 67]
    hash: sha256:617d8ef3dcc1eaa1
    quote: public static class WaypointList
tags: [core]
updated: 2026-12-21T03:39:54Z
author: claude
---

## What
`Rows(listed, route, self, nameOf, viewer, formatDistance, formatHeight, positionOf)`: the own route first, then the follow waypoints, then each wingman's route by name; range horizontal from the viewer to where the waypoint is (a follow waypoint moves with its aircraft). `Title` is also the HUD and map label.

## 0.7.0 (phase 9)
No follow rows: the own route, then each wingman's by name; `Title` is "WP1" or "WP1 Seb".

## 0.11.1
`Rows(..., rangeOf)`: the game's range replaces the horizontal one when given.
