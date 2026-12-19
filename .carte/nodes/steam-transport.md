---
kind: service
title: Steam transport
summary: "Planned: carries all player pings and friend requests, client to client over Steam's relay, on every server."
tags: [planned, network]
updated: 2026-12-19T21:39:01Z
author: claude
---

## What (planned, phases 1-2)
This transport carries player pings, waypoints and friend requests.
- Steamworks.NET's `SteamNetworkingMessages` sends packets between two Steam users through Valve's relay network (Steam Datagram Relay).
- Addresses are Steam IDs, so there is no port forwarding and no IP exposure.
- The game already initialises the relay (`SteamNetworkingUtils.InitRelayNetworkAccess`).

## How
- Teammates' Steam IDs come from `UnitRegistry.playerLookupSteamId`.
- The receiver accepts sessions only from teammates and friends, and checks the sender's team before it shows a ping.
- Relay-only.
- Steam keeps no messages, so a friend request only arrives while the other player runs the game.

## Why
Gerry (2026-12-19): player pings come "over Valve" from other players, on any server. Chat is no carrier, because every player would see it. The game server never sees this traffic, so a vanilla server cannot kick anyone for it.
