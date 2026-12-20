---
kind: class
title: ServerClient
summary: "The client half of the server path: silent until the server's hello, then copies of the own marks to the server; shows server pings and relayed team pings."
anchors:
  - path: src/Game/ServerClient.cs
    symbol: ServerClient
    lines: [20, 216]
    hash: sha256:678cd9d4ee84f4ec
    quote: internal static class ServerClient
tags: [client, network]
updated: 2026-12-20T22:03:12Z
author: claude
---

## What (0.4.0)
- Registers a handler on `NetworkClient.MessageHandler`; sends nothing before the hello (`ClientLink`), because a vanilla server kicks and bans for unknown messages.
- After the hello: the answer and a full copy (own pings and waypoints, wingman list, Team switch, route state), then every change (`PingService` calls `Copy` where it sends over Steam; state lines once a second when changed). A new mission or side sends the answer again, so the server resyncs.
- From the server: `S`/`Q`/`E` server pings into the book (sender `PingRules.ServerSender`, shown under their source toggle in the server colour with their label); relayed `P`/`R`/`C` of teammates, deduplicated by (sender, id) and `Tombstones`.
- On disconnect: unlinked, server pings cleared.

**0.4.1:** a repeated hello is answered again with the full copy (the server repeats it only while it has no answer, e.g. when the first came before the player object existed).
