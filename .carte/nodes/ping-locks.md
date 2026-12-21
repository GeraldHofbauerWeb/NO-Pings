---
kind: component
title: PingLocks
summary: "Phase 12: a pinged unit on both HUDs in the game's own lock look, in its side colour; the player's own lock wins."
anchors:
  - path: src/Game/PingLocks.cs
    symbol: PingLocks
    lines: [30, 227]
    hash: sha256:e5d7074240e58abe
    quote: internal static class PingLocks
tags: [client, phase-12]
updated: 2026-12-21T01:33:08Z
author: claude
---

## What (0.10.0, Seb 2026-12-21)
- **Legacy HUD:** for a pinged, known, not-locked unit the marker takes `SelectMarker`'s look without being selected: `targetUnitSpriteFriendly` for a friend, its own `icon` for a hostile (`targetUnitSpriteOld` while outdated), `maximized` on, size `customScale * distanceScale`, then the game's `UpdateColor` (side or wingman colour). A postfix on `UpdateMaximized` keeps it; `UpdateVisibility` + `UpdateColor` give it back.
- **Physical HUD:** `Physical(unit, mode, ref MarkerInput)` from the `SetupMarkerForUnit` postfix sets the selected branch's `iconIndex` (`PhysicalHUDMarkerAtlas.GetSliceIndex`), `baseIconSize`, `isMinimized` 0, `isSelected` 1 and the side colour (linear).
- **Lock wins:** `LockedByPlayer`: `CombatHUD.targetList`, `HUDUnitMarker.selected`, `WeaponManager.CheckIsTarget`.
