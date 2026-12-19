---
kind: component
title: Wingman store
summary: "Planned: the player's wingmen (\"friends\"), by Steam ID, mutual and kept across rounds."
tags: [planned, client]
updated: 2026-12-19T21:20:07Z
author: claude
---

## What (planned, phase 2)
A list of Steam IDs in the client's config, so it survives rounds and servers.
- Pairing is mutual: a request goes over the [Steam transport](../nodes/steam-transport.md), and the other player confirms.
- Several wingmen at once.
- Waypoints and the follow waypoint go only to them.

## Why
Gerry (2026-12-19): mutual, between rounds, independent of the server, several friends.
