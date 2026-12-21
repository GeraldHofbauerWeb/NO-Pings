---
kind: component
title: WING tab
summary: 'The "WING" tab on the left button 5 (phase 10): the group (team switch, names on the HUD, players with REMOVE and ASK, requests) and every ping setting.'
anchors:
  - path: src/Game/WingTab.cs
    symbol: WingTab
    lines: [18, 315]
    hash: sha256:07e15f4f4e0809e0
    quote: internal static class WingTab
tags: [client, phase-10]
updated: 2026-12-21T00:54:44Z
author: claude
---

## What (0.8.0, Seb 2026-12-21)
- A copy of the HUD screen like PNG; title "GROUP MANAGEMENT AND SETTINGS", auto-sized to at least 80 % of the game's title size, else "GROUP AND SETTINGS" once laid out (`GameLook.TitleFits`).
- WHOLE TEAM, WINGMAN NAMES; the players (you, the wingmen on the server with swatch, box and REMOVE, the other modded teammates with ASK); the requests (ACCEPT, DECLINE). ASK is the only way to ask since 0.8.0 (a ping on a friendly player is a unit ping).
- The former PNG settings in an outlined group: SHOW, ENEMIES, LIFETIME, PER PLAYER, SOUND.
