---
kind: class
title: PanelChoices
summary: The arrival radii of the WP tab's segmented row, snapping and the migration of older values.
anchors:
  - path: src/Core/PanelChoices.cs
    symbol: PanelChoices
    lines: [14, 94]
    hash: sha256:7cceeac0c80aacbb
    quote: public static class PanelChoices
tags: [core, phase-7]
updated: 2026-12-21T00:54:44Z
author: claude
---

## What (Seb, 2026-12-20)
- Lifetime 15, 30, 60, 300 s (30 s), one for ground pings and target designations; labels 15S 30S 1M 5M.
- Pings per player 1, 3, 5, 10 (5).
- Arrival radius 0.5, 1, 2, 3 nm = 926, 1852, 3704, 5556 m (2 nm); labels "0.5NM" or, metric, "0.9KM" (one decimal).
- `NearestIndex`/`Snap`: nearest value, on a tie the smaller; NaN gives the first.
- `MigrateLifetime(ground, target)`: both at the old defaults (90/300 s) gives 30 s, else the changed one (ground first), snapped. `MigrateArrivalRadius`: the old 1500 m gives 2 nm, others snap.

## 0.7.0
`RadiusIndex(metres)`: the offered radius a waypoint's radius is (within 1 m), else -1, for the WP tab's lit button.

## 0.8.0
Arrival radii 1, 3, 5, 8 nm (1852, 5556, 9260, 14816 m), default 3 nm; `MigrateArrivalRadius` gives the old defaults (1.5 km, 2 nm) the new default and snaps the rest (ConfigVersion 6).

## 0.17.0 (phase 26)
Only the arrival radii are left; the lifetime and pings-per-player sets and their migrations are gone.
