---
kind: class
title: PingBook
summary: "The active pings of all players: one list per sender, a cap that drops the oldest, a lifetime per kind, remove-last, clear, sweep, snapshot."
anchors:
  - path: src/Core/PingBook.cs
    symbol: PingBook
    lines: [25, 134]
    hash: sha256:0dd8e69869245e19
    quote: public sealed class PingBook
  - path: src/Core/Ping.cs
    symbol: Ping
    lines: [19, 52]
    hash: sha256:786ffc9fbf2e6ffb
    quote: public sealed class Ping
tags: [core]
updated: 2026-12-19T22:26:13Z
author: claude
---

## What
- `Add` replaces a ping with the same sender and id, rejects kinds not carried in phase 1 and pings already expired by their age.
- At most `MaxPerSender` per sender; the oldest goes.
- `RemoveLast`, `Remove`, `Clear`, `ClearAll`, `Sweep(now)`, `Snapshot(now)`.
- `Revision` counts changes, so views rebuild only then.

`PingLimits` holds the assumed defaults: ground 90 s, target 300 s, 5 per player, clamped.
