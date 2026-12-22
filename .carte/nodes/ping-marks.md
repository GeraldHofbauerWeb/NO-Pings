---
kind: class
title: PingMarks
summary: "One look per ping for this viewer, shared by the PNG list, the map and the HUD: layout, icon (ring or the unit's own), icon colour, frame, label colour."
anchors:
  - path: src/Game/PingMarks.cs
    symbol: PingMarks
    lines: [30, 77]
    hash: sha256:3002896273feada6
    quote: internal static class PingMarks
tags: [client, phase-11]
updated: 2026-12-22T15:31:51Z
author: claude
---

## What (0.8.0)
The unit from `PingPositions.UnitOf`; friend or foe from `Unit.NetworkHQ` against `GameContext.LocalHQ`; the icon `definition.friendlyIcon`/`hostileIcon` (an aircraft's `mapIcon` in the list, as the TGT row), the theme's side colour (map or HUD); the code `UnitDefinition.code` as the map's target marker shows it.

## 0.9.0
The label colour is `Wingmen.ColourOf(Ping)`: a commander marker's by its kind.

## 0.15.0 (phase 24)
Phase 24: `PingMark.Commander`; a commander target on a unit takes the commander colour as its frame and label colour; `SenderName` gives "RECON" for a recon point.
