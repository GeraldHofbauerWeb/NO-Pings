---
kind: class
title: TgtLayout
summary: Measures the TGT tab's layout live (insets, title, filter box, gaps, clear button, background) and gives PNG, WP and WING the same.
anchors:
  - path: src/Game/TgtLayout.cs
    symbol: TgtLayout
    lines: [20, 252]
    hash: sha256:02230ab69cf167dc
    quote: internal static class TgtLayout
tags: [client, 0.10.0]
updated: 2026-12-21T02:16:16Z
author: claude
---

## What (0.10.0, Seb's "border pos" screenshot)
- `Get`: from `TargetListSelector.screen` in its display panel's units: title (top, height), the filter box (smallest object holding `buttonContainer`, `clearButtonImage`, `resetButtonImage`, else their union; its sliced outline), the list box (GameLook's), gaps, side and bottom insets, the clear button's size and inset, the background (the image covering most of the panel). Logged once, in the panel dump.
- `Root` (insets, no spacing; the TGT background on the panel), `Gap`, `TopBox` (the filter box's outline, inset and least height). Without the TGT screen the 0.6-0.9 layout.

## 0.10.1 (phase 13)
`Measures.TitleLeft/TitleWidth` (the title's rect); `TopBox` hugs its content (the filter box's inner inset top and bottom, no least height); `BoxReport` for the dump.
