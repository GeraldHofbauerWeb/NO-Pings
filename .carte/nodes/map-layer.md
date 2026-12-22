---
kind: component
title: Map layer
summary: "Draws the active pings on the maximized map: markers under DynamicMap.iconLayer with the sender's name, a pulse and a fade."
anchors:
  - path: src/Game/MapLayer.cs
    symbol: MapLayer
    lines: [36, 507]
    hash: sha256:0ac90ca66e152590
    quote: internal static class MapLayer
tags: [client]
updated: 2026-12-22T15:31:52Z
author: claude
---

## What (phase 1, built)
One container under `DynamicMap.iconLayer` with a marker per ping, placed like the game places unit icons (`UnitMapIcon.UpdateIcon`: `(x, z, 0) * mapDisplayFactor`).
- Size is compensated each frame by the icon layer's scale, so markers stay the same on screen at every zoom.
- Ground pings: a ring in the friendly map blue `#2AA3FF`; target designations: a diamond in `#FFEE2F`.
- A label with the sender's name ("You" for own pings), a pulse when new, a fade with age ([PingLook](../nodes/ping-look.md)).
- Targets follow the unit's known position ([PingPositions](../nodes/ping-positions.md)).
- Kept drawn above unit icons (moved to the last sibling twice a second).

## Why
`DynamicMap.ClearMap` only removes MapIcons (0.35 IL), so the container survives a side change; a new map is noticed each frame and the container rebuilt. The game's `MapControls` stays untouched (it changed in 0.35). The measuring line (phase 3) will live here too.

**0.3.0:** pings only; waypoints are drawn by [WaypointMap](../nodes/waypoint-map.md).

**0.3.6:** on the minimap too: in the same icon layer (the game moves the map into the HUD's anchor and turns it heading-up), upright, sized relative to the maximized map by the map's scale without the zoom (`MapBase`: iconLayer's lossy scale / mapImage.localScale), 0.6 until the maximized map was measured; no labels there. Colour = the sender's player colour; markers are rebuilt when a colour changes.

**0.3.8:** labels are a copy of the waypoint labels' UI Text (the objective marker's `objName`, `WaypointMap.LabelTemplate`) at their size on screen (scale `MapBase / size`), in the owner's colour with a dark outline; the lifetime fade dims ring and dot only. Until the template is known, the mod's bold text; markers are rebuilt once it is.

**0.4.0:** server pings with their label in the server colour; lifetimes per ping.

## 0.8.0 (phase 11)
Labels like the target lock: the name or code above, the range below (maximized map). A known unit ping is a thick orange or blue frame around the game's own map icon of the unit (`DynamicMap.iconLookup`, at its world position, its size times 1.35), or around the mod's NATO icon while the map shows none; an unknown unit keeps the diamond. Hidden pings (`PingService.Drawn`) are not drawn; a marker is rebuilt when its look changes.

## 0.9.0
Markers rebuild on `ColourStore.Signature` (a player's colour pick or the colour menu); a commander marker takes its kind's colour (`Wingmen.ColourOf(Ping)`).

## 0.11.0 (phase 14)
A unit ping's frame and labels in the ping colour, flashing twice between the unit's map colour (or the wingman's) and the ping colour when fresh; `Spread` hides the labels of older pings crowding a newer one's (`LabelSpread`, in the map canvas's world units).

## 0.11.1
The range label through `GameRange` (3D from the own aircraft, empty without one).

## 0.12.0 (phase 16)
A unit ping gets a `PingBoxes` copy of the game's lock box (hidden while the game's own lock box is there), placed and scaled like `TargetMarker.Update`, in the ping colour with its flash; the box's `infoName` and "RNG " `infoRange` only with "show target info" on the maximized map. `Mask` (the game's 80-unit rule, `MapBoxRules.Masked`) replaces the 2e `Spread`: half strength, name dimmed, no RNG (a ground ping: no range). The unit's map icon is repainted (`UpdateColor`) when its ping comes or goes and during the flash; `Destroy` removes a marker with its box.

## 0.13.0 (phase 17)
No flash and no map icon repaint (the icon keeps the game's colours). The box's top line (`PingBoxes.Box.Top`) "TGT" / "PNG", shown, dimmed and masked with the name; its range `PingRange.Map` ("RNG -" while outdated); the fallback label "-".

## 0.14.0 (phase 18)
While the game's lock box is on the unit our box stays placed like it with square, name and range off; the top line shows above the game's name per `PingBoxes.LockBoxState` (`LockedTopLine`).

## 0.14.1 (phase 19)
Ground pings: the sender and range as `PingBoxes.MakeTexts` copies placed like the lock box; masked like the boxes. An unticked ping hides its info-layer copies; rebinding destroys them.

## 0.15.0 (phase 24)
Phase 24: commander marks rank above player marks in `Mask`; "CMD PRIO TGT" over a commander box.
