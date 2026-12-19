---
kind: class
title: InputPatches
summary: Harmony prefixes that skip the game's own select and deselect while a NO-Pings binding owns the same input, on the map and in the cockpit.
anchors:
  - path: src/Game/InputPatches.cs
    symbol: InputPatches
    lines: [16, 90]
    hash: sha256:13637042e72c50ef
    quote: internal static class InputPatches
tags: [client]
updated: 2026-12-19T22:55:29Z
author: claude
---

## What (verified in the 0.35 IL)
- Map click: `MapControls` -> `SelectFromMap` -> `ClickIcon(Controller)` for the Select action, `OnPointerClick` -> `ClickIcon(Mouse)` for a left click; the prefixes sit on the overrides `UnitMapIcon.ClickIcon` and `AirbaseMapIcon.ClickIcon`. A left click on empty map has no other reaction (only `MapControls`' drag pan while the button is held), so Alt+left click needs nothing more.
- `CombatHUD.TargetSelect`: `CombatHUD.LateUpdate` calls it with `true` on a timed Select (map closed) and with `false` on release (also with the map open); skipping it lets Alt+Select ping in the cockpit without selecting.
- Cancel: `ExtraUiInput.Update` calls `DeselectLast` and `TargetCam.CancelTarget` on release, `DeselectAll(true)`, `DynamicMap.DeselectAllIcons` and `CancelTarget` on a timed press, in the cockpit and on the map. These have other callers, so they are skipped only while `ExtraUiInput.Update` runs (prefix sets a flag, a finalizer clears it).
