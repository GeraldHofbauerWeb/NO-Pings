---
kind: class
title: HudText
summary: "The game's HUD text style for the cockpit overlay's labels: font, a copy of the material and the size on screen of the legacy HUD's target text."
anchors:
  - path: src/Game/HudText.cs
    symbol: HudText
    lines: [15, 104]
    hash: sha256:648c152e29317e5c
    quote: internal static class HudText
tags: [client]
updated: 2026-12-20T02:07:20Z
author: claude
---

## What (0.3.3)
- Source: `CombatHUD.targetText` (the text the game shows at the off-screen target arrow's tail), else `Climbrate.climbRate` (the climb-rate readout). The physical HUD's texts are 3D `TextMeshPro` with HUD shaders and do not fit a screen canvas.
- Copies the material, so the game's texts stay untouched; sets its face colour to white so a label's own colour shows; if the game's material has no outline, underlay or glow, the copy gets a dark outline.
- `Apply(label, parentScale)`: font, material and the HUD text's pixel size. Without a HUD text: bold, white face, a strong black outline (only on an active text, as `Ui.Text` does).
- Logs once which text it took and the material's outline, underlay and glow.

## Why
Gerry (2026-12-20): "the labels are barely visible"; the HUD's own text reads well over any ground. The 0.3.0 labels used the side panel's font material, whose face colour may dim the label colour.
