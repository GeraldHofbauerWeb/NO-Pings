---
kind: test
title: Core tests
summary: "xunit tests of the Unity-free core: rules, distance, bindings, ping book and limits, wire (pings, waypoints, wingman lines), press tracker, roster, look, contexts, cockpit pick, ping list and steppers, wingmen, routes, heights, the WP list, the clear button, the stale fade, player colours (394 tests)."
anchors:
  - path: tests/CoreTests.cs
  - path: tests/BindingTests.cs
  - path: tests/PingBookTests.cs
  - path: tests/WireTests.cs
  - path: tests/PressTrackerTests.cs
  - path: tests/RosterTests.cs
  - path: tests/LookTests.cs
  - path: tests/ContextTests.cs
  - path: tests/TabTests.cs
  - path: tests/WingmenTests.cs
  - path: tests/RouteTests.cs
  - path: tests/ServerTests.cs
tags: [test]
updated: 2026-12-21T01:33:09Z
author: claude
---

## What
Run with `scripts/build.sh` (through lowcpu). They need no game files, so CI can run them later.

## 0.6.0
422 tests. `PanelChoicesTests` (value sets, defaults in their sets, snapping with ties, the lifetime, radius and per-player migrations, km/nm labels) replace the stepper tests.

## 0.7.0
474 tests. `EditTests.cs` (selection, edit view, own-only, height replace by id, DELETE and SET CURRENT targets, per-waypoint radius and auto-complete, the radius receive rule), wire tests for `D` and the old `L`, server-copy tests for radius and follow, the book's edit-in-place; the follow tests are gone.

## 0.8.0
516 tests: `LookPhase11Tests.cs` (unit ping kinds, friend or foe, layouts, code fallback, frame colours in Lab, hide vs remove, NEXT, height text), the button plan, the new radius set and migration, the WP checkmark and NEXT owner.

## 0.9.0
549 tests: `ColourTests.cs` (slots, names, defaults, commander by source, the derived outdated default, JSON round trip, broken files, hex parsing, file naming, JSON-only writing, the wingman migration and install defaults).

## 0.10.0
587 tests: `LockTests.cs` (lock wins, the targetInfo label, the HUD size rules, the side-colour default, the row tint, the sharing line, two-line labels, the map pick rule).

## 0.17.0 (phase 26)
`Phase26Tests.cs`: one active waypoint, map-only waypoints, default keys, old click bindings; the lifetime tests became never-expire tests.
