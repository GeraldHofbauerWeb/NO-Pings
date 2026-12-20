---
kind: component
title: MapOptionsToggle
summary: The "Wingman info" switch on the game's MAP tab, a copy of the game's own MapOptions_ToggleButton with its own event and state holder.
anchors:
  - path: src/Game/MapOptionsToggle.cs
    symbol: MapOptionsToggle
    lines: [20, 129]
    hash: sha256:a9bffa17121f1954
    quote: internal static class MapOptionsToggle
tags: [client]
updated: 2026-12-20T02:51:22Z
author: claude
---

## What (0.3.7)
`MapOptions_ToggleButton` (0.35 IL): a click calls `Toggle()`, which invokes `OnToggleMethod` and flips `Set(status)`; `Start()` reads the start state by reflection from the field `variableName` on `script`. The copy (of the target-info toggle, else any plain on/off one) gets a new `CallBackEvent` that flips `Map.WingmanInfo`, a `Flag` component as `script`, its own label, and sits after the source in its layout group (or below the lowest toggle). If no toggle is found, the WP tab's Wingmen page shows the switch.
