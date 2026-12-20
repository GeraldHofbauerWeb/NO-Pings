---
kind: component
title: Stale contact colours
summary: Enemy map icons whose contact is no longer observed take their faction's own colour (Boscali violet, Primeva orange), as the spectator view does.
anchors:
  - path: src/Game/StaleColours.cs
    symbol: StaleColours
    lines: [15, 94]
    hash: sha256:b5c98ae82e1b5dc4
    quote: internal static class StaleColours
tags: [client]
updated: 2026-12-20T01:31:19Z
author: claude
---

## What (0.3.0, verified in the 0.35 IL)
- **Postfix on `UnitMapIcon.GetColor`:** for `FactionMode.Enemy` the game returns `MapIconHostile`; when the icon has a `trackingInfo` and `TrackingInfo.Observed()` is false (more than 4 s unseen) the postfix returns `hq.faction.color`, the colour the spectator branch of the same switch uses. Selected icons keep the game's selected colour ([StaleContacts](../nodes/route-state.md) rule: enabled, enemy, not selected, tracked, not observed).
- **Postfix on `UnitMapIcon.UpdateIcon`** (runs every map frame): remembers per icon whether it was observed and calls `UpdateColor` when that flips, because the game sets colours only on events (select, faction change, theme).
- **Switch:** `Display.StaleContacts`, on by default, on the PNG tab's settings page; changing it repaints every unit icon.

## Colours (phase 0 dump)
Boscali `#A76BFF` (violet), Primeva `#FFB800` (orange); the normal hostile icon is `#FF4035` (red).

## Why
The vanilla map does not style stale contacts at all; the icon only stops rotating. Client only, so it works on any server (Gerry, 2026-12-20).
