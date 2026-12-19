---
kind: component
title: Ping settings
summary: "Planned: settings on the in-game map: which ping types show, friends and friend requests, friend colours."
tags: [planned, client]
updated: 2026-12-19T21:39:01Z
author: claude
---

## What (planned, phases 1-2)
- **Ping types**, each switchable. On by default: mission targets, accepted requests, objectives, player pings.
- **Friends:** the list, open requests (accept or decline), the colour of each friend.

Stored in the BepInEx config, so they survive restarts.

## Why
Gerry (2026-12-19): server pings from Claude must be switchable on the client, and the settings belong on the NO map, not only in a config file. Where on the map (a tab like the WP tab, or part of it) is decided after the runtime UI dump.
