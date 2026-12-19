---
kind: class
title: ChordTracker
summary: "Short versus hold per chord: armed at the press, short on release only if the hold did not fire, the hold once at the press delay; owned until one update after release."
anchors:
  - path: src/Core/PressTracker.cs
    symbol: ChordTracker
    lines: [32, 94]
    hash: sha256:7a1e0edf7623cbb8
    quote: public sealed class ChordTracker
tags: [core]
updated: 2026-12-19T22:26:13Z
author: claude
---

## What
`BindingSet.Build` groups the bindings by chord (modifiers plus trigger), so `Alt+Cancel` and `Alt+Cancel:hold` share one tracker; a conflict keeps the first and warns.
- With a hold partner, short fires on release; without one, on the press (like the game's Select).
- `Owned` is true from the press until the update after the release, so game code that reacts to the release later in the same frame is still suppressed.

## Why
Mirrors the game's Cancel (deselect last on release, deselect all on a timed press). Pure, so tested.
