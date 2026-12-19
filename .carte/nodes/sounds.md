---
kind: class
title: Sounds
summary: Plays the game's own target select, deselect and deselect-all sounds for ping, unping last and clear all.
anchors:
  - path: src/Game/Sounds.cs
    symbol: Sounds
    lines: [17, 36]
    hash: sha256:c617e04f3d4d3eec
    quote: internal static class Sounds
tags: [client]
updated: 2026-12-19T22:44:11Z
author: claude
---

## What
`Sounds.Play(PingSound)` takes the clip from `CombatHUD` (`selectSound`, `deselectSound`, `deselectAllSound`) and plays it with `SoundManager.PlayInterfaceOneShot`, the call the game itself uses in `CombatHUD.DeselectLast`.

It plays only when something happened: a ping was placed, a last ping existed, or clearing removed at least one. The game behaves the same. The settings tab's "Clear my pings" button plays it too. Switch: `Sound.PingSounds`, on by default.

## Why
Gerry (2026-12-20): pings should sound like the select and deselect of targets. They then follow the player's interface volume and any mod that filters interface one-shots.
