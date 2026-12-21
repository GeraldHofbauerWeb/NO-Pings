---
kind: class
title: PingBoxes
summary: "Copies of the game's map lock box (DynamicMap.targetMarker) for unit pings: square and infoName/infoRange, in a container in infoLayer."
anchors:
  - path: src/Game/PingBoxes.cs
    symbol: PingBoxes
    lines: [22, 164]
    hash: sha256:6df99f9d8b762b7e
    quote: internal static class PingBoxes
tags: [client, phase-16]
updated: 2026-12-21T03:43:33Z
author: claude
---

## What (0.12.0, Seb 2026-12-21)
- `Ready(map)` makes the container in `DynamicMap.infoLayer`; `Make` clones the prefab (game script stripped), keeps the square (`markerImg`, sprite `GameAssets.targetUnitSprite`, never the friendly X) and the `infoName`/`infoRange` texts, others off; logs the sizes once.
- `Place(box, icon, at, map, maximized)` like `TargetMarker.Update`; `LockBox(icon)` (`UnitMapIcon.targetMarker`); `LockBoxes(map)` from `DynamicMap.mapMarkers`; `ShowTargetInfo` (`MapOptions.showTargetInfo`).
