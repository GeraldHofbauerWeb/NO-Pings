---
kind: class
title: HudText
summary: "The game's HUD text style for the cockpit overlay's labels, modelled on the objective label: font, style, weight, a copy of the material and the size of ObjectiveOverlay.objectiveInfo."
anchors:
  - path: src/Game/HudText.cs
    symbol: HudText
    lines: [19, 180]
    hash: sha256:4ba1a3d817243a78
    quote: internal static class HudText
tags: [client]
updated: 2026-12-20T02:46:47Z
author: claude
---

## What (0.3.6)
- Source: the objective overlay prefab's `objectiveInfo` (`CombatHUD.objectiveOverlay.overlayPrefab`), the label the game shows as "Capture Airstrip 9.1nm"; else `CombatHUD.targetText`, else `Climbrate.climbRate` (then bold).
- Copies font, `fontStyle`, `fontWeight` and the material (a copy, so the game's texts stay untouched) with a white face and black outline, glow and underlay colours, so a label shows its player's colour at full brightness.
- Size: `(int) PlayerSettings.overlayTextSize` (what `ObjectiveOverlay.UpdateOverlay` sets) in the objective overlays' icon layer scale, read live.
- Logs the source object, fontStyle, fontWeight, font, material, shader, the game's face/dilate/outline/glow/underlay and the size.

## Why
Gerry (2026-12-20): the labels were "barely visible" (0.3.3), then still smaller and dimmer than the objective label (0.3.6); he asked whether bold, so the style is copied rather than guessed.
