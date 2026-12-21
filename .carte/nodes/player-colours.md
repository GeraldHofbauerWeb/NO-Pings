---
kind: class
title: PlayerColours
summary: "Per-player colours: a palette of eight bright colours away from the game's meaning colours, a default from the Steam ID, and the viewer's picks per Steam ID."
anchors:
  - path: src/Core/PlayerColours.cs
    symbol: PlayerColours
    lines: [15, 60]
    hash: sha256:0c6d211cdc230aea
    quote: public static class PlayerColours
  - path: src/Core/PlayerColours.cs
    symbol: PlayerColourBook
    lines: [67, 122]
    hash: sha256:36f5aa91d6bf4e70
    quote: public sealed class PlayerColourBook
tags: [core]
updated: 2026-12-21T01:10:26Z
author: claude
---

## What (0.3.6)
- `PlayerColours.Palette`: white, cyan, magenta, spring green, violet, pink, lime, lavender. The tests check them in CIE Lab: at least ΔE 30 from the hostile red, the friendly blue, the stale and selected yellows, the HUD green and the neutral grey; 50 from every point of the stale fade; 30 from each other; L* 60 or more.
- `DefaultIndex(steamId)`: SplitMix64 of the Steam ID modulo the palette, the same on every client.
- `PlayerColourBook`: `Of`, `Next` (cycles; back at the default the pick is forgotten), `Migrate` (a pre-0.3.6 wingman colour that is a palette colour), `Serialize`/`Load` (`steamId:#RRGGBB;...`, foreign colours skipped).

## Why
Gerry (2026-12-20): pings and waypoints in the colour of their player, readable everywhere; a random hue per Steam ID was not; the kind is the shape.

## 0.9.0 (phase 5)
`PlayerColourBook.Of` and `Next` give the active theme's colours (`PingColours.Current.Player`); the palette array stays the default and the stored picks stay palette indexes.
