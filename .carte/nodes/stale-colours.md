---
kind: component
title: Stale contact fade
summary: Enemy map icons that are no longer observed fade from the game's hostile red through orange to a warm yellow over a set time (1 min by default).
anchors:
  - path: src/Game/StaleColours.cs
    symbol: StaleColours
    lines: [26, 207]
    hash: sha256:a34ac9f95e0ba98c
    quote: internal static class StaleColours
tags: [client]
updated: 2026-12-21T04:32:21Z
author: claude
---

## What (0.3.4, verified in the 0.35 IL)
- `TrackingInfo.Observed()` is `Time.timeSinceLevelLoad - lastSpottedTime < 4`. When it is false for an unselected enemy icon, the postfix on `UnitMapIcon.GetColor` blends the game's own result (the theme's `MapIconHostile`, `#FF4035` in the default theme) toward `#FFD23F` by [StaleFade](../nodes/route-state.md): progress = (time since the last sighting - 4 s) / the fade time, colour in HSV along the shorter hue path, so the middle is orange for any theme red.
- The postfix on `UnitMapIcon.UpdateIcon` (every map frame) repaints an icon at once when its observed state flips (seen again: red at once) and every 0.5 s while it fades, and stops once it is fully yellow. A change of the switch or the time repaints all icons.
- Selected icons keep the game's selected colour. Settings on the PNG tab: "Fade unseen enemies" (`Display.StaleContacts`, on) and "Red to yellow in" (`Display.StaleFadeSeconds`, 15 s to 5 min, 1 min).

## Why
Gerry (2026-12-20): a player sees enemies red and friends blue only; the 0.3.0 faction colours made stale Primeva contacts `#FFB800`, which reads like the ping yellow. The fade says how long a contact is unseen: red seen, orange recently lost, yellow long lost. The yellow is warmer than the target designation's `#FFEE2F`.

**0.3.5:** only units that can move fade (Gerry: "vehicle depots can't move"). By the game's `Unit` subclasses and its own `GroundVehicle.mobile` prefab flag (false: the vehicle job never drives it), through `StaleFade.Moves`: `Building`, `Scenery`, `Observer` and immobile ground vehicles keep the game's red and get no fade repaint; `Aircraft`, mobile `GroundVehicle`, `Ship`, `Missile`, `PilotDismounted`, `Container` fade; an unknown subclass fades.

**0.5.0:** the same `GetColor` postfix gives a wingman's aircraft ([WingmanUnits](../nodes/wingman-units.md)) the wingman colour unless selected; `RepaintUnits` repaints the icons of aircraft that come or go.

## 0.9.0
An outdated contact takes the "NO-Pings Map Icon Outdated" colour once set, else the derivation from its hostile colour as before.

## 0.11.0
`OutdatedColour()`: the slot's colour once set, else the theme's Map Icon Hostile mixed half with light grey; the HUD's outdated contacts use it.

## 0.12.0 (phase 16)
`GetColorPatch` decides by `HudColours.PickAt`: the selected colour (lock) > ping colour (with its flash, `PingLocks.PingOn`) > wingman > outdated > side.

## 0.13.0 (phase 17)
`GetColorPatch` no longer takes the ping colour (`MapIconTint`): selected > wingman > outdated > side.
