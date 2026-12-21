---
kind: component
title: TargetRowColours
summary: TGT tab rows of hostile units showing "?" take the outdated colour; the game's colours come back with a grid.
anchors:
  - path: src/Game/TargetRowColours.cs
    symbol: TargetRowColours
    lines: [17, 88]
    hash: sha256:c3aead9361d53979
    quote: internal static class TargetRowColours
tags: [client]
updated: 2026-12-21T01:10:26Z
author: claude
---

## What (0.5.0, verified in the 0.35 IL)
`TargetListSelector_UnitItem.Update` writes the grid, or "?" when `ShouldShowGrid` (`IsTargetPositionAccurate(unit, 100)`) fails, plus " | distance" when a position is known; the colours of `unitName`, `unitIcon`, `unitDist` come from `TargetListSelector_UnitItem_OnThemeGroupChanged` (Start, theme change). A postfix on `Update` tints `unitName` and `unitDist` with `Core.StaleFade.Outdated` of the theme's `MapIconHostile` while a hostile row's text starts with "?" (`Core.TargetRows`), keeps the game's colours from before (also ones it set meanwhile), and restores them with a grid unless the game has set new ones.

## 0.9.0
The "?" tint takes the "NO-Pings Map Icon Outdated" colour once set.
