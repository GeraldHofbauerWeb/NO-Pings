---
kind: class
title: WaypointSelection and WaypointEdit
summary: "Phase 8: the WP list's selected waypoint and the rules of editing it (what the rows show, own-only changes, DELETE and SET CURRENT targets, the height change by id)."
anchors:
  - path: src/Core/WaypointEdit.cs
    symbol: WaypointSelection
    lines: [12, 44]
    hash: sha256:769525867ebc614b
    quote: public sealed class WaypointSelection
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
- `WaypointSelection`: one selected waypoint by (sender, id) or none; `Click` selects or, on the selected row, clears; `Resolve(listed)` gives the newest copy and clears the selection once the waypoint is gone (deleted, cleared).
- `WaypointEdit.View`: no selection gives the values for new waypoints ("New waypoints", the config's height and radius); a selection gives its own height (`WaypointHeights.IndexOf`, -1 for a height of the other unit system) and radius (`RouteState.RadiusOf`, `PanelChoices.RadiusIndex`), editable only when own ("WP3 Seb (read only)" otherwise).
- `WithAltitude`: the waypoint with a new height and the same id, number, position and creation time, so the book replaces it everywhere.
- `DeleteTarget`: the selected own waypoint, else the current own one, nothing for a selected wingman's. `SetCurrentTarget`: the selected one unless it is current (a wingman's too: routes are local).

## 0.8.0
`DeleteTarget` is gone (DELETE became NEXT); `NextOwner` (the selected waypoint's owner, else oneself) and `Check` (the PNG rule for a row's checkmark) are new.
