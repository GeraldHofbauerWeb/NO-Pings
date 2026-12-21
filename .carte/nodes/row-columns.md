---
kind: class
title: PingRowText, ColumnSamples, RowColumns, PanelTitle
summary: "Core rules of 0.10.1: the PNG row text, the column samples, the right-to-left column layout with its cut order, and the title fit rule."
anchors:
  - path: src/Core/RowColumns.cs
    symbol: RowColumns
    lines: [114, 178]
    hash: sha256:4055c851a5d90987
    quote: public static class RowColumns
  - path: src/Core/RowColumns.cs
    symbol: PingRowText
    lines: [13, 24]
    hash: sha256:7f17d2d15b611761
    quote: public static class PingRowText
  - path: src/Core/RowColumns.cs
    symbol: PanelTitle
    lines: [184, 191]
    hash: sha256:28b1e63dd1fea4f1
    quote: public static class PanelTitle
tags: [core, phase-13]
updated: 2026-12-21T02:16:15Z
author: claude
---

## What (0.10.1, Seb 2026-12-21)
- `PingRowText.Main(layout)`: the unit's code for an enemy or friendly unit ping, "" for a ground ping and an unknown unit; `Line(...)` joins "You | Hc76 | 4.7nm | 0:41" without empty parts.
- `ColumnSamples`: `Range` (metres giving every form of `UnitConverter.DistanceReading`), `Time` ("5:00", "4:59"), `Grid` (four characters), `Height(imperial)`, `RangeOrDone`, `WithDigit`.
- `RowColumns.Lay(space, mainWanted, senderWanted, widths, filled)`: fixed columns from the right edge inward, separators only between filled parts, the sender up to `SenderShare` (0.4) and cut first down to `SenderMin`, then the main label; `Width` = widest sample or shown value.
- `PanelTitle.Fits/Pick`: the long title only if it fits at the TGT size, never shrunk.
