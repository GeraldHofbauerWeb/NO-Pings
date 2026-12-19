---
kind: class
title: GameContext
summary: "The running match from the game's tables: local player, side, Steam ID, teammates, names, and a key that changes with mission or side."
anchors:
  - path: src/Game/GameContext.cs
    symbol: GameContext
    lines: [11, 107]
    hash: sha256:243ce71ad818f5e3
    quote: internal static class GameContext
tags: [client]
updated: 2026-12-19T22:26:13Z
author: claude
---

## What
Teammates are the players in `UnitRegistry.playerLookupSteamId` with the local player's HQ. The mission key combines `MissionManager.CurrentMission`, the local player object and its HQ. Outside multiplayer the player may carry no Steam ID, then Steam's own (`SteamUser.GetSteamID`).
