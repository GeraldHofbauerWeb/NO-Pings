---
kind: component
title: Friends
summary: "Planned: the player's friends (wingmen): mutual, several, by Steam ID, each with a colour."
tags: [planned, client]
updated: 2026-12-19T21:39:01Z
author: claude
---

## What (planned, phase 2)
A list of Steam IDs in the client's config, so it survives rounds and servers.
- Pairing is mutual: a request goes over the [Steam transport](../nodes/steam-transport.md), and the other player accepts it in the [ping settings](../nodes/ping-settings.md).
- Waypoints and the follow waypoint go only to friends.
- Each friend has a colour. The default is generated from the Steam ID, so it is stable on every client; the player can change it.

## Why
Gerry (2026-12-19): mutual, between rounds, independent of the server, several friends; "default colour per ID", adjustable.
