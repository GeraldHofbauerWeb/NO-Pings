---
kind: interface
title: PingApi
summary: "Planned: public static API on the server side that NO-Commander calls."
tags: [planned, api]
updated: 2026-12-19T21:20:07Z
author: claude
---

## What (planned, phase 4)
Members:
- `ApiVersion`;
- `Place(hq, position, unit, kind, label, source, ttl)`, `Remove(id)`;
- `Snapshot(hq)`, `Waypoints`, `Wingmen`;
- `Placed`/`Removed` events.

## Why
NO-Commander links to it through a soft dependency and one adapter class. Without NO-Pings installed, its types are never loaded. That is sturdier than GCR's reflection, which failed silently.
