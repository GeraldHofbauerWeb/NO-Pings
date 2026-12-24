---
kind: class
title: PingService
summary: "The client's pings: the book, own ping ids, placing and removing own pings, applying received ones, clearing on mission or side change."
anchors:
  - path: src/Game/PingService.cs
    symbol: PingService
    lines: [11, 258]
    hash: sha256:6fcaf415cfa8adb9
    quote: internal static class PingService
tags: [client]
updated: 2026-12-22T15:31:52Z
author: claude
---

## What
- Own pings go into the [PingBook](../nodes/ping-book.md) at once and to the modded teammates; a ping dropped by the cap is announced as a remove.
- Received messages arrive already checked by the [Steam transport](../nodes/steam-transport.md).
- A mission, local player or side change clears everything and resets the transport.
- Expired pings are swept twice a second; a destroyed target's designation is removed on every client by itself.
- Display filter: own pings always show.

`PlaceOwn`, `UnpingLast` and `ClearOwn` report whether something happened (placed, removed, how many cleared), so the input plays a sound only then.

**0.2.2:** `RemoveOwn(id)` removes one own ping from the PNG list and tells the teammates; `ApplyConfig` hands the limits to `PingBook.ApplyLimits`, so lifetimes and cap apply to the pings already there.

**0.3.0:** `Receivers(category)` by [ShareRules](../nodes/wingman-store.md): pings to the team while "Team" is on, else to the selected wingmen; waypoints only to the selected wingmen. Waypoints are accepted only from wingmen; `X` clears a sender's waypoints; Clear clears pings only. A resend after a hello carries what that teammate may get.

**0.4.0:** own pings, removals and clears also go to a linked server (`ServerClient.Copy`); Steam removals and clears feed the tombstones; server pings live in the book under `PingRules.ServerSender`.

## 0.6.0
`ApplyConfig` gives the book one lifetime for both kinds (`Pings.Lifetime`, decision 60).

## 0.7.0
`OwnPingsFor` adds each waypoint's radius line after it; `OnRemote` drops a follow waypoint (debug) and hands radius lines to `Waypoints.OnRadius`.

## 0.8.0
`Hidden` (`PingVisibility`, the PNG list's unticked pings, pruned with the book, cleared with a mission) and `Drawn` (what the map and the HUD draw).

## 0.11.0
`Flash` (a `FlashClock`) and `FlashAge(p)`; pruned with the book's revision.

## 0.13.0
`Flash` / `FlashAge` removed with the fresh-ping flash.

## 0.14.2-0.14.4
`PlaceOwn` refreshes the views after placing (0.14.4, the coordinator).

## 0.15.0 (phase 24)
Phase 24: `PlaceOwn` adds no player ping on a commander target.

## 0.17.0 (phase 26)
`DropDestroyed` every half second takes out pings on destroyed units, drawn or not. `SendOwnTo` gives a new or newly selected wingman the pings already placed as well as the waypoints; `SendOwnToTeam` does so when team sharing goes on.

## 0.17.1 (phase 27)
`ClearAll`: the own pings removed for everyone, the other players' hidden here (`PingVisibility.HideOthers`). `ApplyConfig` and the display switches are gone.
