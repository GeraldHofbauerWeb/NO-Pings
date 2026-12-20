---
kind: external
title: UnitMapIcon (game)
summary: The game's map icon for a unit; GetColor picks friendly, hostile or faction colours.
tags: [game]
updated: 2026-12-20T01:31:38Z
author: claude
---

`GetColor` switches on `DynamicMap.GetFactionMode`. The spectator mode uses each faction's own `color`.

`UpdateColor` runs only on events (select, faction change, theme, exclusions); `UpdateIcon` every map frame; the private `trackingInfo` holds the contact's last known position.
