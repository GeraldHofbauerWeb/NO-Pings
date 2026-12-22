---
kind: class
title: HudColours, MapIconTint, PingLines, PingRange, LabelSpread, PingHudSprite, ColourDistance
summary: "Core rules of 0.11.0-0.13.0: the HUD colour order, the map icon tint, the TGT/PNG top line, the outdated range, no stacked labels, the never-the-X rule, CIEDE2000."
anchors:
  - path: src/Core/HudLook.cs
    symbol: HudColours
    lines: [27, 37]
    hash: sha256:0330d6ce018e3f90
    quote: public static class HudColours
  - path: src/Core/HudLook.cs
    symbol: PingLines
    lines: [56, 94]
    hash: sha256:544f9fcfde1b6837
    quote: public static class PingLines
  - path: src/Core/HudLook.cs
    symbol: PingRange
    lines: [119, 127]
    hash: sha256:bf354a3dbc7c8e49
    quote: public static class PingRange
  - path: src/Core/HudLook.cs
    symbol: LabelSpread
    lines: [151, 172]
    hash: sha256:cb2a825e356b8d71
    quote: public static class LabelSpread
  - path: src/Core/HudLook.cs
    symbol: ColourDistance
    lines: [190, 250]
    hash: sha256:4411ea24402add79
    quote: public static class ColourDistance
tags: [core, phase-14, phase-17]
updated: 2026-12-22T15:31:51Z
author: claude
---

## What
- `HudColours.Pick`: missile warning (game) > lock (game) > ping > wingman > outdated > side (0.11.0; the fresh-ping flash `PingFlash`/`FlashClock` was removed in 0.13.0).
- `MapIconTint.Pick(selected, pinged, wingman, outdated)` (0.13.0): the map icon never takes the ping colour.
- `PingLines` (0.13.0): `TopLine(kind, locked)` "TGT" / "PNG" / none; `HudText(top, player, code, range)` = top + the game's lock text + a balancing line; `EdgeText`.
- `PingRange` (0.13.0): `Map` ("RNG -" while outdated), `Hud` (none), `List` ("-").
- `LabelSpread.Shown` (2e on the HUD), `PingHudSprite.Of` (always the own icon), `ColourDistance.DeltaE2000`.

## 0.14.0 (phase 18)
`PingLines.TopLine(kind)` (no lock argument) and `LockedHudText(top, hasPlayer)`: the top line alone, the other lines blank, for a locked pinged unit; `LockedTopLine.Alpha(texts, masked)` for the map; `PanelLabels` (full-name buttons).

## 0.14.1 (phase 19)
`GameHide` and `PingVisibilityRules` (the game's hiding reasons per HUD and the map, forced while a shown unit ping lasts, restore at its end, our icon where the game draws none).

## 0.15.0 (phase 24)
Phase 24: `PingLines.TopLine(kind, commander)` ("CMD PRIO TGT"), `PingLines.Recon`; `LabelSpot.Rank` (commander marks first in `LabelSpread`).
