---
kind: class
title: PingMarks
summary: "One look per ping for this viewer, shared by the PNG list, the map and the HUD: layout, icon (ring or the unit's own), icon colour, frame, label colour."
anchors:
  - path: src/Game/PingMarks.cs
    symbol: PingMarks
    lines: [28, 68]
    hash: sha256:b9a69ef289edef5f
    quote: internal static class PingMarks
tags: [client, phase-11]
updated: 2026-12-21T01:10:27Z
author: claude
---

## What (0.8.0)
The unit from `PingPositions.UnitOf`; friend or foe from `Unit.NetworkHQ` against `GameContext.LocalHQ`; the icon `definition.friendlyIcon`/`hostileIcon` (an aircraft's `mapIcon` in the list, as the TGT row), the theme's side colour (map or HUD); the code `UnitDefinition.code` as the map's target marker shows it.

## 0.9.0
The label colour is `Wingmen.ColourOf(Ping)`: a commander marker's by its kind.
