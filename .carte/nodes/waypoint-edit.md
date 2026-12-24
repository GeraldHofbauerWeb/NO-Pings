---
kind: class
title: WaypointEdit
summary: "The rules of editing the active waypoint on the WP tab: what the rows show, own-only changes, the height change by id, whether it is the last placed one."
anchors:
  - path: src/Core/WaypointEdit.cs
    symbol: WaypointEdit
    lines: [62, 117]
    hash: sha256:1462a88ebfef04a6
    quote: public static class WaypointEdit
tags: [core, phase-8]
updated: 2026-12-21T00:54:44Z
author: claude
---

## What (0.7.0, Seb 2026-12-21)
- `WaypointEdit.View`: no selection gives the values for new waypoints ("New waypoints", the config's height and radius); a selection gives its own height (`WaypointHeights.IndexOf`, -1 for a height of the other unit system) and radius (`RouteState.RadiusOf`, `PanelChoices.RadiusIndex`), editable only when own ("WP3 Seb (read only)" otherwise).
- `WithAltitude`: the waypoint with a new height and the same id, number, position and creation time, so the book replaces it everywhere.
- `DeleteTarget`: the selected own waypoint, else the current own one, nothing for a selected wingman's. `SetCurrentTarget`: the selected one unless it is current (a wingman's too: routes are local).

## 0.8.0
`DeleteTarget` is gone (DELETE became NEXT); `NextOwner` (the selected waypoint's owner, else oneself) and `Check` (the PNG rule for a row's checkmark) are new.

## 0.17.0 (phase 26)
`WaypointSelection`, `NextOwner` and `SetCurrentTarget` are gone: the rows show `RouteState.Active`. `IsLastPlaced`: whether an edit also changes the values for new waypoints.
