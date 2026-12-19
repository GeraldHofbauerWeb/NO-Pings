---
kind: class
title: HoverPick
summary: What is under the cursor on the map, found the way the game's own map click finds it; Classify sorts a unit for PingRules (also for the cockpit pick).
anchors:
  - path: src/Game/HoverPick.cs
    symbol: HoverPick
    lines: [15, 72]
    hash: sha256:dc2108ffff87bb71
    quote: internal static class HoverPick
tags: [client]
updated: 2026-12-19T22:55:29Z
author: claude
---

## What
Copies `DynamicMap.SelectFromMap` (0.35 IL): of the private `iconLookup` it takes the nearest active unit icon whose image is a raycast target, within 100 px of the mouse. The target tab's filters (`CheckExclusions`) do not apply to pings.

`Classify(unit, localHq)`: own aircraft (`CombatHUD.aircraft`) -> self; another side -> enemy; own side and an `Aircraft` with a `Player` -> friendly player; own side otherwise -> friendly AI; no unit or no side -> ground. [CockpitPick](../nodes/cockpit-pick.md) uses it too.
