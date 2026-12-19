---
kind: component
title: Stale contact colours
summary: "Planned: contacts no longer observed get the spectator (faction) colours: Primeva orange, Boscali violet."
tags: [planned, client]
updated: 2026-12-19T21:54:08Z
author: claude
---

## What (planned, phase 3)
A Harmony postfix on `UnitMapIcon.GetColor`: an enemy icon whose `TrackingInfo.Observed()` is false (more than 4 s unseen) takes its faction's `color`, the colour the spectator view uses. A postfix on `UpdateIcon` repaints when `Observed` flips, because `GetColor` does not run every frame.

## Colours (phase 0 dump)
- Boscali `#A76BFF` (violet), Primeva `#FFB800` (orange).
- The normal hostile icon is `#FF4035` (red).

So Seb's "red becomes orange" holds for stale Primeva contacts; stale Boscali contacts turn violet.

## Why
The vanilla map does not style stale contacts at all: the icon only stops rotating. Client only, so it works on any server.
