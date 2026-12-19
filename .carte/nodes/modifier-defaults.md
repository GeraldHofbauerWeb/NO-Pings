---
kind: class
title: ModifierDefaults
summary: "Pure rule for the Ping modifier's default keys: add them, skip (bound / removed on purpose), or fall back to the Alt keys; and how Mod is held in each state."
anchors:
  - path: src/Core/ModifierDefaults.cs
    symbol: ModifierDefaults
    lines: [37, 64]
    hash: sha256:121733b426068545
    quote: public static class ModifierDefaults
tags: [core]
updated: 2026-12-19T23:48:45Z
author: claude
---

## What
- `Decide(available, bound, appliedBefore, restore)`: no actions -> fallback; bound anywhere -> skip; defaults given before and not a restore -> respect the unbind; otherwise add.
- `ModHeld(state, alt, action)`: the action alone when bound, added or unbound on purpose; in the fallback (or before Rewired) the Alt keys or the action.
