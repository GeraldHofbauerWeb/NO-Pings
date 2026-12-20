---
kind: class
title: GameContext
summary: "The running match from the game's tables: local player, side, Steam ID, teammates, names, and a key that changes with mission or side."
anchors:
  - path: src/Game/GameContext.cs
    symbol: GameContext
    lines: [11, 124]
    hash: sha256:7f63dc62fc19457a
    quote: internal static class GameContext
tags: [client]
updated: 2026-12-20T03:39:55Z
author: claude
---

## What
Teammates are the players in `UnitRegistry.playerLookupSteamId` with the local player's HQ. The mission key combines `MissionManager.CurrentMission`, the local player object and its HQ. Outside multiplayer the player may carry no Steam ID, then Steam's own (`SteamUser.GetSteamID`).

**0.3.9:** `InCockpitView`: `CameraStateManager.cameraMode == cockpit`, the own aircraft alive and shown by `CombatHUD`, `GameManager.flightControlsEnabled`.

**0.4.0:** `NameOf(PingRules.ServerSender)` is "Commander".
