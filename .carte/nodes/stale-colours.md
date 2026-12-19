---
kind: component
title: Stale contact colours
summary: "Planned: contacts no longer observed get the spectator (faction) colours on the map."
tags: [planned, client]
updated: 2026-12-19T21:20:07Z
author: claude
---

## What (planned, phase 3)
A Harmony postfix on `UnitMapIcon.GetColor`: an enemy icon whose `TrackingInfo.Observed()` is false (more than 4 s unseen) takes `faction.color`, the colour the spectator view uses. A postfix on `UpdateIcon` repaints when `Observed` flips, because `GetColor` does not run every frame.

## Why
The vanilla map does not style stale contacts at all: the icon only stops rotating. Client only, so it works on any server.
