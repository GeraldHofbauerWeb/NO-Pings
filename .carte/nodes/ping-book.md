---
kind: class
title: PingBook
summary: "The active pings of all players: one list per sender, a cap that drops the oldest, a lifetime per kind, remove-last, clear, sweep, snapshot."
anchors:
  - path: src/Core/PingBook.cs
    symbol: PingBook
    lines: [25, 189]
    hash: sha256:66cd3e6567897688
    quote: public sealed class PingBook
  - path: src/Core/Ping.cs
    symbol: Ping
    lines: [19, 73]
    hash: sha256:4a10e6c89c37a3b1
    quote: public sealed class Ping
tags: [core]
updated: 2026-12-20T03:39:40Z
author: claude
---

## What
- `Add` replaces a ping with the same sender and id, rejects kinds not carried in phase 1 and pings already expired by their age.
- At most `MaxPerSender` per sender; the oldest goes.
- `RemoveLast`, `Remove`, `Clear`, `ClearAll`, `Sweep(now)`, `Snapshot(now)`.
- `Revision` counts changes, so views rebuild only then.

`PingLimits` holds the assumed defaults: ground 90 s, target 300 s, 5 per player, clamped.

**One lifetime per kind (2026-12-20):** every ping on a client, own ones included, expires by the same `Limits`, worked out each time, so a changed lifetime applies to existing pings; `ApplyLimits` also trims each sender's list to a lower cap at once.

**0.3.0:** two categories. Waypoints (`Waypoint`, `Follow`) never expire and have their own caps (12 waypoints, 1 follow per sender); `RemoveLast` and the ping list take pings only; `Clear(sender, category)`, `Snapshot(now, category)`.

**0.4.0:** server pings (`Ping.IsServer`) expire by their own TTL (0 = until removed) and are exempt from the player cap (200 at most).
