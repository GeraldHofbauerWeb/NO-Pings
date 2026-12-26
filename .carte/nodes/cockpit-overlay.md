---
kind: component
title: Cockpit overlay
summary: Shows the active pings in the 3D view on an own screen-space canvas, pinned to the screen edge with an arrow when off screen.
anchors:
  - path: src/Game/CockpitOverlay.cs
    symbol: CockpitOverlay
    lines: [33, 588]
    hash: sha256:721c66143006eb9c
    quote: internal static class CockpitOverlay
tags: [client]
updated: 2026-12-22T15:31:52Z
author: claude
---

## What (phase 1, built)
While the map is not maximized: `mainCamera.WorldToScreenPoint(position.ToLocalPosition())`, then [ScreenEdge](../nodes/ping-look.md) pins points off screen or behind the camera to the edge and turns an arrow toward them.
- Each marker shows the sender and the horizontal distance from the own aircraft (else the camera), as [Distance.Label](../nodes/distance.md).
- Ground pings sit just above the terrain, targets at their known 3D position ([PingPositions](../nodes/ping-positions.md)).
- Canvas sorting order -10: above the world, below the game's own HUD texts and menus.

## Why
The game has two HUD modes (legacy canvas and physical 3D). The physical one is GPU-instanced and cannot be extended, so an own overlay covers both.

**0.3.0:** pings only, with the game's distance reading (one unit, no "km / nm"). Waypoints go to the game's objective markers ([WaypointHud](../nodes/waypoint-hud.md)); only when those do not run does this overlay draw the current waypoints, as "WP1 - 2.1nm".

**0.3.1:** off screen a ping gets the game's own target arrow (Gerry: "the vanilla arrow shape", colours kept): sprite, size and pivot of `CombatHUD.targetArrow`, its scale on screen, the text at `targetArrowTail`, placed by `HUDFunctions.PinToScreenEdge` and rotated by the angle minus 90 degrees, as `CombatHUD.UpdateTargetArrow` does. The same pin places the arrow in the physical HUD (`PhysicalHMDCenter`), the unit markers and the airbase markers. The objective pointer (`ObjectiveOverlay`) was not used: it sits at the objective itself whenever it is more than 10 degrees off axis. The mod's chevron and `Core.ScreenEdge` stay as the fallback.

**0.3.3:** the labels (pings, the waypoint fallback, the text at the arrow's tail) use the HUD's text style ([HudText](../nodes/hud-text.md)) in their marker's colour; the label box grows with the font and sits just under the icon. Markers made before the HUD exists are rebuilt once its style and arrow are found.

**0.3.6:** labels modelled on the objective label ([HudText](../nodes/hud-text.md)): one line ("You 7.3nm"), centred 25 px under the icon like the game's, its size read live; full brightness in the player's colour, the lifetime fade only on the icon and the arrow. A waypoint in the fallback uses the game's waypoint sprite; colour by player throughout.

**0.3.9:** shown only in the cockpit view while flying (`GameContext.InCockpitView`: camera mode cockpit, own aircraft alive and on the combat HUD, flight controls on); it had shown in the aircraft selection.

**0.4.0:** server pings show with their label ("Commander" without one) in the server colour; lifetimes per ping (a server ping's TTL).

## 0.8.0 (phase 11)
On screen the name or code above the icon and the range below; a unit ping shows its HUD icon (`hostileIcon`/`friendlyIcon`) half again as big in the HUD's side colour with the frame; off screen one line at the arrow's tail; waypoints unchanged. Hidden pings are not drawn; a marker is rebuilt when its look changes.

## 0.9.0
Markers rebuild on `ColourStore.Signature`; commander markers by kind.

## 0.10.0 (phase 12)
A known unit's ping draws only the label, like `CombatHUD.targetInfo`, centred on the marker, in the HUD side colour, and the arrow off screen; nothing while the player has it locked (the game's lock alone). No frame and no NATO icon of ours on the HUD. Sizes: `HudText.PixelSize` (hmdTextSize or hudTextSize) and `HudText.IconFactor`.

## 0.11.0 (phase 14)
Labels go through `HudLabels` (copies of the game's lock text) while it is there: a unit as `PingLock.LabelText` at the game's marker (`PingLocks.TryMarkerScreen`), a ground ping the same with the sender's name, one line at an edge arrow, one line under an overlay waypoint; a unit ping's label in the ping colour, flashing with the marker. The canvas keeps rings, waypoint icons and arrows; its own labels stand in otherwise.

## 0.11.1
Label ranges through `GameRange` (3D from the own aircraft, none without one), rewritten when the metre changes.

## 0.13.0 (phase 17)
No flash: the label in the ping colour at once. A unit ping's label `PingLines.HudText` with "TGT" / "PNG" above the code (the game's layout kept), at an arrow `PingLines.EdgeText`; no range while the contact is outdated (`GameRange.Accurate`, asked every update; the fallback's text key holds it too).

## 0.14.0 (phase 18)
A locked pinged unit: our marker off, but `PingLines.LockedHudText` through `HudLabels` at the game's marker (`LockedAnchor`: the HUD marker, else the known position's screen point); none off screen.

## 0.14.1 (phase 19)
A known unit's label goes with the game's marker; where the game draws none on screen, our own icon of the unit (in the ping colour) shows.

## 0.15.0 (phase 24)
Phase 24: commander targets in lemon with "CMD PRIO TGT" (also while locked), ranked above player labels in `HudLabels`.

**0.18.1:** a ground ping's ring on the HUD is `Ui.HudRing` (half the line of `Ui.Ring`, same size); map and lists keep `Ui.Ring`.
