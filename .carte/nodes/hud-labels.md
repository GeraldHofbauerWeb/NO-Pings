---
kind: class
title: HudLabels
summary: Cockpit ping labels as pooled copies of the game's own lock text on its HUD (legacy CombatHUD.targetInfo, physical PhysicalHMDCenter.targetInfo), with 2e.
anchors:
  - path: src/Game/HudLabels.cs
    symbol: HudLabels
    lines: [23, 212]
    hash: sha256:af34df75b07e5d5a
    quote: internal static class HudLabels
tags: [client, phase-14]
updated: 2026-12-22T15:31:52Z
author: claude
---

## What (0.11.0, Seb 2026-12-21, 2a and 2e)
- `Begin` finds the lock text of the HUD in use (HudText.PhysicalHud); `Add(screen, text, colour, created)`; `End(cam)` applies `LabelSpread` and places the copies: legacy `transform.position` at the screen point, physical `localPosition = CameraHelper.ScreenToCollimatedLocal(cam, screen, PhysicalHUDRoot.i.CollimationDistance)`.
- Every frame the copies take the game text's size, font, material, alignment and style, so the text-size setting applies; rich text off (names).
- `ScreenSize(cam)`: the label's pixel size (legacy fontSize x lossy scale; physical projected), for the 2e area and the edge clamp. `Hide` when the overlay is off.

## 0.15.0 (phase 24)
Phase 24: `Add(..., rank)`.
