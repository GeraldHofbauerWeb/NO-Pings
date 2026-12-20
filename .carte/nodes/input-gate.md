---
kind: class
title: InputGate and CockpitPickRules
summary: "Pure rules of the controls: map or cockpit context with the refusal reason, and the cockpit pick (100 px, best priority, ground distance along the view ray)."
anchors:
  - path: src/Core/InputGate.cs
    symbol: InputGate
    lines: [33, 54]
    hash: sha256:cecd29b98bec3013
    quote: public static class InputGate
  - path: src/Core/InputGate.cs
    symbol: CockpitPickRules
    lines: [70, 137]
    hash: sha256:1409f9a9c86586be
    quote: public static class CockpitPickRules
tags: [core]
updated: 2026-12-20T22:03:11Z
author: claude
---

## What
- `InputGate.Resolve(InputState)`: typing, chat and the game menu block everything; the open map needs the cursor on the map itself; the cockpit needs a live own aircraft and flight controls. The reason goes to the debug log.
- `Binding.WorksIn` (in [Binding](../nodes/binding.md)): Mouse0/Mouse1 on the map only.
- `CockpitPickRules`: `InRange` (strictly under 100 px, as `FastMath.InRange`), `TryBest` (highest priority, ties keep the first), `FallbackPriority` (the game's formula without a weapon station), `GroundDistance` (terrain hit or sea surface, the nearer, at most 40 km).

**0.4.4:** `CockpitPickRules.PingSnapRadius` (2 % of the screen height, at least 12 px).
