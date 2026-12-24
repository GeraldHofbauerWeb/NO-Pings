---
kind: class
title: PingBook
summary: "The active pings of all players: one list per sender, a cap that drops the oldest, no lifetime for player pings, remove-last, clear, sweep, snapshot."
anchors:
  - path: src/Core/PingBook.cs
    symbol: PingBook
    lines: [31, 271]
    hash: sha256:02bdcef33f3ab049
    quote: public sealed class PingBook
  - path: src/Core/Ping.cs
    symbol: Ping
    lines: [19, 73]
    hash: sha256:c656c429205af903
    quote: public sealed class Ping
tags: [core]
updated: 2026-12-22T15:31:51Z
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

## 0.7.0
The follow kind is not carried (rejected) and has no cap group. A replacement with the same creation time (within 0.5 s) keeps its place, so an edited waypoint is not the newest for the cap; a newer copy of an id moves to the end.

## 0.14.0
`PingLimits.DefaultMaxWaypoints` is 10 (the server model keeps 50).

## 0.14.2-0.14.4
One ping per unit: `Superseded`, `LastMerged`, `OnUnit`, `PingedUnits` (0.14.4, the coordinator).

## 0.15.0 (phase 24)
Phase 24: no player ping on a unit with an active commander target (`Superseded`); a commander target takes over a unit's player pings (`LastMerged`); `CommanderTarget`, `CommanderOn`, `CommanderUnits`.

## 0.17.0 (phase 26)
No player lifetime: `PingLimits` holds only the caps (10 pings, 10 waypoints, fixed); only a server ping with a TTL expires. `ApplyLimits` is gone.
