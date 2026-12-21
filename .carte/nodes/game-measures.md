---
kind: class
title: RowTextSize, BoxInsets, RowInset, GameDistance, OutdatedAirIcon
summary: "Core rules of 0.11.1: the TGT rows' shown text size, the filter box insets, the row's right inset, the game's 3D distance, the outdated air '?' icon."
anchors:
  - path: src/Core/GameMeasures.cs
    symbol: RowTextSize
    lines: [14, 61]
    hash: sha256:d61cc795533b2a69
    quote: public static class RowTextSize
  - path: src/Core/GameMeasures.cs
    symbol: GameDistance
    lines: [124, 144]
    hash: sha256:cbdad7e1e889ff89
    quote: public static class GameDistance
  - path: src/Core/GameMeasures.cs
    symbol: OutdatedAirIcon
    lines: [151, 154]
    hash: sha256:b663134adfcf8315
    quote: public static class OutdatedAirIcon
tags: [core, phase-15]
updated: 2026-12-21T17:28:15Z
author: claude
---

## What (0.11.1, Seb 2026-12-21)
- `RowTextSize.Pick(drawn, laidOut, stored, rowHeight, perPoint, out source)`: drawn TGT row > template laid out with a sample > stored, capped to the row height; `Drawn` = the largest shown.
- `BoxInsets.Of(bottom, top, controls)`: top to the topmost control, bottom from the lowest. `RowInset.Right(rowRight, textRight)` 0 to 30.
- `GameDistance.Metres` (3D like FastMath.Distance), `Target(known, own)`, `Reading(aircraft?, target, format)` ("" without an aircraft).
- `OutdatedAirIcon.Shows(outdated, air, minimized, locked)`.

## 0.14.2-0.14.4
`RowTextSize.AtScale` (0.14.2) and `RowEdges` (the right inset with the TGT text's TMP margin, 0.14.3), both by the coordinator.
