---
kind: component
title: WingmanNames
summary: "With \"Wingman names on the HUD\" on: each wingman's name under his aircraft in the cockpit view while in view, in the objective-label style and the wingman colour."
anchors:
  - path: src/Game/WingmanNames.cs
    symbol: WingmanNames
    lines: [30, 288]
    hash: sha256:9cafee5fbed762ff
    quote: internal static class WingmanNames
tags: [client]
updated: 2026-12-21T17:27:55Z
author: claude
---

## What (0.5.0)
The game shows an ally's name only while one looks at him (`AllyInfo`, `PhysicalAllyInfo.UpdateAllyInfoOnHover`). Own overlay canvas, labels through [HudText](../nodes/hud-text.md), centred 25 px (or more for a large font) under the aircraft; only on screen, only in the cockpit view (`GameContext.InCockpitView`). Switch `Wingmen.NamesOnHud`, off by default, on the WP tab's Wingmen page.

## 0.14.5 (phase 23)
Rewritten: copies of the game's ally tag (`AllyInfo.hoveredAllyInfo` legacy, `PhysicalAllyInfo.hoveredAllyInfo` physical) per wingman in view, the game's text (`Core.WingmanTag`), size, font and placement (marker image `localPosition`; `ScreenToCollimatedLocal` of the marker's `screenPos`), hidden while locked, jammed, off screen or tagged by the game itself; in the wingman colour (teal while pinged). Postfixes on both `UpdateAllyInfoOnHover` colour the game's own tag on a wingman. The old `HudText` overlay is gone.

## 0.18.1
The tags show the name only, no aircraft type (`Core.WingmanTag.Text`). While the switch is on, `Dress` (both hover postfixes) rewrites the game's own tag on a wingman the same way; switch off leaves the game's text.
