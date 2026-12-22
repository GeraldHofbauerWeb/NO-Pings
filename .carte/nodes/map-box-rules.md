---
kind: class
title: MapBoxRules
summary: "Core rules of 0.12.0: the game's lock-box rules for ping boxes (scale, lock wins, texts, RNG text, the 80-unit masking)."
anchors:
  - path: src/Core/MapBoxes.cs
    symbol: MapBoxRules
    lines: [44, 116]
    hash: sha256:b7fa29ab17333cc9
    quote: public static class MapBoxRules
tags: [core, phase-16]
updated: 2026-12-22T15:31:51Z
author: claude
---

## What (0.12.0, Seb 2026-12-21)
- `Scale(maximized, mapImageScale)`: 1 or 0.5 over the map image's scale (TargetMarker.Update).
- `Shows(lockBox)`, `ShowsTexts(showTargetInfo, maximized)`, `Alpha(masked)` (0.5 masked).
- `NameText(code)`, `RangeText(reading)` ("RNG " + reading, "" without).
- `Masked(pings, locks, 80)`: a mark within 80 units of a newer ping's mark or any game lock box.

## 0.14.1 (phase 19)
`MapTextKind` and `MapTextSpec`: which lock-box texts a unit box, a ground ping and a waypoint show; the fallback; the waypoint map label (title, " (done)", bold when current).

## 0.15.0 (phase 24)
Phase 24: `Masked` with ranks (commander above player, the newest within a rank, any lock box).
