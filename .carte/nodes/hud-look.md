---
kind: class
title: HudColours, PingFlash, FlashClock, LabelSpread, PingHudSprite, ColourDistance
summary: "Core rules of 0.11.0: the HUD colour order, the fresh-ping flash and its clock, no stacked labels, the never-the-X sprite rule, CIEDE2000."
anchors:
  - path: src/Core/HudLook.cs
    symbol: HudColours
    lines: [27, 44]
    hash: sha256:fa3876c9089bf23c
    quote: public static class HudColours
  - path: src/Core/HudLook.cs
    symbol: PingFlash
    lines: [51, 69]
    hash: sha256:2bf90dec61e031be
    quote: public static class PingFlash
  - path: src/Core/HudLook.cs
    symbol: LabelSpread
    lines: [121, 141]
    hash: sha256:530aa08b1cdb1181
    quote: public static class LabelSpread
  - path: src/Core/HudLook.cs
    symbol: ColourDistance
    lines: [159, 219]
    hash: sha256:4411ea24402add79
    quote: public static class ColourDistance
tags: [core, phase-14]
updated: 2026-12-21T02:33:47Z
author: claude
---

## What (0.11.0, Seb 2026-12-21)
- `HudColours.Pick/PickAt`: missile warning (game) > lock (game) > ping > wingman > outdated > side; `PickAt` leaves the ping out while its flash shows the normal colour.
- `PingFlash`: 0.25 s steps, normal, ping, normal, ping, then steady from 0.75 s (`ShowsPingColour`, `Flashing`).
- `FlashClock.FlashAge(sender, id, pingAge, now)`: seconds since first seen here; infinite for a ping first seen older than 2 s; `Prune`.
- `LabelSpread.Shown(spots, labelSize)`: newest first, a label hides when a shown one is within 4 x 5 label sizes.
- `PingHudSprite.Of(friendly)`: always the own icon. `ColourDistance.DeltaE2000` (hex or Lab).
