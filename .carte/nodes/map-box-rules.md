---
kind: class
title: MapBoxRules
summary: "Core rules of 0.12.0: the game's lock-box rules for ping boxes (scale, lock wins, texts, RNG text, the 80-unit masking)."
anchors:
  - path: src/Core/MapBoxes.cs
    symbol: MapBoxRules
    lines: [43, 107]
    hash: sha256:89e7d71236837807
    quote: public static class MapBoxRules
tags: [core, phase-16]
updated: 2026-12-21T15:26:30Z
author: claude
---

## What (0.12.0, Seb 2026-12-21)
- `Scale(maximized, mapImageScale)`: 1 or 0.5 over the map image's scale (TargetMarker.Update).
- `Shows(lockBox)`, `ShowsTexts(showTargetInfo, maximized)`, `Alpha(masked)` (0.5 masked).
- `NameText(code)`, `RangeText(reading)` ("RNG " + reading, "" without).
- `Masked(pings, locks, 80)`: a mark within 80 units of a newer ping's mark or any game lock box.

## 0.14.1 (phase 19)
`MapTextKind` and `MapTextSpec`: which lock-box texts a unit box, a ground ping and a waypoint show; the fallback; the waypoint map label (title, " (done)", bold when current).
