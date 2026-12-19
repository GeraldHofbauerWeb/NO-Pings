---
kind: class
title: Binding
summary: "Parses binding texts: modifiers plus a game action, a key or a mouse button, optionally held (\"Alt+Cancel:hold\"); a text may list several, separated by ','."
anchors:
  - path: src/Core/Binding.cs
    symbol: Binding
    lines: [33, 135]
    hash: sha256:ed2310a6ce9fe7ad
    quote: public sealed class Binding
tags: [core]
updated: 2026-12-19T22:55:29Z
author: claude
---

## What
`Binding.Parse("Alt+Cancel:hold", isKeyName)` gives the modifiers, the kind, the trigger and whether it fires on a hold. `Binding.ParseList("Alt+Select, Alt+Mouse0", ...)` splits at ',' and reports invalid entries; the others still count.
- **Kind:** `Mouse0` to `Mouse6` are mouse buttons; a name that `isKeyName` knows (in the game: a `UnityEngine.KeyCode`) is a key; anything else is one of the game's Rewired actions.
- **Hold:** `:hold` fires after the player's press delay; without it, a short press fires.
- **Modifiers:** `ModifiersMatch` demands exactly the bound ones, so Alt+Select does not fire on Ctrl+Alt+Select.
- **Where:** `WorksIn(context)`: Mouse0/Mouse1 (Fire and Free Look in the cockpit) only on the map; everything else on the map and in the cockpit.

## Defaults (Gerry, 2026-12-19 and 2026-12-20)
- `Alt+Select, Alt+Mouse0` pings (Alt+left click only on the map).
- `Alt+Cancel` removes the last ping.
- `Alt+Cancel:hold` clears all your pings.

This mirrors the game: its "Cancel" action (Target Cancel) deselects the last target on a short press and all on a hold (`ExtraUiInput.Update`, `GetButtonTimedPressDown("Cancel", PlayerSettings.pressDelay)`).

## Why
The defaults follow the player's own game bindings; a keyboard key or a mouse button must work too. Unity-free, so it is tested.
