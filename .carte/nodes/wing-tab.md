---
kind: component
title: WING tab
summary: 'The "WING" tab on the left button 5 (phase 10): the group (team switch, names on the HUD, players with REMOVE and ASK, requests) and every ping setting.'
anchors:
  - path: src/Game/WingTab.cs
    symbol: WingTab
    lines: [19, 307]
    hash: sha256:fc75e6526b08c6c7
    quote: internal static class WingTab
tags: [client, phase-10]
updated: 2026-12-22T15:31:52Z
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

## 0.13.0 (phase 17)
Top box: "Enemies MARK OUTDATED", "On the HUD WINGMAN NAMES". The settings box: Show rows, the server note, the keys hint last. "N not on this server", the swatch line and the lifetime sentence are gone.

## 0.14.0 (phase 18)
Top box: HIGHLIGHT OUTDATED CONTACTS and WINGMAN NAMES ON HUD, full width, no captions.

## 0.15.0 (phase 24)
Phase 24: the Show row PLAYER / COMMANDER; the request and objective switches and the server note are gone.

## 0.17.1 (phase 27)
The Show switches are gone; two grey lines say where the keys and the colours are set (`ControlHints.KeysAt`, `ColoursAt`).

## 0.18.0 (phase 29)
Top box: the MY COLOR row, four buttons in the viewer's shades (`LookButton.PaintColour`), calls `Wingmen.ChooseColour`. The square in a player row takes no click any more.
