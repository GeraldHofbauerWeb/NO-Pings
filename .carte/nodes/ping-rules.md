---
kind: class
title: PingRules
summary: "The hover rule: what is under the cursor decides what the ping key does; plus which kinds phase 1 carries and the display filter."
anchors:
  - path: src/Core/PingKind.cs
    symbol: PingRules
    lines: [46, 82]
    hash: sha256:118ab7cd48c84c75
    quote: public static class PingRules
  - path: src/Core/PingKind.cs
    symbol: DisplaySettings
    lines: [85, 107]
    hash: sha256:d7fe0bcf6c76c412
    quote: public sealed class DisplaySettings
tags: [core]
updated: 2026-12-21T00:32:53Z
author: claude
---

## What
`KindFor(HoverTarget)` maps the map's hover result to a `PingKind`:
- ground: a team ping;
- an enemy unit: a target designation;
- a friendly player: a wingman request;
- your own aircraft: a follow waypoint.

A friendly AI unit marks the ground under it, because it can be no wingman.

`CarriedInPhase1(kind)`: only ground pings and target designations live in the ping book and go over the wire; wingman and follow come with friends in phase 2.

`DisplaySettings.Shows(source, own)`: the settings tab's toggles per ping source; own pings always show.

## Why
Seb's spec (2026-12-19) puts all four actions on one key. The rule is Unity-free, so it is tested without the game.

**0.3.0:** `IsPing`, `IsWaypoint`, `Carried`, `CategoryOf`; Wingman and Follow are what Mod+Select on a friendly player and on the own aircraft mean.

**0.4.0:** `ServerSender` (0x4E4F50), the sender of server pings; no Steam account has that id.

## 0.7.0 (phase 9)
`KindFor(Self)` is `Ground` (a ping on the own aircraft marks the ground there); `Follow` is only `IsRetired`, no waypoint kind.
