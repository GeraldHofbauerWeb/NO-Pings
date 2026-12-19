---
kind: class
title: Binding
summary: 'Parses a binding text: modifiers plus a game action, a key or a mouse button ("Alt+Select").'
anchors:
  - path: src/Core/Binding.cs
    symbol: Binding
    lines: [31, 93]
    hash: sha256:4640df78a1b9816f
    quote: public sealed class Binding
tags: [core]
updated: 2026-12-19T21:51:09Z
author: claude
---

## What
`Binding.Parse("Alt+Select", isKeyName)` gives the modifiers, the kind (game action, key or mouse button) and the trigger.
- `Mouse0` to `Mouse6` are mouse buttons.
- A name that `isKeyName` knows (in the game: a `UnityEngine.KeyCode`) is a key.
- Anything else is one of the game's Rewired actions; spaces are allowed.

`ModifiersMatch` demands exactly the bound modifiers, so Alt+Select does not fire on Ctrl+Alt+Select.

## Why
Gerry (2026-12-19): by default `Alt` plus the game's select and deselect actions, so the pings follow the player's own game bindings; a keyboard key or a mouse button must work too. One text per action keeps that in one config line. Unity-free, so it is tested.
