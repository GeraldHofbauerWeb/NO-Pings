---
kind: service
title: Server path (ServerHub)
summary: "The server half: one Mirage string message; the server says hello first, linked clients send copies of their own marks, the server keeps them per team, sends the commander's server pings and relays team pings."
anchors:
  - path: src/Server/ServerHub.cs
    symbol: ServerHub
    lines: [25, 344]
    hash: sha256:32d908431959ab6a
    quote: internal static class ServerHub
  - path: src/Server/MirageLine.cs
    symbol: MirageLine
    lines: [18, 55]
    hash: sha256:b899d98cda49e9ea
    quote: internal static class MirageLine
tags: [server, network]
updated: 2026-12-20T22:03:12Z
author: claude
---

## What (0.4.0, verified in the 0.35 IL)
- **Carrier:** [MirageLine](../nodes/server-model.md): `NOPingsLine` with a hand-set serializer (`Writer<T>.Write`/`Reader<T>.Read`), `MessagePacker.RegisterMessage<T>()` (id clash -> off). Handler on `NetworkServer.MessageHandler` (authenticated only), sends with `INetworkPlayer.Send`; the player via `PlayerHelper.TryGetPlayer`, his team from `Player.HQ`.
- **Hello:** to every authenticated connection after 0, 2, 5, 15, 45 s until answered (`ServerPeers`). Vanilla clients only log it: `NetworkClient.Connect` gives its server connection no error limit, so `SetError` does nothing there.
- **In:** copies (`ServerCopies`), sender checked against the connection's player, 120-line burst per connection; a side change drops his copies and resyncs him, a new mission clears all.
- **Out:** server pings (`ServerPings`) to the team's linked clients; team pings of team-sharing senders relayed to their teammates; the team's full state on the hello's answer.
- Runs on dedicated servers (headless) and hosts; PingApi is its face.

A linked client whose side changes to a known team (also his first one after spectating) gets that team's state; copies are dropped only for a known old team.

**0.4.1:** accepted copies are logged (debug) with their type, counts and whether they were relayed.

## 0.18.0 (phase 29)
`Resync` sends the teammates' player colours; pings and waypoints in PingApi carry the chosen one.
