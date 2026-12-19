---
kind: service
title: Server transport
summary: "Planned: server pings from the commander out to clients, and copies of player pings in to the server."
tags: [planned, network]
updated: 2026-12-19T21:39:01Z
author: claude
---

## What (planned, phase 4)
It runs only on a server that runs NO-Pings, over one Mirage string message type.
- **Out:** server pings from the Claude commander (mission targets, objectives, accepted requests), sent to each team's modded clients.
- **In:** a copy of every player ping, so the commander and the web map see them.

## How
- The server says hello first; a client sends nothing before that.
- The message is registered without the weaver: `Writer<T>`/`Reader<T>` plus `MessagePacker.RegisterMessage`.
- Payloads stay under about 1100 characters.

## Why
Gerry's split into server pings and player pings. A vanilla server answers an unknown message with `SetError`, then a kick, then "Error Auto Ban", hence: never send first.
