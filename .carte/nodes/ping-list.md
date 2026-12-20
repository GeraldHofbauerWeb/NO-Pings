---
kind: class
title: PingList and Stepper
summary: "Pure rules of the PNG tab: the ping list rows (newest first, kind, sender, distance, time left) and the settings steppers."
anchors:
  - path: src/Core/PingList.cs
    symbol: PingList
    lines: [24, 67]
    hash: sha256:88b078bc21dcc563
    quote: public static class PingList
  - path: src/Core/PingList.cs
    symbol: Stepper
    lines: [70, 116]
    hash: sha256:79ead347ef63f92f
    quote: public static class Stepper
tags: [core]
updated: 2026-12-20T02:18:07Z
author: claude
---

## What
- `PingList.Rows`: the book's live pings, newest first, filtered by the display toggles, with "Ground"/"Target", "You" or the sender's name, `Distance.Label` from the viewer, and `Clock` ("m:ss", rounded up).
- `Stepper`: lifetimes 30 s, 45 s, 1, 1.5, 2, 3, 4, 5, 7, 10 min; pings per player 1-6, 8, 10, 15, 20; `Step` snaps values from the config file to the next step; `Duration` labels ("2 min 30 s").

**0.3.0:** `Rows` takes the distance reading as a parameter (the game's `UnitConverter.DistanceReading` in the game, one unit) and lists pings only; `Stepper.ArrivalRadii` (300 m to 5 km) for the WP tab.

**0.3.4:** `Stepper.FadeDurations` (15 s, 30 s, 1, 2, 5 min) for the stale-contact fade.
