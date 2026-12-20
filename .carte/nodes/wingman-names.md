---
kind: component
title: WingmanNames
summary: "With \"Wingman names on the HUD\" on: each wingman's name under his aircraft in the cockpit view while in view, in the objective-label style and the wingman colour."
anchors:
  - path: src/Game/WingmanNames.cs
    symbol: WingmanNames
    lines: [13, 82]
    hash: sha256:0db002e64b8c5f0d
    quote: internal static class WingmanNames
tags: [client]
updated: 2026-12-20T22:02:49Z
author: claude
---

## What (0.5.0)
The game shows an ally's name only while one looks at him (`AllyInfo`, `PhysicalAllyInfo.UpdateAllyInfoOnHover`). Own overlay canvas, labels through [HudText](../nodes/hud-text.md), centred 25 px (or more for a large font) under the aircraft; only on screen, only in the cockpit view (`GameContext.InCockpitView`). Switch `Wingmen.NamesOnHud`, off by default, on the WP tab's Wingmen page.
