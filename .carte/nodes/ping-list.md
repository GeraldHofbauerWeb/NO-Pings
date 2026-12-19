---
kind: class
title: PingList and Stepper
summary: "Pure rules of the PNG tab: the ping list rows (newest first, kind, sender, distance, time left) and the settings steppers."
anchors:
  - path: src/Core/PingList.cs
    symbol: PingList
    lines: [24, 64]
    hash: sha256:dfad8c91b26ee1dc
    quote: public static class PingList
  - path: src/Core/PingList.cs
    symbol: Stepper
    lines: [67, 107]
    hash: sha256:6ec52c16fef30598
    quote: public static class Stepper
tags: [core]
updated: 2026-12-19T23:24:02Z
author: claude
---

## What
- `PingList.Rows`: the book's live pings, newest first, filtered by the display toggles, with "Ground"/"Target", "You" or the sender's name, `Distance.Label` from the viewer, and `Clock` ("m:ss", rounded up).
- `Stepper`: lifetimes 30 s, 45 s, 1, 1.5, 2, 3, 4, 5, 7, 10 min; pings per player 1-6, 8, 10, 15, 20; `Step` snaps values from the config file to the next step; `Duration` labels ("2 min 30 s").
