---
kind: component
title: WP tab
summary: "Planned: the WP tab on the bottom-right side-panel button, with the waypoint list, cancel-all and the key display."
tags: [planned, client]
updated: 2026-12-19T21:54:08Z
author: claude
---

## What (planned, phase 2)
A new `MFDScreen` on the map's right side panel (`VirtualMFD`), on the **bottom-right button** (`rightButtons[5]`), built like the target tab (`TargetListSelector`). It holds:
- the waypoint list, with select and deselect;
- a button that clears all your pings;
- the current bindings.

## Why this button
The phase 0 dump (2026-12-19) shows each side column with six buttons, of which only three have a screen: left PALA, MAP, HUD; right BDF, TGT, MIS. The other three show `-`. The bottom-right one is the spot Seb's spec names ("map tab new button in bottom right - WP"), and it needs no layout change.
