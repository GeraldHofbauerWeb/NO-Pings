---
kind: component
title: RowLine
summary: Places a list row's texts (main label, sender, fixed columns) by Core.RowColumns so they cannot run over the list's right border.
anchors:
  - path: src/Game/RowLine.cs
    symbol: RowLine
    lines: [18, 376]
    hash: sha256:b1f2a318bd8155fd
    quote: "internal sealed class RowLine : MonoBehaviour"
  - path: src/Game/RowLine.cs
    symbol: TextWidths
    lines: [501, 551]
    hash: sha256:918e652469065665
    quote: internal static class TextWidths
tags: [client, phase-13]
updated: 2026-12-21T17:28:16Z
author: claude
---

## What (0.10.1, Seb 2026-12-21)
- The template's name and distance texts stay in the row, empty, as the TGT row's layout placeholders; the shown texts are copies of them outside the layout (one line, no auto-size, no margins, no rich text in names).
- `Set(sender, values...)`, `SetColour`, `Columns(lines, samples...)` (one width per column for the whole list, from samples with the widest digit and the shown values; `TextWidths` caches per font and size).
- `LateUpdate` lays out again when the row's width, the scrollbar (live, while it shows), the main label's start (the name placeholder's left edge) or a row button changes; buttons and the row highlights keep off the bar too.

## 0.11.1 (phase 15)
`RowTextSizes`: the TGT rows' shown size (a drawn TGT row via `GameLook.DrawnTgtRowSizes`, else the row's own template texts laid out once with a sample and `ForceMeshUpdate`), capped to the row height, applied before every layout and before the column widths are measured. `MainFixed` (PNG: the code never cut, the sender to "…"). The right group ends at the TGT row's own right inset (`RowInset`). `Columns(list, lines, samples)` stores `Reports` for the panel dump ("Row texts").

## 0.14.2-0.14.4
Row texts at the TGT rows' drawn size (scale-aware, 0.14.2) and `RowEdges` (0.14.3), by the coordinator; open point 0 (Gerry's).
