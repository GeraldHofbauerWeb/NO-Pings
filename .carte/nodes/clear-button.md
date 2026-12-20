---
kind: class
title: ClearButton
summary: "Unity-free state machine of the WP tab's clear button: one click clears own done waypoints, otherwise a confirmed second click within 3 s clears all own waypoints; disabled without own waypoints."
anchors:
  - path: src/Core/ClearButton.cs
    symbol: ClearButton
    lines: [33, 88]
    hash: sha256:bec30b31ffcba917
    quote: public sealed class ClearButton
tags: [core]
updated: 2026-12-20T02:03:11Z
author: claude
---

## What
`Mode(ownDone, ownTotal, now)`: Disabled (no own waypoints), ClearDone (some done), ClearAll, ConfirmAll (armed less than 3 s ago). `Click` returns RemoveDone, Armed, RemoveAll or Nothing; `Label` gives "Clear done (2)", "Clear all (3)", "Click again to clear all", "Clear waypoints". Done waypoints appearing or the last waypoint going cancels a pending confirmation.

## Why
Gerry (2026-12-20): clearing completed waypoints is the common case and needs no question; clearing a whole open route does.
