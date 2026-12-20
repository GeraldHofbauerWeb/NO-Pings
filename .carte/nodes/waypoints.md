---
kind: class
title: Waypoints
summary: Places, deletes and shares waypoints and the follow waypoint, and completes the current waypoint of each route when the own aircraft gets close.
anchors:
  - path: src/Game/Waypoints.cs
    symbol: Waypoints
    lines: [15, 128]
    hash: sha256:5a3e23e5a2576c14
    quote: internal static class Waypoints
tags: [client]
updated: 2026-12-20T01:31:19Z
author: claude
---

## What (0.3.0)
- `PlaceAt(ground)`: an own `Waypoint` ping with the next number and the WP tab's height (metres, or null for GRD), sent through [PingService](../nodes/ping-service.md) to the selected wingmen.
- `ToggleFollow()`: Mod+Select on the own aircraft adds or removes a `Follow` ping on it (it tracks the aircraft, like a target designation).
- `Listed()` (own and selected wingmen's, hidden included) and `Drawn()` (without hidden) feed the WP tab, the map and the HUD.
- `Tick`: four times a second, `RouteState.Advance` for every route with the own aircraft's position and the arrival radius; a reached waypoint plays the ping sound.
- `SendOwnTo(id)`: the own waypoints to a wingman who was just selected or paired.

Waypoints never expire and are cleared with the mission; Unping last and Clear my pings leave them alone.
