---
kind: component
title: RowLine
summary: Places a list row's texts (main label, sender, fixed columns) by Core.RowColumns so they cannot run over the list's right border.
anchors:
  - path: src/Game/RowLine.cs
    symbol: RowLine
    lines: [18, 260]
    hash: sha256:e9e8cf98e5905d98
    quote: "internal sealed class RowLine : MonoBehaviour"
  - path: src/Game/RowLine.cs
    symbol: TextWidths
    lines: [263, 313]
    hash: sha256:918e652469065665
    quote: internal static class TextWidths
tags: [client, phase-13]
updated: 2026-12-21T02:16:15Z
author: claude
---

## What (0.10.1, Seb 2026-12-21)
- The template's name and distance texts stay in the row, empty, as the TGT row's layout placeholders; the shown texts are copies of them outside the layout (one line, no auto-size, no margins, no rich text in names).
- `Set(sender, values...)`, `SetColour`, `Columns(lines, samples...)` (one width per column for the whole list, from samples with the widest digit and the shown values; `TextWidths` caches per font and size).
- `LateUpdate` lays out again when the row's width, the scrollbar (live, while it shows), the main label's start (the name placeholder's left edge) or a row button changes; buttons and the row highlights keep off the bar too.
