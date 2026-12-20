---
kind: external
title: VirtualMFD (game)
summary: The side panels of the maximized map, with one MFDScreen per tab.
tags: [game]
updated: 2026-12-20T01:31:38Z
author: claude
---

`leftScreens`/`rightScreens`, buttons, `SetupButtons()`. The target tab is `TargetListSelector`.

Right column: `PressRightButton`, `HideAllRightScreens`, screens shown at `+showPos` and closed at `+hidePos` (the left column uses the negated ones).
