---
kind: class
title: PingColours
summary: "Phase 5: the 15 NO-Pings colour slots, a theme's colour set (stored over install-wide over defaults, the outdated one derived from the theme's hostile), NOPINGS.json reading and writing, file rules."
anchors:
  - path: src/Core/PingColours.cs
    symbol: PingColourSet
    lines: [104, 189]
    hash: sha256:a12a39a35b90e0ba
    quote: public sealed class PingColourSet
  - path: src/Core/PingColours.cs
    symbol: PingColours
    lines: [192, 293]
    hash: sha256:63d62ec338cc660a
    quote: public static class PingColours
tags: [core, phase-5]
updated: 2026-12-22T15:31:51Z
author: claude
---

## What (0.9.0, Seb 2026-12-20/21)
- `ColourSlots.All`: player1-8 (the palette), wingman `#00FFFF`, outdated (derived), enemyFrame `#FF7A00`, friendlyFrame `#2F5BFF`, commanderMission/Request/Objective `#00FF00`; names "NO-Pings …", tooltips "Color of …".
- `PingColourSet`: `Get` = stored, else install default, else the slot's; `Set` stores only what differs; `OutdatedOverride` is null while derived; `Commander(source)`; `Load` skips unknown slots and broken colours; `ToJson`.
- `PingColours`: `Current` (the active theme's set, read by `PlayerColourBook.Of` and `PingStyle.FrameOf`), `FilePath(persistent, themeName)`, `Writes(json)`, `OutdatedOf`, `TryHex`, `MigrateWingman`, `ParsePairs` (tolerant).

## 0.10.0
The two frame slots are for the map frame only (tooltips "on the map").

## 0.11.0 (phase 14)
"Friendly Unit Ping" defaults to the teal `#00AE9A` (`PingStyle.FriendlyFrame`); `ColourSlot.Retired` holds `#2F5BFF`, which a file older than version 2 (`PingColours.Version` 2, `VersionOf`) drops on load, so it takes the teal. Tooltips: HUD, map and PNG list.

## 0.11.1 (phase 15)
Version 3; `ColourSlot.Retired` holds (colour, version that retired it): enemy `#FF7A00` (3), friendly `#2F5BFF` (2) and `#00AE9A` (3). Defaults `#FFA726` / `#00F5C4`.

## 0.15.0 (phase 24)
Phase 24: one commander slot (`commanderMission`, "NO-Pings Commander Target") lemon `#F2FF00`; version 4 moves the retired `#00FF00`; the request and objective slots are gone.

## 0.18.0 (phase 29)
Slots `playerColour1` to `playerColour4` ("NO-Pings Player Color n") replace player1-8; the old ids are skipped on load. Wingman default `#00FFFF` (0.18.0 only: `#00B400`); `MigrateWingman` treats both as a default.

0.18.1: player colour 2 is `Core.WingmanColour.Default` (`#00FFFF`), Seb.
