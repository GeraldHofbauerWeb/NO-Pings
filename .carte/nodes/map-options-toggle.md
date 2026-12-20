---
kind: component
title: MapOptionsToggle
summary: "The \"WINGMEN: INFO\" row on the game's MAP tab, below TOOLTIP: a copy of the TOOLTIP row whose first button switches the permanent wingman info."
anchors:
  - path: src/Game/MapOptionsToggle.cs
    symbol: MapOptionsToggle
    lines: [19, 218]
    hash: sha256:f5b579a175346b59
    quote: internal static class MapOptionsToggle
tags: [client]
updated: 2026-12-20T03:19:48Z
author: claude
---

## What (0.3.11)
- The MAP tab's rows are MARKERS (OBJ TARGET JAMMING LABELS), TOOLTIP (HIDE INFO AMMO ORDERS), ICONS; 0.3.7 squeezed the switch into the MARKERS row ("TARGETWingman infoJAMMING", LABELS cut off).
- Now the TOOLTIP row (found by its buttons' persistent call `MapOptions.SetToolTipType`; the row is their highest ancestor without buttons of another group) is copied and put right below it. The row label becomes "WINGMEN:" (TMP or UI Text), the first button "INFO" with a new `CallBackEvent`, a `Flag` holder as `script`/`variableName` and no radio partners; the other buttons lose their component and graphics and stay as placeholders, so the button has the game's size.
- In a layout group: inserted after TOOLTIP, then checked after a layout pass that the lowest row still ends inside the MAP screen. Without one: placed one row step lower and the rows below moved down, unless the lowest would leave the column. If it does not fit, nothing changes and the WP tab's Wingmen page carries the switch.

## Why
`MapOptions_ToggleButton` (0.35 IL): a click calls `Toggle()` (invokes `OnToggleMethod`, flips `Set(status)`); `Start()` reads the start state by reflection from `variableName` on `script`. Seb (2026-12-20) asked for the switch in the game's own style; Gerry (0.3.11) for its own row below TOOLTIP, since it follows the tooltip mode.
