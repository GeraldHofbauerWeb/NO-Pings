---
kind: component
title: WING tab
summary: 'The "WING" tab on the left button 5 (phase 10): the group (team switch, names on the HUD, players with REMOVE and ASK, requests) and every ping setting.'
anchors:
  - path: src/Game/WingTab.cs
    symbol: WingTab
    lines: [18, 322]
    hash: sha256:1e66bdaa56c28b4a
    quote: internal static class WingTab
tags: [client, phase-10]
updated: 2026-12-21T03:39:54Z
author: claude
---

## What (0.8.0, Seb 2026-12-21)
- A copy of the HUD screen like PNG; title "GROUP MANAGEMENT AND SETTINGS", auto-sized to at least 80 % of the game's title size, else "GROUP AND SETTINGS" once laid out (`GameLook.TitleFits`).
- WHOLE TEAM, WINGMAN NAMES; the players (you, the wingmen on the server with swatch, box and REMOVE, the other modded teammates with ASK); the requests (ACCEPT, DECLINE). ASK is the only way to ask since 0.8.0 (a ping on a friendly player is a unit ping).
- The former PNG settings in an outlined group: SHOW, ENEMIES, LIFETIME, PER PLAYER, SOUND.

## 0.8.0 cleanup
An unused field went (0b2c0c8); the swatches show the active theme's palette since 0.9.0.

## 0.10.0
The TGT title (with the fit rule), the TGT insets and gaps (`TgtLayout`).

## 0.10.1
The title never shrinks: "GROUP AND SETTINGS" when the long one does not fit at the TGT size. Rows via RowLine; the top box is compact.

## 0.11.1
Its rows report as "WING" (`RowLine.Columns` without columns: the text size and the inset).
