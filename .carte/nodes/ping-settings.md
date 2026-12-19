---
kind: component
title: Ping settings
summary: "Planned: settings on the in-game map, on a free left side-panel button: ping types, friends and requests, friend colours."
tags: [planned, client]
updated: 2026-12-19T21:54:08Z
author: claude
---

## What (planned, phases 1-2)
- **Ping types**, each switchable. On by default: mission targets, accepted requests, objectives, player pings.
- **Friends:** the list, open requests (accept or decline), the colour of each friend.

Stored in the BepInEx config, so they survive restarts.

## Where
A new `MFDScreen` on one of the three free buttons of the left side panel (the dump shows PALA, MAP, HUD and then three empty ones).

## Why
Gerry (2026-12-19): server pings from Claude must be switchable on the client, and the settings belong on the NO map.
