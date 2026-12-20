---
kind: component
title: Wingmen
summary: "The player's wingmen: mutual pairing over the Steam transport, several at once, kept by Steam ID with a colour and a share switch; who gets which ping or waypoint."
anchors:
  - path: src/Core/Friends.cs
    symbol: FriendBook
    lines: [61, 249]
    hash: sha256:32a07ab622578203
    quote: public sealed class FriendBook
  - path: src/Core/Friends.cs
    symbol: FriendColours
    lines: [252, 315]
    hash: sha256:edb0523269e4cee8
    quote: public static class FriendColours
  - path: src/Core/Friends.cs
    symbol: ShareRules
    lines: [318, 335]
    hash: sha256:9a14067b02474c45
    quote: public static class ShareRules
  - path: src/Game/Wingmen.cs
    symbol: Wingmen
    lines: [14, 182]
    hash: sha256:d4f0cb99fb25acb0
    quote: internal static class Wingmen
tags: [client, core]
updated: 2026-12-20T01:31:19Z
author: claude
---

## What (0.3.0)
- **Core `FriendBook`:** status per Steam ID (request sent, request received, wingman). `Ask` sends a request or accepts his open one; `OnRequest`, `Accept`, `Decline`, `OnAnswer`, `Remove`, `OnUnfriend`; requests expire after 120 s. `Serialize`/`Load`: one config line `steamId:selected:#RRGGBB;...` (only wingmen; a broken entry is skipped, a bad colour falls back to automatic).
- **Core `FriendColours`:** a colour from the Steam ID (SplitMix64 hue, kept away from the hostile red and the target yellow), or one of ten picks; `Next` cycles and returns to automatic.
- **Core `ShareRules`:** pings to every modded teammate while "Team" is on, else to the selected wingmen; waypoints only to selected wingmen; a waypoint is taken only from a wingman and shown only while he is selected.
- **Game `Wingmen`:** loads and saves `Wingmen.List`; `Online()` = wingmen among the modded teammates; Mod+Select on a friendly player calls `Ask`; the wire lines `F` (request), `K` (answer), `U` (unfriend) go to that player only; notices go to the game's own message line (`GameplayUI.GameMessage`, local). Selecting a wingman sends him the own waypoints, deselecting sends `X` (take them back).
- A wingman who leaves drops out of the list (the roster forgets him); his entry, with the share switch, stays and applies again when he is back.

## Why
Gerry (2026-12-19/20): mutual, several, between rounds and independent of the server; "default colour per ID", adjustable; the list is the share selection, like the target tab's.
