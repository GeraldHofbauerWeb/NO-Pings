---
kind: class
title: Server model (Core)
summary: "Unity-free rules of the server path: hello schedule, client link, tombstones, the server's copies per team, the commander's server pings and the PingApi views."
anchors:
  - path: src/Core/ServerModel.cs
    symbol: ServerPeers
    lines: [13, 69]
    hash: sha256:7e363feb4441ac65
    quote: public sealed class ServerPeers
  - path: src/Core/ServerModel.cs
    symbol: ServerCopies
    lines: [146, 344]
    hash: sha256:405d7eb7364040cd
    quote: public sealed class ServerCopies
  - path: src/Core/ServerModel.cs
    symbol: ServerPings
    lines: [347, 418]
    hash: sha256:027c72226adc8cd6
    quote: public sealed class ServerPings
  - path: src/Core/ServerModel.cs
    symbol: ServerViews
    lines: [452, 517]
    hash: sha256:8600adc9058d4939
    quote: public static class ServerViews
tags: [core, server]
updated: 2026-12-21T00:32:53Z
author: claude
---

## What (0.4.0)
- `ServerPeers` (hellos at 0, 2, 5, 15, 45 s; linked on the answer), `ClientLink` (silent until the hello), `Tombstones` (removals and clears remembered 60 s).
- `ServerCopies`: per sender team, name, Team switch, wingmen, current and done waypoints; `Apply` rejects lines for someone else and server-only types; relay flag for team pings; side changes drop the old side's marks; `Links` gives each wingman pair once within a team.
- `ServerPings`: ids, 200 per team, labels cleaned, TTL (0 = until removed), sweep.
- `ServerViews`: the PingApi fields (source and kind names, ids masked positive, sender palette colour or the server colour `#00FF00`).
- `PingWire` lines S, Q, E (server to client) and M, T, V (client to server).

## 0.7.0
`ServerCopies` drops follow copies ("follow waypoints are retired") and keeps radius lines with their waypoint copy (`RadiusOf`; rejected for no such waypoint; not relayed; pruned with the waypoint, on drop, side change and sweep). `WaypointView.Follow` is always false.

## 0.18.0 (phase 29)
`ServerCopies` keeps each sender's colour (`ColourOf`, `ColoursFor` for late joiners) and always relays it; the views report it in its default shade.
