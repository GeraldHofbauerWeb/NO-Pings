---
kind: class
title: HoverPick
summary: What is under the cursor on the map, found the way the game's own map click finds it, classified for PingRules.
anchors:
  - path: src/Game/HoverPick.cs
    symbol: HoverPick
    lines: [13, 61]
    hash: sha256:6d96ea497c597969
    quote: internal static class HoverPick
tags: [client]
updated: 2026-12-19T22:26:13Z
author: claude
---

## What
Copies `DynamicMap.SelectFromMap` (0.35 IL): of the private `iconLookup` it takes the nearest active unit icon whose image is a raycast target, within 100 px of the mouse. Classified by `DynamicMap.GetFactionMode`: enemy; own aircraft (`CombatHUD.aircraft`); friendly player (an `Aircraft` with a `Player`); friendly AI; a neutral unit or nothing is ground. The target tab's filters (`CheckExclusions`) do not apply to pings.
