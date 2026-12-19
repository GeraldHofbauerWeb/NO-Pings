---
kind: class
title: PingService
summary: "The client's pings: the book, own ping ids, placing and removing own pings, applying received ones, clearing on mission or side change."
anchors:
  - path: src/Game/PingService.cs
    symbol: PingService
    lines: [11, 141]
    hash: sha256:0f32857be775349d
    quote: internal static class PingService
tags: [client]
updated: 2026-12-19T22:26:13Z
author: claude
---

## What
- Own pings go into the [PingBook](../nodes/ping-book.md) at once and to the modded teammates; a ping dropped by the cap is announced as a remove.
- Received messages arrive already checked by the [Steam transport](../nodes/steam-transport.md).
- A mission, local player or side change clears everything and resets the transport.
- Expired pings are swept twice a second; a destroyed target's designation is removed on every client by itself.
- Display filter: own pings always show.
