---
kind: service
title: Steam transport
summary: Player pings between modded teammates over SteamNetworkingMessages, on every server; never through the game server.
anchors:
  - path: src/Game/SteamTransport.cs
    symbol: SteamTransport
    lines: [20, 298]
    hash: sha256:ba0b296ee2dd7131
    quote: internal static class SteamTransport
tags: [network]
updated: 2026-12-19T22:26:13Z
author: claude
---

## What (phase 1, built)
`SteamNetworkingMessages` (Steamworks.NET, interface 002) on channel `0x4E4F50` ("NOP"). The game itself uses no `SteamNetworkingMessages`; its server link is `SteamNetworkingSockets.ConnectP2P`.
- **Discovery:** every teammate (`UnitRegistry.playerLookupSteamId`, same HQ) gets a hello after 0, 3, 7, 20 and 60 s ([PeerRoster](../nodes/peer-roster.md)); whoever answers with a hello-ack, or says hello himself, runs the mod and gets the own active pings.
- **Sessions:** a session request is accepted only from a player in the current match on our side, checked live.
- **Receive:** polled each frame; every message is checked again: current teammate, rate limit, strict [PingWire](../nodes/ping-wire.md) decode, and the payload sender must be the Steam sender.
- **Send:** reliable, to the modded teammates only.
- **Lifecycle:** leavers' pings go and our channel with them is closed; a mission or side change closes all and starts over.

## IP exposure
Neither the game nor the mod sets Steam networking config, so Steam's default applies ("use the player's Steam setting" for ICE). With `DebugOutput` on, the log says per teammate whether the session is relayed or direct.

## Why
Gerry (2026-12-19): player pings "over Valve", on any server. A vanilla server never sees this traffic, so nobody can be kicked for it. Global Steam config stays untouched because it would also change the game's own server connection.
