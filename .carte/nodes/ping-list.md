---
kind: class
title: PingList
summary: "Pure rules of the PNG tab's ping list: rows newest first, kind, sender, distance, time left."
anchors:
  - path: src/Core/PingList.cs
    symbol: PingList
    lines: [24, 88]
    hash: sha256:9448dff533b79253
    quote: public static class PingList
tags: [core]
updated: 2026-12-22T15:31:51Z
author: claude
---

## What
- `PingList.Rows`: the book's live pings, newest first, filtered by the display toggles, with "Ground"/"Target", "You" or the sender's name, `Distance.Label` from the viewer, and `Clock` ("m:ss", rounded up).
- `Stepper`: lifetimes 30 s, 45 s, 1, 1.5, 2, 3, 4, 5, 7, 10 min; pings per player 1-6, 8, 10, 15, 20; `Step` snaps values from the config file to the next step; `Duration` labels ("2 min 30 s").

**0.3.0:** `Rows` takes the distance reading as a parameter (the game's `UnitConverter.DistanceReading` in the game, one unit) and lists pings only; `Stepper.ArrivalRadii` (300 m to 5 km) for the WP tab.

**0.3.4:** `Stepper.FadeDurations` (15 s, 30 s, 1, 2, 5 min) for the stale-contact fade.

**0.4.0:** server ping rows: kind label from the source (Mission target, Request, Objective), the label as sender, no time left when they have no TTL.

**0.4.4:** the fade durations are gone with the fade (outdated contacts take one colour).

## 0.6.0
The arrow `Stepper` is gone with the arrows; the panels' value sets are [PanelChoices](../nodes/panel-choices.md).

## 0.11.1
`Rows(..., rangeOf)`: the game's range replaces the horizontal one when given.

## 0.15.0 (phase 24)
Phase 24: a commander marker's sender column is its `KindLabel` (`CommanderLabels.Sender`: "CMD Strike" ... "CMD Recon"); `CommanderLabels` (`IsRecon`, `IsCommander`, `AllowsPlayerPing`).
