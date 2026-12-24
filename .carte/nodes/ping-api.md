---
kind: class
title: PingApi
summary: "NO-Pings on the server for NO-Commander: server pings per team, snapshots of pings, waypoints and wingman pairs, and events for player pings (ApiVersion 1)."
anchors:
  - path: src/Api/PingApi.cs
    symbol: PingApi
    lines: [124, 190]
    hash: sha256:d7757000bc2fd2e2
    quote: public static class PingApi
tags: [server, api]
updated: 2026-12-21T00:32:53Z
author: claude
---

## What (0.4.0)
`NOPings.Api.PingApi`, server side, main thread only; never throws into the caller (empty lists, 0, false):
- `ServerActive`; `PlaceServerPing(team, ServerPingKind, at, unit, label, ttlSeconds)` -> id or 0, `RemoveServerPing(id)`, `ClearServerPings(team, kind)`.
- `Pings(team)`, `Waypoints(team)`, `Wingmen(team)` (null = all teams) as immutable `PingInfo`, `WaypointInfo`, `WingmanLink` (no Unity types; ids, faction name, source/kind names, metres, Steam ids and names, ages, remaining (-1 none), colours).
- Events `PlayerPingPlaced`, `PlayerPingRemoved` when a client's copy arrives or goes (removed, cleared, expired, sender left or changed sides).

## Why
Gerry (2026-12-20): this session builds both halves; the NO-Commander agent codes against this contract, committed first (ab49249). Seb's open points (early tick, /ffe pinged, round log, AARs) stay out.

## 0.7.0
`WaypointInfo.Follow` stays in v1 and is always false (follow waypoints retired); no API change, NO-Commander needs none.

## 0.17.0 (phase 26)
Player pings have `RemainingSeconds` -1 (until removed). The server half drops its copies on destroyed units itself (`ServerCopies.DropTargets`), raising `PlayerPingRemoved`.
