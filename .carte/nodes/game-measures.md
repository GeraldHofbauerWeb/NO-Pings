---
kind: class
title: RowTextSize, BoxInsets, RowInset, GameDistance, OutdatedAirIcon
summary: "Core rules of 0.11.1: the TGT rows' shown text size, the filter box insets, the row's right inset, the game's 3D distance, the outdated air '?' icon."
anchors:
  - path: src/Core/GameMeasures.cs
    symbol: RowTextSize
    lines: [14, 52]
    hash: sha256:ec53fa2bb38fd5da
    quote: public static class RowTextSize
  - path: src/Core/GameMeasures.cs
    symbol: GameDistance
    lines: [85, 105]
    hash: sha256:cbdad7e1e889ff89
    quote: public static class GameDistance
  - path: src/Core/GameMeasures.cs
    symbol: OutdatedAirIcon
    lines: [112, 115]
    hash: sha256:b663134adfcf8315
    quote: public static class OutdatedAirIcon
tags: [core, phase-15]
updated: 2026-12-21T03:39:32Z
author: claude
---

## What (0.11.1, Seb 2026-12-21)
- `RowTextSize.Pick(drawn, laidOut, stored, rowHeight, perPoint, out source)`: drawn TGT row > template laid out with a sample > stored, capped to the row height; `Drawn` = the largest shown.
- `BoxInsets.Of(bottom, top, controls)`: top to the topmost control, bottom from the lowest. `RowInset.Right(rowRight, textRight)` 0 to 30.
- `GameDistance.Metres` (3D like FastMath.Distance), `Target(known, own)`, `Reading(aircraft?, target, format)` ("" without an aircraft).
- `OutdatedAirIcon.Shows(outdated, air, minimized, locked)`.
