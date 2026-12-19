---
kind: service
title: Steam transport
summary: "Planned: client-to-client over Steam (SteamNetworkingMessages via Valve's relay), for vanilla servers and wingman pairing."
tags: [planned, network]
updated: 2026-12-19T21:20:07Z
author: claude
---

## What (planned, phases 2 and 5)
- Steamworks.NET's `SteamNetworkingMessages` sends packets between two Steam users through Valve's relay network (Steam Datagram Relay).
- The game already initialises the relay (`SteamNetworkingUtils.InitRelayNetworkAccess`).
- The game server never sees this traffic.

## How
- Teammates' Steam IDs come from `UnitRegistry.playerLookupSteamId`.
- The receiver accepts a session only from known teammates or wingmen, and checks the sender's team before it shows anything.
- Relay-only, so no IP addresses leak.

## Why
It is the only carrier that works on a vanilla server (chat is out: every player would see it). Wingman pairing needs it anyway, because it outlives rounds and servers (Gerry).
