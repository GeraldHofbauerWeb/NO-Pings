---
kind: class
title: WaypointList
summary: "Unity-free rows of the WP tab's waypoint list: title (WP1, WP1 Seb, Follow Seb), height, range, own, current, done, hidden."
anchors:
  - path: src/Core/WaypointList.cs
    symbol: WaypointList
    lines: [21, 70]
    hash: sha256:856bfb09008f2d04
    quote: public static class WaypointList
tags: [core]
updated: 2026-12-20T01:31:19Z
author: claude
---

## What
`Rows(listed, route, self, nameOf, viewer, formatDistance, formatHeight, positionOf)`: the own route first, then the follow waypoints, then each wingman's route by name; range horizontal from the viewer to where the waypoint is (a follow waypoint moves with its aircraft). `Title` is also the HUD and map label.
