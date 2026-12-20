---
kind: class
title: RouteState and waypoint rules
summary: "Unity-free route logic: one current waypoint per owner, done and hidden sets, horizontal arrival radius, WP numbering; plus the height presets, the stale-contact fade and the click-action names."
anchors:
  - path: src/Core/Routes.cs
    symbol: RouteState
    lines: [15, 120]
    hash: sha256:c36544fa646b7c3b
    quote: public sealed class RouteState
  - path: src/Core/Routes.cs
    symbol: WaypointHeights
    lines: [127, 161]
    hash: sha256:5dafccf2fae9db16
    quote: public static class WaypointHeights
  - path: src/Core/Routes.cs
    symbol: StaleFade
    lines: [184, 236]
    hash: sha256:72ef19c3a738e662
    quote: public static class StaleFade
  - path: src/Core/Routes.cs
    symbol: ClickActions
    lines: [239, 252]
    hash: sha256:8175a3d1a85f908e
    quote: public static class ClickActions
  - path: src/Core/Routes.cs
    symbol: WingmanColour
    lines: [308, 317]
    hash: sha256:443c32768d7ace57
    quote: public static class WingmanColour
  - path: src/Core/Routes.cs
    symbol: TargetRows
    lines: [347, 352]
    hash: sha256:e4e3c48640a7991d
    quote: public static class TargetRows
tags: [core]
updated: 2026-12-20T23:07:09Z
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
