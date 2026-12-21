---
kind: class
title: PingStyle and PingVisibility
summary: "Phase 11 look rules: friend or foe by the viewer's side, the label layout (name or code above, range below), the code fallback, the frame colours; the PNG list's hide-or-remove rule and hidden set."
anchors:
  - path: src/Core/PingStyle.cs
    symbol: PingStyle
    lines: [34, 112]
    hash: sha256:073eec5315f7e7b1
    quote: public static class PingStyle
  - path: src/Core/PingStyle.cs
    symbol: PingVisibility
    lines: [126, 161]
    hash: sha256:9d4fda87fb2b94a0
    quote: public sealed class PingVisibility
tags: [core, phase-11]
updated: 2026-12-21T02:33:47Z
author: claude
---

## What (0.8.0, Seb 2026-12-21)
- `SideOf(known, sameSide)`: friendly on the viewer's side, enemy otherwise, unknown when the unit is not known here.
- `Layout(kind, side, sender, code, range)`: ground = name above, ring; unit = code above (`UnitCode`: code, name, "UNIT"), the unit's icon, 1.5 times, frame; unknown = the diamond with the sender's name; the range below.
- Frames `EnemyFrame` `#FF7A00`, `FriendlyFrame` `#2F5BFF` (ΔE checked in the tests; future phase 5 slots); `LabelInSenderColour` is the one switch for the label colour.
- `PingVisibility`: `Click` gives RemoveOwn, Hide or Show; the hidden set by (sender, id), pruned with the book; also the WP list's checkmark rule (`WaypointEdit.Check`).

## 0.9.0
`FrameOf` reads the frames from `PingColours.Current`; `EnemyFrame`/`FriendlyFrame` are the slots' defaults.

## 0.11.0
`FriendlyFrame` teal `#00AE9A`, `RetiredFriendlyFrame` `#2F5BFF`; `LabelInSenderColour` false: a unit ping's label in the ping colour on the map and in the PNG list.
