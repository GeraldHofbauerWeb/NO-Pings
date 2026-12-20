---
kind: class
title: MfdTabs and TabUi
summary: "Shared mechanics of the mod's side-panel tabs: install a stripped copy of a game screen on a free left or right button, and the UI building blocks (bars, rows, toggles, steppers, button groups)."
anchors:
  - path: src/Game/MfdTabs.cs
    symbol: MfdTabs
    lines: [18, 196]
    hash: sha256:5c4d043e1dbbef00
    quote: internal static class MfdTabs
  - path: src/Game/TabUi.cs
    symbol: TabUi
    lines: [16, 387]
    hash: sha256:08dd84402fd8f6fe
    quote: internal static class TabUi
tags: [client]
updated: 2026-12-20T22:03:11Z
author: claude
---

## What
- `MfdTabs.Install(mfd, right, freeButtons, shortName, findSource, build)`: clones the source screen under an inactive holder (scene-singleton scripts never wake), removes every game script but the `MFDScreen`, clears the rows, lets the caller build the content, takes the tab button's label and highlight from the new button, enables it and closes the screen at `-hidePos` (left) or `+hidePos` (right).
- `TabUi`: the HUD tab's on/off colours (`HUDOptions_ToggleButton.colorIsOn/Off`), columns, labels, button bars (fixed height, `flexibleHeight = 0`), rows, toggles and steppers bound to config entries, icon buttons, and the game's readings `DistanceText`/`AltitudeText` (`UnitConverter.DistanceReading`/`AltitudeReading`, the player's unit setting).

## Why
The PNG tab (left) and the WP tab (right) share it; 0.2.x had it inside the PNG tab.

**0.4.4:** `TabUi.ScrollingList` (mouse wheel, a thin bar on the right) for the PNG ping list and the WP route and wingman lists, instead of "+n more".
