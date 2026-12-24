---
kind: class
title: Waypoints
summary: "Own waypoints and routes on this client: placing at the chosen height and radius, editing the selected one (height, radius), deleting and clearing, completing each at its own radius, sending waypoints and radius lines to the selected wingmen."
anchors:
  - path: src/Game/Waypoints.cs
    symbol: Waypoints
    lines: [19, 251]
    hash: sha256:f1e1f5abb7d7959f
    quote: internal static class Waypoints
tags: [client]
updated: 2026-12-21T14:52:29Z
author: claude
---

## What (0.3.0)
- `PlaceAt(ground)`: an own `Waypoint` ping with the next number and the WP tab's height (metres, or null for GRD), sent through [PingService](../nodes/ping-service.md) to the selected wingmen.
- `ToggleFollow()`: Mod+Select on the own aircraft adds or removes a `Follow` ping on it (it tracks the aircraft, like a target designation).
- `Listed()` (own and selected wingmen's, hidden included) and `Drawn()` (without hidden) feed the WP tab, the map and the HUD.
- `Tick`: four times a second, `RouteState.Advance` for every route with the own aircraft's position and the arrival radius; a reached waypoint plays the ping sound.
- `SendOwnTo(id)`: the own waypoints to a wingman who was just selected or paired.

Waypoints never expire and are cleared with the mission; Unping last and Clear my pings leave them alone.

**0.3.2:** `OwnCounts`, `RemoveDone`, `RemoveAllOwn` for the clear button; each removal goes through `PingService.RemoveOwn`, so it reaches the wingmen like a single delete.

## 0.7.0
- **Phase 8:** `Selection` (cleared after placing and on a new mission); `SetHeight` sends the waypoint again with the same id (`PingService.AddOwn`, replaced everywhere); `SetRadius` and `PlaceAt` set the waypoint's own radius and send the `D` line to the wingmen and the server; `RadiusLine` for the hello resend, `SendOwnTo` and the server copy; `OnRadius` takes a wingman's radius for his waypoint (`ShareRules.RejectRadius`); `Tick` completes each waypoint at its own radius, else `NewRadius` (the config).
- **Phase 9:** `ToggleFollow` and its messages are gone; a first-tick guard removes an own follow waypoint (never there in practice: the book is not kept across game starts).

## 0.8.0
`Next(owner)` for NEXT; heights through `WaypointHeights.ShortText`.

## 0.14.0 (phase 18)
`PlaceAt` numbers by `WaypointNumbers` (remembers the last placed number, reset with the route); with all 10 taken the oldest is removed first (`PingService.RemoveOwn`, sent everywhere).

## 0.17.0 (phase 26)
`Active`, `MakeActive`, `Done` replace the current per owner, SET CURRENT and NEXT. An edit to the last placed waypoint also sets the values for new ones.
