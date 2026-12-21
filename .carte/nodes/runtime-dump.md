---
kind: class
title: RuntimeDump
summary: "Phase 0: writes what only the running game shows (map layout, side panels, colours, mouse bindings); phase 7: the panel dump of the game's TGT, MAP and HUD screens and the mod's two panels."
anchors:
  - path: src/Game/RuntimeDump.cs
    symbol: RuntimeDump
    lines: [29, 424]
    hash: sha256:93c5859820d3b9ce
    quote: internal static class RuntimeDump
tags: [debug, phase-0]
updated: 2026-12-21T03:39:54Z
author: claude
---

## What
Once per game start, a second after the map is first maximized, it writes `BepInEx/NO-Pings-dump.txt` and a screenshot `NO-Pings-map.png`. Switch: `Debug.RuntimeDump`, on in 0.1.0. The dump holds:
- the maximized map's UI tree with screen rectangles, without the thousands of map icons;
- both side panels (`VirtualMFD`): every tab (`MFDScreen.shortName`) and button with its rectangle;
- the faction colours (`Faction.color`, `selectedColor`) and the theme's `MapIcon*` colours;
- Rewired's mouse bindings per player and map.

## Why
The plan has four questions the IL cannot answer:
- where "bottom right" is for the WP button;
- whether the side panels have spare buttons;
- the exact spectator colours for stale contacts;
- which mouse buttons are free for the ping key.

Each part catches its own errors, so one broken part does not cost the others.

## Panel dump (phase 7, 0.6.0)
`PanelsBuilt()` (after the tabs' install) arms it; the next driver tick waits 2 s and writes `BepInEx/NO-Pings-panels.txt`, once per game start, while `Debug.PanelDump` is on (default on in 0.6.x): the theme's colours, the TGT, MAP and HUD screens, the TGT row and button prefabs, the HUD button prefab and both NO-Pings panels, each object with anchors, rect, layout settings, sprites with borders, fonts and sizes, colours, appliers with style labels, stored listeners and the game scripts' references. Log: "Panel dump written to BepInEx/NO-Pings-panels.txt".

## 0.8.0
The panel dump has the list margins and the WING panel too.

## 0.9.0
`WriteColourMenu`: `BepInEx/NO-Pings-colours.txt` (the scroll content, the colour section, the title and row prefabs, the whole menu, the NO-Pings colours) the first time the menu builds its rows.

## 0.10.0
The panel dump has the TGT layout copied to PNG, WP and WING.

## 0.10.1
The panel dump adds "Titles" (the TGT title's size and settings and ours) and "Top boxes" (heights next to the TGT filter box's).

## 0.11.1
The panel dump adds "Row texts" (`RowLine.Reports` per list).
