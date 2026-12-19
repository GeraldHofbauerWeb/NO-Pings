---
kind: service
title: Server transport
summary: "Planned: pings through a server that runs NO-Pings, over one Mirage string message."
tags: [planned, network]
updated: 2026-12-19T21:20:07Z
author: claude
---

## What (planned, phase 1)
The server keeps each team's pings and sends them only to that team's modded clients. That makes it authoritative, so no client can fake another team's pings.

## How
- The server says hello first. A client sends nothing until it has heard it.
- The message is registered without the weaver: `Writer<T>`/`Reader<T>` plus `MessagePacker.RegisterMessage`.
- Payloads stay under about 1100 characters.

## Why
A vanilla server answers an unknown message with `SetError`, then a kick, then "Error Auto Ban". Hence the rule: never send first. The mod adds no version tag, because the lobby compares `Application.version`.
