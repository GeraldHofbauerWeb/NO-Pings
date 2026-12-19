---
kind: external
title: UnitRegistry (game)
summary: The game's unit and player tables; playerLookupSteamId is filled on every client.
tags: [game]
updated: 2026-12-19T22:26:13Z
author: claude
---

`AddPlayer` puts every player with a Steam ID into `playerLookupSteamId`; `TryGetUnit` finds a unit by PersistentID.
