---
kind: external
title: TGT, HUD and MAP screens (game)
summary: "The game's side-panel screens whose pieces the PNG and WP panels copy: TargetListSelector, HUDOptions, MapOptions, the theme appliers."
tags: [game]
updated: 2026-12-20T23:07:09Z
author: claude
---

## What (0.35 IL)
- **TargetListSelector** (TGT tab): `unitPrefab` (the row, `TargetListSelector_UnitItem`: `unitIcon`, `unitName`, `unitDist`, `missilesIcon`, `missilesIndicator`, `laserIndicator`), `container` (the list inside a ScrollRect), `buttonPrefab`, `toggleLaser`/`toggleFollowHUD` (`TargetListSelector_ToggleButton`: `image` = outline, `label`), `clearButtonImage`/`Label` (`ColorTheme.Alert` with rows, `Color.gray` without), `resetButtonImage`/`Label` (`ColorTheme.Warning`).
- **The row's box:** `TargetListSelector_UnitItem.ToggleSelect()` has no caller in code: a stored listener in the prefab calls it, and it only deselects the row's unit. Every TGT row is a selected target; the list highlights no row.
- **HUDOptions** (HUD tab): `buttonPrefab` and `listModes` (`HUDOptions_ToggleButton`: `image`, `label`, `colorIsOn` from `ColorTheme.AllClear`, `colorIsOff`); `SetTextIcon` turns a button into an icon layout.
- **MapOptions** (MAP tab): no references to its buttons (stored listeners only).
- **Theme:** `StyleApplier<T>.Start` subscribes `Apply` to `ThemeManager.ThemeGroupChanged` (a SafeEvent: one callback per owner, destroyed owners dropped, called in order) and re-colours its graphic; `TextStyleApplier` also sets font and material.
