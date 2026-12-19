---
kind: class
title: RuntimeDump
summary: "Phase 0: writes what only the running game shows: the map's layout, its side panels, colours and mouse bindings."
anchors:
  - path: src/Game/RuntimeDump.cs
    symbol: RuntimeDump
    lines: [22, 175]
    hash: sha256:839bdd95a40471c7
    quote: internal static class RuntimeDump
tags: [debug, phase-0]
updated: 2026-12-19T21:48:27Z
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
