---
kind: class
title: PingBoxes
summary: "Copies of the game's map lock box (DynamicMap.targetMarker) for unit pings: square and infoName/infoRange, in a container in infoLayer."
anchors:
  - path: src/Game/PingBoxes.cs
    symbol: PingBoxes
    lines: [22, 182]
    hash: sha256:5bd6396491326e21
    quote: internal static class PingBoxes
tags: [client, phase-16]
updated: 2026-12-21T04:32:21Z
author: claude
---

## What (0.12.0, Seb 2026-12-21)
- `Ready(map)` makes the container in `DynamicMap.infoLayer`; `Make` clones the prefab (game script stripped), keeps the square (`markerImg`, sprite `GameAssets.targetUnitSprite`, never the friendly X) and the `infoName`/`infoRange` texts, others off; logs the sizes once.
- `Place(box, icon, at, map, maximized)` like `TargetMarker.Update`; `LockBox(icon)` (`UnitMapIcon.targetMarker`); `LockBoxes(map)` from `DynamicMap.mapMarkers`; `ShowTargetInfo` (`MapOptions.showTargetInfo`).

## 0.13.0 (phase 17)
`Box.Top`: a copy of the name text one line higher (`LineHeight`: the font's line height at the text's size and spacing).
