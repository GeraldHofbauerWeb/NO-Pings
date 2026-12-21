---
kind: class
title: PingRowText, ColumnSamples, RowColumns, PanelTitle
summary: "Core rules of 0.10.1: the PNG row text, the column samples, the right-to-left column layout with its cut order, and the title fit rule."
anchors:
  - path: src/Core/RowColumns.cs
    symbol: RowColumns
    lines: [137, 207]
    hash: sha256:e2351ec986434f79
    quote: public static class RowColumns
  - path: src/Core/RowColumns.cs
    symbol: PingRowText
    lines: [13, 42]
    hash: sha256:60542ca448312514
    quote: public static class PingRowText
  - path: src/Core/RowColumns.cs
    symbol: PanelTitle
    lines: [213, 220]
    hash: sha256:28b1e63dd1fea4f1
    quote: public static class PanelTitle
tags: [core, phase-13]
updated: 2026-12-21T17:28:16Z
author: claude
---

## What (0.10.1, Seb 2026-12-21)
- `PingRowText.Main(layout)`: the unit's code for an enemy or friendly unit ping, "" for a ground ping and an unknown unit; `Line(...)` joins "You | Hc76 | 4.7nm | 0:41" without empty parts.
- `ColumnSamples`: `Range` (metres giving every form of `UnitConverter.DistanceReading`), `Time` ("5:00", "4:59"), `Grid` (four characters), `Height(imperial)`, `RangeOrDone`, `WithDigit`.
- `RowColumns.Lay(space, mainWanted, senderWanted, widths, filled)`: fixed columns from the right edge inward, separators only between filled parts, the sender up to `SenderShare` (0.4) and cut first down to `SenderMin`, then the main label; `Width` = widest sample or shown value.
- `PanelTitle.Fits/Pick`: the long title only if it fits at the TGT size, never shrunk.

## 0.11.1
`RowSpace.MainFixed`: the main label keeps its width; the sender takes what is left, at least `SenderMin` ("…"), else nothing. `PingRowText.MainLabel` (renamed from `Main`).

## 0.14.1 (phase 19)
`PingRowText.Columns(unknown, grid, range)`, `UnknownPosition(unitPing, ownSide, accurate100)`, `RowAccuracyMetres` 100 (the TGT row's "?").

## 0.14.2-0.14.4
`PingRowText` follows the 0.14.3 order and the "? | range" rule (the coordinator).
