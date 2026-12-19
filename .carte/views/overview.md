---
kind: graph
title: Overview
summary: All parts of NO-Pings, built and planned, and the game classes they hook into.
nodes: [plan, plugin, ping-rules, distance, core-tests, runtime-dump, map-layer, wp-tab, stale-colours, cockpit-overlay, server-transport, steam-transport, wingman-store, ping-settings, ping-api, game-dynamic-map, game-unit-map-icon, game-virtual-mfd, game-mirage, game-steamworks, no-commander]
depth: 0
updated: 2026-12-19T21:48:27Z
author: claude
---

## Reading guide
- **Built:** [Plugin](../nodes/plugin.md), [PingRules](../nodes/ping-rules.md), [Distance](../nodes/distance.md) and their tests.
- **Planned** (tag `planned`):
  - the client parts: map layer, WP tab, stale colours, cockpit overlay, ping settings, friends;
  - the two transports: server and Steam;
  - [PingApi](../nodes/ping-api.md) for NO-Commander.
- **Game classes:** nodes marked "(game)". The "Interception" relations are Harmony hooks; a game update can break things there.

The [plan](../nodes/plan.md) has the phases and the open decisions.
