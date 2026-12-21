---
kind: class
title: PingColours
summary: "Phase 5: the 15 NO-Pings colour slots, a theme's colour set (stored over install-wide over defaults, the outdated one derived from the theme's hostile), NOPINGS.json reading and writing, file rules."
anchors:
  - path: src/Core/PingColours.cs
    symbol: PingColourSet
    lines: [107, 188]
    hash: sha256:6586fa6a37ab2013
    quote: public sealed class PingColourSet
  - path: src/Core/PingColours.cs
    symbol: PingColours
    lines: [191, 271]
    hash: sha256:4b9e819eaa5ff288
    quote: public static class PingColours
tags: [core, phase-5]
updated: 2026-12-21T01:33:09Z
author: claude
---

## What (0.9.0, Seb 2026-12-20/21)
- `ColourSlots.All`: player1-8 (the palette), wingman `#00FFFF`, outdated (derived), enemyFrame `#FF7A00`, friendlyFrame `#2F5BFF`, commanderMission/Request/Objective `#00FF00`; names "NO-Pings …", tooltips "Color of …".
- `PingColourSet`: `Get` = stored, else install default, else the slot's; `Set` stores only what differs; `OutdatedOverride` is null while derived; `Commander(source)`; `Load` skips unknown slots and broken colours; `ToJson`.
- `PingColours`: `Current` (the active theme's set, read by `PlayerColourBook.Of` and `PingStyle.FrameOf`), `FilePath(persistent, themeName)`, `Writes(json)`, `OutdatedOf`, `TryHex`, `MigrateWingman`, `ParsePairs` (tolerant).

## 0.10.0
The two frame slots are for the map frame only (tooltips "on the map").
