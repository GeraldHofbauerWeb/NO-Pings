---
kind: class
title: HudText
summary: "The game's HUD text style for the cockpit overlay's labels, modelled on the objective label: font, style, weight, a copy of the material and the size of ObjectiveOverlay.objectiveInfo."
anchors:
  - path: src/Game/HudText.cs
    symbol: HudText
    lines: [19, 311]
    hash: sha256:a9bd94e6ad88932a
    quote: internal static class HudText
tags: [client]
updated: 2026-12-21T01:33:08Z
author: claude
---

## What (0.3.6)
- Source: the objective overlay prefab's `objectiveInfo` (`CombatHUD.objectiveOverlay.overlayPrefab`), the label the game shows as "Capture Airstrip 9.1nm"; else `CombatHUD.targetText`, else `Climbrate.climbRate` (then bold).
- Copies font, `fontStyle`, `fontWeight` and the material (a copy, so the game's texts stay untouched) with a white face and black outline, glow and underlay colours, so a label shows its player's colour at full brightness.
- Size: `(int) PlayerSettings.overlayTextSize` (what `ObjectiveOverlay.UpdateOverlay` sets) in the objective overlays' icon layer scale, read live.
- Logs the source object, fontStyle, fontWeight, font, material, shader, the game's face/dilate/outline/glow/underlay and the size.

## Why
Gerry (2026-12-20): the labels were "barely visible" (0.3.3), then still smaller and dimmer than the objective label (0.3.6); he asked whether bold, so the style is copied rather than guessed.

**0.3.8:** the objective label's material is additive ("Brass Mono Regular Thicker Additive", shader "TextMeshPro/Distance Field Additive", face #FFFFFFFA, dilate -0.08, no outline): additive text only adds light and vanished over bright ground. Now drawn with an alpha-blended distance-field material (the font's own, else the game's material on "TextMeshPro/Distance Field"), the preset's dilate plus half the outline width, a black outline (0.22) and a soft dark underlay. The label is not bold (fontStyle Normal).

**0.3.9:** the copy carried the additive preset's shader ratios (`_ScaleRatio_A` ...); with the new outline the glyphs came out dark with a coloured rim. Now `RATIOS_OFF` is cleared and `ShaderUtilities.UpdateShaderRatios` recomputes them; outline 0.18, underlay dilate 0.2. The log line lists the material before and after (face, dilate, outline, softness, ratios, underlay, keywords).

**0.3.10:** Brass Mono is a thin face; the centred outline ate the stroke. Now face dilate 0.3 plus the preset's `_WeightNormal`/`_WeightBold`, a fine black outline (0.09) and a soft dark shadow (black 0.5, dilate 0.3, softness 0.6, offset 0.35/-0.35). The log adds weights, gradient scale, atlas padding, point size (read by reflection: `FaceInfo.pointSize` is an int in the compile reference and a float in the game's Unity 6) and an estimate of stroke growth and outline band in pixels.

## 0.10.0
`PixelSize` follows the game's HUD text setting (`HudSizes.TextSize`: hmdTextSize on the legacy HUD, hudTextSize on the physical one) instead of overlayTextSize; `IconFactor` and `PhysicalHud` are new.
