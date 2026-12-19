---
kind: class
title: PingService
summary: "The client's pings: the book, own ping ids, placing and removing own pings, applying received ones, clearing on mission or side change."
anchors:
  - path: src/Game/PingService.cs
    symbol: PingService
    lines: [11, 159]
    hash: sha256:9af34885d578ed54
    quote: internal static class PingService
tags: [client]
updated: 2026-12-19T23:24:10Z
author: claude
---

Anchors now:
  src/Game/PingService.cs PingService: changed 11-147
Relations:
  <- reads cockpit-overlay [cockpit-overlay.reads.ping-service]: The book's snapshot when its revision changed.
  <- reads map-layer [map-layer.reads.ping-service]: The book's snapshot when its revision changed.
  <- calls ping-input [ping-input.calls.ping-service]: Place, unping last, clear all.
  -> publishes steam-transport [ping-service.publishes.steam-transport]: Own pings, removes and clears to the modded teammates.
  -> uses ping-book [ping-service.uses.ping-book]: Holds everyone's active pings.
  <- calls ping-settings [ping-settings.calls.ping-service]: Clear my pings; display toggles re-applied.
  <- calls plugin [plugin.calls.ping-service]: EarlyDriver: mission check and sweep every frame.
  <- configures plugin [plugin.configures.ping-service]: Lifetimes, cap and display toggles.
  <- calls steam-transport [steam-transport.calls.ping-service]: Checked messages from teammates; leavers' pings dropped.

Anchors now:
  src/Game/PingService.cs PingService: changed 11-141
Relations:
  <- reads cockpit-overlay [cockpit-overlay.reads.ping-service]: The book's snapshot when its revision changed.
  <- reads map-layer [map-layer.reads.ping-service]: The book's snapshot when its revision changed.
  <- calls ping-input [ping-input.calls.ping-service]: Place, unping last, clear all.
  -> publishes steam-transport [ping-service.publishes.steam-transport]: Own pings, removes and clears to the modded teammates.
  -> uses ping-book [ping-service.uses.ping-book]: Holds everyone's active pings.
  <- calls ping-settings [ping-settings.calls.ping-service]: Clear my pings; display toggles re-applied.
  <- calls plugin [plugin.calls.ping-service]: EarlyDriver: mission check and sweep every frame.
  <- configures plugin [plugin.configures.ping-service]: Lifetimes, cap and display toggles.
  <- calls steam-transport [steam-transport.calls.ping-service]: Checked messages from teammates; leavers' pings dropped.

## What
- Own pings go into the [PingBook](../nodes/ping-book.md) at once and to the modded teammates; a ping dropped by the cap is announced as a remove.
- Received messages arrive already checked by the [Steam transport](../nodes/steam-transport.md).
- A mission, local player or side change clears everything and resets the transport.
- Expired pings are swept twice a second; a destroyed target's designation is removed on every client by itself.
- Display filter: own pings always show.

`PlaceOwn`, `UnpingLast` and `ClearOwn` report whether something happened (placed, removed, how many cleared), so the input plays a sound only then.

**0.2.2:** `RemoveOwn(id)` removes one own ping from the PNG list and tells the teammates; `ApplyConfig` hands the limits to `PingBook.ApplyLimits`, so lifetimes and cap apply to the pings already there.
