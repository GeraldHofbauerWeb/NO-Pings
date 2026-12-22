---
kind: component
title: PingLocks
summary: "Phase 12: a pinged unit on both HUDs in the game's own lock look, in its side colour; the player's own lock wins."
anchors:
  - path: src/Game/PingLocks.cs
    symbol: PingLocks
    lines: [38, 577]
    hash: sha256:9b7b8128eb67de88
    quote: internal static class PingLocks
tags: [client, phase-12]
updated: 2026-12-22T15:31:51Z
author: claude
---

## What (0.10.0, Seb 2026-12-21)
- **Legacy HUD:** for a pinged, known, not-locked unit the marker takes `SelectMarker`'s look without being selected: `targetUnitSpriteFriendly` for a friend, its own `icon` for a hostile (`targetUnitSpriteOld` while outdated), `maximized` on, size `customScale * distanceScale`, then the game's `UpdateColor` (side or wingman colour). A postfix on `UpdateMaximized` keeps it; `UpdateVisibility` + `UpdateColor` give it back.
- **Physical HUD:** `Physical(unit, mode, ref MarkerInput)` from the `SetupMarkerForUnit` postfix sets the selected branch's `iconIndex` (`PhysicalHUDMarkerAtlas.GetSliceIndex`), `baseIconSize`, `isMinimized` 0, `isSelected` 1 and the side colour (linear).
- **Lock wins:** `LockedByPlayer`: `CombatHUD.targetList`, `HUDUnitMarker.selected`, `WeaponManager.CheckIsTarget`.

## 0.11.0 (phase 14)
Now the HUD marker colours by `HudColours`: legacy markers painted every frame after the HUD update when pinged (with the flash) or outdated (tracked by a `SetOutdated` postfix), at the game's alpha, left to the game while `flashing` (missile warning), selected or (unpinged) `fresh`; `UpdateColor` back when NO-Pings stops. No sprite swap any more (the unit's own icon, never `targetUnitSpriteFriendly`), the lock's size kept. Physical: the same order in `Physical` (wingman colour included), `isSelected` no longer set, outdated by `IsTargetPositionAccurate(unit, 20)`. Also `PingOn`, `TryMarkerScreen`, `PingColour`, `NormalHudColour`.

## 0.11.1 (phase 15)
The "?" icon: `Question`/`Unquestion` each frame (and after `UpdateMaximized`) for unlocked, full-size outdated enemy aircraft (`OutdatedAirIcon`, `GameAssets.targetUnitSpriteOld`); physical `iconIndex` = `OldSpriteIndex()` (`PhysicalHUDMarkerAtlas.GetSliceIndex`), `isSelected` untouched.

## 0.13.0 (phase 17)
No flash: `HudColours.Pick` without a flash age; a pinged marker is in the ping colour from the first frame. `NormalHudColour` is gone.

## 0.14.1 (phase 19)
Pinged units stay visible: `ForceVisible` (postfix on `HUDUnitMarker.UpdateHidden`: clears `hidden`, own sprite back) and `KeepVisible` each frame (re-runs `UpdateHidden(gearDeployed)` for a pinged marker still hidden and for one whose ping ended); `PhysicalFilter` (transpiler on `PhysicalHUDMarkerManager.LateUpdate`) and `MapPilotFilter` (transpiler and postfix on `UnitMapIcon.UpdateIcon`) swap the game's `isinst Aircraft` / `isinst PilotDismounted` tests for `PassesGearFilter` / `HiddenPilot`.

## 0.14.2-0.14.4
The physical pilot test swap matches `brtrue` and `brtrue.s`, in both loops (0.14.2, the coordinator).

## 0.15.0 (phase 24)
Phase 24: `ColourOf(ping, friendly)`: the commander's lemon for its targets on both HUDs.
