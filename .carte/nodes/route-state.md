---
kind: class
title: RouteState and waypoint rules
summary: "Unity-free route logic: one current waypoint per owner, done and hidden sets, horizontal arrival radius, WP numbering; plus the height presets, the stale-contact fade and the click-action names."
anchors:
  - path: src/Core/Routes.cs
    symbol: RouteState
    lines: [17, 174]
    hash: sha256:d4070c09fea9f4f4
    quote: public sealed class RouteState
  - path: src/Core/Routes.cs
    symbol: WaypointHeights
    lines: [219, 284]
    hash: sha256:12cdb023150c422f
    quote: public static class WaypointHeights
  - path: src/Core/Routes.cs
    symbol: StaleFade
    lines: [307, 359]
    hash: sha256:72ef19c3a738e662
    quote: public static class StaleFade
  - path: src/Core/Routes.cs
    symbol: ClickActions
    lines: [362, 375]
    hash: sha256:8175a3d1a85f908e
    quote: public static class ClickActions
  - path: src/Core/Routes.cs
    symbol: WingmanColour
    lines: [468, 477]
    hash: sha256:443c32768d7ace57
    quote: public static class WingmanColour
  - path: src/Core/Routes.cs
    symbol: TargetRows
    lines: [521, 526]
    hash: sha256:e4e3c48640a7991d
    quote: public static class TargetRows
tags: [core]
updated: 2026-12-21T14:52:29Z
author: claude
---

## What
- `RouteState`: `Ordered` (by number, then placement), `Current` (the stored one while open, else the next open one after it, else the first open), `Advance` (completes the current one within the radius, horizontally), `MakeCurrent` (reopens), `SetVisible`, `Prune`, `NextNumber` (highest + 1, so WP1 again once all are deleted).
- `WaypointHeights`: GRD and 10k-50k ft or 3k-15k m; `Metres` (index to metres, GRD = null), `ShortLabel`.
- `StaleFade` (0.3.4): `Applies` (enemy, not selected, tracked, not observed, the unit can move), `Moves(UnitKind, vehicleMobile)` (0.3.5), `Progress` (from 4 s after the last sighting over the fade time), `Colour` (HSV blend from the theme red to `#FFD23F`); `ClickActions` (`NOPingsMapClick`, `NOPingsWaypointClick`, map only, fallback mouse buttons 0 and 1).

## Why
Gerry (2026-12-20): only the current waypoint on the HUD, flying near it completes it (1.5 km horizontal, assumption), done ones stay; the receiver's own aircraft drives completion of a shared route. The vanilla `ReachWaypointsObjective.CheckComplete` does the same in 3D within the waypoint's range (50 m default) on the server.

**0.5.0 (phase 6):** `TooltipMode`, `WingmanDisplay` and `WingmanInfo.DisplayFor`/`Shows` (the game's tooltip mode decides), `WingmanColour` (`#00FFFF`, not on selected icons, parse with fallback), `TeamDefault` (reset marker 2), `PanelButtons.Order` `{5, 4, 3}`, `TargetRows` (a hostile row showing "?").

## 0.6.0
`DefaultArrivalRadius` is `PanelChoices.DefaultArrivalRadius`, 2 nm (3704 m); 1.5 km before.

## 0.7.0 (phase 8)
A radius per waypoint by (sender, id): `SetRadius`, `HasRadius`, `RadiusOf(p, fallback)`; `Advance` completes the current waypoint at its own radius, else at the fallback (the receiver's radius for new waypoints); `Prune` and `Clear` forget radii with their waypoints. `WaypointHeights.IndexOf` gives the preset of a height (-1 for none).

## 0.8.0
- `PanelButtons.Plan(fixed)`: PNG 4, WING 5, WP 4, then the next free button within 3 to 5 (phase 10).
- `NextOf`/`Next`: NEXT marks the current waypoint done and makes the next open one in order current; nothing at the last.
- `WaypointHeights.ShortText`: the preset label, else "3k m"/"9.1k m"/"10k ft".
- `DefaultArrivalRadius` is 3 nm (the 1, 3, 5, 8 nm set).

## 0.14.0 (phase 18)
`Ordered` by placement (creation time, then id), not by number; the current pointer is (id, creation time), and "after where it was" / `NextOf` compare placement. `NextNumber` gave way to `WaypointNumbers.Next(own, lastPlaced, out replaced)`: 1 to 10, the first free from the last placed one, all taken = the oldest goes and its number is reused, none left = 1.

## 0.17.0 (phase 26)
`Active(waypoints, self)`: the one active waypoint across all routes, on the route last clicked, then the own one, then a wingman's. `Complete` (DONE) and `Advance` (reached) work on it and also finish the last one; `Next` and `NextOf` are gone, `ClickActions` too.
