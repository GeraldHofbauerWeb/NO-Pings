---
kind: class
title: PingBoxes
summary: "Copies of the game's map lock box (DynamicMap.targetMarker) for unit pings: square and infoName/infoRange, in a container in infoLayer."
anchors:
  - path: src/Game/PingBoxes.cs
    symbol: PingBoxes
    lines: [22, 211]
    hash: sha256:35c60a8256168fa9
    quote: internal static class PingBoxes
tags: [client, phase-16]
updated: 2026-12-21T15:26:30Z
author: claude
---

## What (0.12.0, Seb 2026-12-21)
- `Ready(map)` makes the container in `DynamicMap.infoLayer`; `Make` clones the prefab (game script stripped), keeps the square (`markerImg`, sprite `GameAssets.targetUnitSprite`, never the friendly X) and the `infoName`/`infoRange` texts, others off; logs the sizes once.
- `Place(box, icon, at, map, maximized)` like `TargetMarker.Update`; `LockBox(icon)` (`UnitMapIcon.targetMarker`); `LockBoxes(map)` from `DynamicMap.mapMarkers`; `ShowTargetInfo` (`MapOptions.showTargetInfo`).

## 0.13.0 (phase 17)
`Box.Top`: a copy of the name text one line higher (`LineHeight`: the font's line height at the text's size and spacing).

## 0.14.0
`LockBoxState(box)`: the game box's texts shown (`infoName` on) and masked (`infoRange` off).

## 0.14.1 (phase 19)
`MakeTexts(map, name, kind)`: the lock box copy without its square and top line, for ground pings and waypoints; `Box.Kind`.
