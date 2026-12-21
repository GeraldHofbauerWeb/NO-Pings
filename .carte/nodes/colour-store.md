---
kind: class
title: ColourStore
summary: Loads the active theme's NOPINGS.json on a theme change, writes it from the game's own theme save, migrates the old wingman colour, and repaints at once.
anchors:
  - path: src/Game/ColourStore.cs
    symbol: ColourStore
    lines: [22, 191]
    hash: sha256:abbbaa66b982c944
    quote: internal static class ColourStore
tags: [client, phase-5]
updated: 2026-12-21T01:10:26Z
author: claude
---

## What (0.9.0)
- `EnsureLoaded` (every frame and before the menu fills): the theme group or its name changed → load (JSON themes only; built-in ones and missing files give the defaults; logged once per theme).
- `Save` (postfix on `ThemeManager.SaveActiveThemeGroup`, only while the menu's Save or New runs): writes the set into the active theme's folder. New: the colours of the theme copied from go into the copy.
- Install-wide defaults `BepInEx/config/NO-Pings-colours.json` (`MigrateWingman` from `Display.WingmanColour`).
- `Apply`: `Signature` bumps (markers rebuild), `WingmanUnits.ColourChanged`, `StaleColours.RepaintAll`.
