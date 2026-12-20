---
kind: component
title: Stale contact fade
summary: Enemy map icons that are no longer observed fade from the game's hostile red through orange to a warm yellow over a set time (1 min by default).
anchors:
  - path: src/Game/StaleColours.cs
    symbol: StaleColours
    lines: [20, 140]
    hash: sha256:b1f8161a35ae8841
    quote: internal static class StaleColours
tags: [client]
updated: 2026-12-20T02:17:59Z
author: claude
---

## What (0.3.4, verified in the 0.35 IL)
- `TrackingInfo.Observed()` is `Time.timeSinceLevelLoad - lastSpottedTime < 4`. When it is false for an unselected enemy icon, the postfix on `UnitMapIcon.GetColor` blends the game's own result (the theme's `MapIconHostile`, `#FF4035` in the default theme) toward `#FFD23F` by [StaleFade](../nodes/route-state.md): progress = (time since the last sighting - 4 s) / the fade time, colour in HSV along the shorter hue path, so the middle is orange for any theme red.
- The postfix on `UnitMapIcon.UpdateIcon` (every map frame) repaints an icon at once when its observed state flips (seen again: red at once) and every 0.5 s while it fades, and stops once it is fully yellow. A change of the switch or the time repaints all icons.
- Selected icons keep the game's selected colour. Settings on the PNG tab: "Fade unseen enemies" (`Display.StaleContacts`, on) and "Red to yellow in" (`Display.StaleFadeSeconds`, 15 s to 5 min, 1 min).

## Why
Gerry (2026-12-20): a player sees enemies red and friends blue only; the 0.3.0 faction colours made stale Primeva contacts `#FFB800`, which reads like the ping yellow. The fade says how long a contact is unseen: red seen, orange recently lost, yellow long lost. The yellow is warmer than the target designation's `#FFEE2F`.
