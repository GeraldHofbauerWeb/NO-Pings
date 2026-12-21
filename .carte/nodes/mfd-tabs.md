---
kind: class
title: MfdTabs and TabUi
summary: "Shared mechanics of the mod's side-panel tabs: install a stripped copy of a game screen on a free left or right button, and the TabUi building blocks (bars, rows, button groups, scrolling lists) that GameLook falls back to."
anchors:
  - path: src/Game/MfdTabs.cs
    symbol: MfdTabs
    lines: [18, 199]
    hash: sha256:9534897cf57f8106
    quote: internal static class MfdTabs
  - path: src/Game/TabUi.cs
    symbol: TabUi
    lines: [17, 459]
    hash: sha256:30dc38dd59fcfcac
    quote: internal static class TabUi
tags: [client]
updated: 2026-12-21T02:16:21Z
author: claude
---

## What
- `MfdTabs.Install(mfd, right, freeButtons, shortName, findSource, build)`: clones the source screen under an inactive holder (scene-singleton scripts never wake), removes every game script but the `MFDScreen`, clears the rows, lets the caller build the content, takes the tab button's label and highlight from the new button, enables it and closes the screen at `-hidePos` (left) or `+hidePos` (right).
- `TabUi`: the HUD tab's on/off colours (`HUDOptions_ToggleButton.colorIsOn/Off`), columns, labels, button bars (fixed height, `flexibleHeight = 0`), rows, toggles and steppers bound to config entries, icon buttons, and the game's readings `DistanceText`/`AltitudeText` (`UnitConverter.DistanceReading`/`AltitudeReading`, the player's unit setting).

## Why
The PNG tab (left) and the WP tab (right) share it; 0.2.x had it inside the PNG tab.

**0.4.4:** `TabUi.ScrollingList` (mouse wheel, a thin bar on the right) for the PNG ping list and the WP route and wingman lists, instead of "+n more".

## Phase 7 (0.6.0)
`StripGameScripts` keeps the theme appliers (the copied frame follows theme changes); `build` gets the source screen too (for the title). TabUi lost the arrow stepper; `ScrollList` gained `Extra` (the copied TGT box's frame) and `Top` (its top padding) for `Fit` and `Reveal`. The game look itself lives in [GameLook](../nodes/game-look.md); TabUi is its fallback.

## 0.8.0
`ScrollList` has a fill mode (`SetFill`: at least a few rows, flexible, never hidden) for the PNG and WP list boxes that take the rest of the screen; `Reveal` then measures the viewport. The tabs pass `PanelButtons.Plan` as their button order.

## 0.10.1
`TabUi.GridText(GlobalPosition)`: the game's grid label (`DynamicMap.i.gridLabels.GetGridPosition`), "" outside the grid or without a map.
