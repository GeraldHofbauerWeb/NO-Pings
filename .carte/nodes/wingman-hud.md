---
kind: component
title: WingmanHud
summary: A wingman's aircraft in the wingman colour on the legacy and the physical HUD.
anchors:
  - path: src/Game/WingmanHud.cs
    symbol: WingmanHud
    lines: [21, 93]
    hash: sha256:0c7c48dcfbfc437d
    quote: internal static class WingmanHud
tags: [client]
updated: 2026-12-21T02:33:47Z
author: claude
---

## What (0.5.0, verified in the 0.35 IL)
- **Legacy:** postfix on `HUDUnitMarker.SetFactionColor` (constructor -> `SetNew`, theme and faction changes) sets the private `color`; the game's `UpdateColor` applies it, a selected marker keeps `HudUnitSelected`, an outdated one half alpha. A list change calls both again through `CombatHUD.markerLookup`.
- **Physical:** `PhysicalHUDMarkerManager.SetupMarkerForUnit` builds each unit's `MarkerInput` per frame with its own colour (selected, else the side's, linear, half alpha unobserved); `FindMarkersJob` copies it to `MarkerData.color` for the GPU. A postfix sets a wingman's unselected marker to the wingman colour (`Color.linear`, the game's alpha).

## 0.10.0
The physical postfix takes `FactionMode mode` and calls `PingLocks.Physical` after the wingman colour.

## 0.11.0
The physical postfix only calls `PingLocks.Physical`, which applies the wingman colour in the one colour order (not during the game's missile warning blink).
