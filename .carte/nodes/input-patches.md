---
kind: class
title: InputPatches
summary: Harmony prefixes that skip the game's own select and deselect while a NO-Pings binding owns the same input.
anchors:
  - path: src/Game/InputPatches.cs
    symbol: InputPatches
    lines: [14, 88]
    hash: sha256:13637042e72c50ef
    quote: internal static class InputPatches
tags: [client]
updated: 2026-12-19T22:26:13Z
author: claude
---

## What (verified in the 0.35 IL)
- Map click: `MapControls` -> `SelectFromMap` -> `ClickIcon(Controller)` for the Select action, `OnPointerClick` -> `ClickIcon(Mouse)` for a left click; the prefixes sit on the overrides `UnitMapIcon.ClickIcon` and `AirbaseMapIcon.ClickIcon`.
- `CombatHUD.TargetSelect`: `CombatHUD.LateUpdate` calls it on Select released, also with the map open.
- Cancel: `ExtraUiInput.Update` calls `DeselectLast` and `TargetCam.CancelTarget` on release, `DeselectAll(true)`, `DynamicMap.DeselectAllIcons` and `CancelTarget` on a timed press. These have other callers, so they are skipped only while `ExtraUiInput.Update` runs (prefix sets a flag, a finalizer clears it).
