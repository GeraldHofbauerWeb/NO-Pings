---
kind: class
title: PingBook
summary: "The active pings of all players: one list per sender, a cap that drops the oldest, a lifetime per kind, remove-last, clear, sweep, snapshot."
anchors:
  - path: src/Core/PingBook.cs
    symbol: PingBook
    lines: [25, 155]
    hash: sha256:86ff5ee2b309e3d5
    quote: public sealed class PingBook
  - path: src/Core/Ping.cs
    symbol: Ping
    lines: [19, 52]
    hash: sha256:786ffc9fbf2e6ffb
    quote: public sealed class Ping
tags: [core]
updated: 2026-12-19T23:24:02Z
author: claude
---

Anchors now:
  src/Core/PingBook.cs PingBook: changed 25-134
  src/Core/Ping.cs Ping: ok 19-52
Relations:
  <- tests core-tests [core-tests.tests.ping-book]: Cap, replace, lifetimes, sweep, remove-last, clear, snapshot, revision.
  <- uses ping-service [ping-service.uses.ping-book]: Holds everyone's active pings.

## What
- `Add` replaces a ping with the same sender and id, rejects kinds not carried in phase 1 and pings already expired by their age.
- At most `MaxPerSender` per sender; the oldest goes.
- `RemoveLast`, `Remove`, `Clear`, `ClearAll`, `Sweep(now)`, `Snapshot(now)`.
- `Revision` counts changes, so views rebuild only then.

`PingLimits` holds the assumed defaults: ground 90 s, target 300 s, 5 per player, clamped.

**One lifetime per kind (2026-12-20):** every ping on a client, own ones included, expires by the same `Limits`, worked out each time, so a changed lifetime applies to existing pings; `ApplyLimits` also trims each sender's list to a lower cap at once.
