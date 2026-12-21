---
kind: class
title: HoverPick
summary: What is under the cursor on the map, found the way the game's own map click finds it; Classify sorts a unit for PingRules (also for the cockpit pick).
anchors:
  - path: src/Game/HoverPick.cs
    symbol: HoverPick
    lines: [20, 82]
    hash: sha256:b1ee0b8039a43af5
    quote: internal static class HoverPick
tags: [client]
updated: 2026-12-21T17:28:15Z
author: claude
---

## What
Copies `DynamicMap.SelectFromMap` (0.35 IL): of the private `iconLookup` it takes the nearest active unit icon whose image is a raycast target, within 100 px of the mouse. The target tab's filters (`CheckExclusions`) do not apply to pings.

`Classify(unit, localHq)`: own aircraft (`CombatHUD.aircraft`) -> self; another side -> enemy; own side and an `Aircraft` with a `Player` -> friendly player; own side otherwise -> friendly AI; no unit or no side -> ground. [CockpitPick](../nodes/cockpit-pick.md) uses it too.

## 0.10.0 (Seb's bug)
`NearestUnit` no longer asks for the icon image's raycast flag (`MapPickRules.Pickable`): the game turns it off for a selected icon (`MapIcon.SelectIcon`) and a highlighted one (`HighlightIcon`, the own aircraft), so a locked target and the own aircraft can be pinged now.

## 0.14.2-0.14.4
Picks through `MapPickRules.Choose` (re-ping like the map lock, 0.14.4, the coordinator).
