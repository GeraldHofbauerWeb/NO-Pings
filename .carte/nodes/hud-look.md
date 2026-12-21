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
    lines: [56, 88]
    hash: sha256:7dea06f4a7891618
    quote: public static class PingLines
  - path: src/Core/HudLook.cs
    symbol: PingRange
    lines: [113, 123]
    hash: sha256:4cd21ba6dcac9e22
    quote: public static class PingRange
  - path: src/Core/HudLook.cs
    symbol: LabelSpread
    lines: [144, 164]
    hash: sha256:530aa08b1cdb1181
    quote: public static class LabelSpread
  - path: src/Core/HudLook.cs
    symbol: ColourDistance
    lines: [182, 242]
    hash: sha256:4411ea24402add79
    quote: public static class ColourDistance
tags: [core, phase-14, phase-17]
updated: 2026-12-21T14:52:29Z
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
