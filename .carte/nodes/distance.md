---
kind: class
title: Distance
summary: Distances for the measuring line and the waypoint readout, in km and nm.
anchors:
  - path: src/Core/Distance.cs
    symbol: Distance
    lines: [7, 27]
    hash: sha256:bea906a4c58353c7
    quote: public static class Distance
tags: [core]
updated: 2026-12-19T21:20:07Z
author: claude
---

## What
`Metres` gives the horizontal distance of two map points. `Label` formats it as "12.3 km / 6.7 nm": one decimal below 100, whole numbers above.

## Why
Seb's spec wants km and nm on the measuring line and the distance to the latest waypoint. Pure maths, so it is tested.
