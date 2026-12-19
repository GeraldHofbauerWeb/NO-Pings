---
kind: class
title: PingRules
summary: "The hover rule: what is under the cursor decides what the ping key does."
anchors:
  - path: src/Core/PingKind.cs
    symbol: PingRules
    lines: [33, 48]
    hash: sha256:4cd417fccb4bd0fa
    quote: public static class PingRules
tags: [core]
updated: 2026-12-19T21:20:07Z
author: claude
---

## What
`KindFor(HoverTarget)` maps the map's hover result to a `PingKind`:
- ground: a team ping;
- an enemy unit: a target designation;
- a friendly player: a wingman request;
- your own aircraft: a follow waypoint.

A friendly AI unit marks the ground under it, because it can be no wingman.

## Why
Seb's spec (2026-12-19) puts all four actions on one key. The rule is Unity-free, so it is tested without the game.
