---
kind: external
title: CombatHUD and ExtraUiInput (game)
summary: "The game's target selection: Select and Cancel reactions in the cockpit and on the map."
tags: [game]
updated: 2026-12-19T22:26:13Z
author: claude
---

`ExtraUiInput.Update` reads Cancel (`GetButtonTimedPressDown` with `PlayerSettings.pressDelay`, `GetButtonUp`); `CombatHUD.LateUpdate` reads Select for `TargetSelect`.
