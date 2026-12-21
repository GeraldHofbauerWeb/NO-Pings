---
kind: component
title: Wingmen
summary: "The player's wingmen: mutual pairing over the Steam transport, several at once, kept by Steam ID with a colour and a share switch; who gets which ping or waypoint."
anchors:
  - path: src/Core/Friends.cs
    symbol: FriendBook
    lines: [61, 249]
    hash: sha256:486969835d7a13ed
    quote: public sealed class FriendBook
  - path: src/Core/Friends.cs
    symbol: ShareRules
    lines: [253, 282]
    hash: sha256:3864be8bf9f9bacb
    quote: public static class ShareRules
  - path: src/Game/Wingmen.cs
    symbol: Wingmen
    lines: [17, 214]
    hash: sha256:94646656735ffa45
    quote: internal static class Wingmen
tags: [client, core]
updated: 2026-12-21T01:10:34Z
author: claude
---

## What (0.3.0)
- **Core `FriendBook`:** status per Steam ID (request sent, request received, wingman). `Ask` sends a request or accepts his open one; `OnRequest`, `Accept`, `Decline`, `OnAnswer`, `Remove`, `OnUnfriend`; requests expire after 120 s. `Serialize`/`Load`: one config line `steamId:selected:#RRGGBB;...` (only wingmen; a broken entry is skipped, a bad colour falls back to automatic).
- **Core `ShareRules`:** pings to every modded teammate while "Team" is on, else to the selected wingmen; waypoints only to selected wingmen; a waypoint is taken only from a wingman and shown only while he is selected.
- **Game `Wingmen`:** loads and saves `Wingmen.List`; `Online()` = wingmen among the modded teammates; Mod+Select on a friendly player calls `Ask`; the wire lines `F` (request), `K` (answer), `U` (unfriend) go to that player only; notices go to the game's own message line (`GameplayUI.GameMessage`, local). Selecting a wingman sends him the own waypoints, deselecting sends `X` (take them back).
- A wingman who leaves drops out of the list (the roster forgets him); his entry, with the share switch, stays and applies again when he is back.

## Why
Gerry (2026-12-19/20): mutual, several, between rounds and independent of the server; "default colour per ID", adjustable; the list is the share selection, like the target tab's.

**0.3.6:** colours moved to [PlayerColours](../nodes/player-colours.md), for every player and the own one, kept in `Colours.Players`; a wingman entry's old colour is migrated once and cleared. `OtherModdedTeammates` feeds the Wingmen page.

**0.4.0:** `ColourOf(PingRules.ServerSender)` is the server colour; the wingman list also goes to a linked server.

## 0.7.0
`ShareRules.RejectRadius`: a radius line is taken only from a wingman and only for one of his waypoints in the book (null when taken, else why not).

## 0.9.0
`Wingmen.ColourOf(id)` reads the active theme's palette (`ColourStore.ToColor`); `ColourOf(Ping)` gives a commander marker its kind's colour (phase 5, one slot per type).
