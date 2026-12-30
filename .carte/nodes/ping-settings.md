---
kind: component
title: Ping settings (PNG tab)
summary: 'The "PNG" tab (PingsTab) on the left button 4: the active pings like the TGT list, with checkmarks (untick own = remove, others = hide), the CLEAR PINGS box and the status hint.'
anchors:
  - path: src/Game/PingsTab.cs
    symbol: PingsTab
    lines: [24, 279]
    hash: sha256:6f6169bf7f476b0d
    quote: internal static class PingsTab
tags: [client]
updated: 2026-12-22T15:31:52Z
author: claude
---

## What (2026-12-20)
- **Pings**, the page it opens on: up to 8 rows ([PingList](../nodes/ping-list.md)): shape, kind, sender, distance from the own aircraft, time left. A click centres the map on the ping with `DynamicMap.SetMapTarget`, as the game's objective and unit group lists do; own pings have a remove button (a drawn cross). "Clear my pings" and the status line ("Your pings", "Teammates with NO-Pings") below.
- **Settings:** the toggles for player pings, mission targets, accepted requests and objectives (the last three need a server with NO-Pings, phase 4); steppers for the ground ping and target designation lifetimes and the pings per player; the sound switch; one hint where the keys are: "Controls > Edit bindings > NO-Pings" ([RewiredActions](../nodes/rewired-actions.md)). Stored in the BepInEx config; changes apply at once, also to the pings already there.
- **0.3.0:** a switch for the stale-contact colours on the settings page; distances in the game's own reading (one unit). The wingmen and requests are on the [WP tab](../nodes/wp-tab.md).

## How
On the first free left button (index 3 to 5), through [MfdTabs](../nodes/mfd-tabs.md). A copy of the HUD tab's screen, cloned under an inactive holder so none of its scripts wake up (`HUDOptions` is a scene singleton), stripped of the game's scripts and rows, then put into `leftScreens`, with the button enabled again. The tab button's label and highlight sit on the button, so they come from the new button (or a copy of the HUD button's). Rows are the mod's own, in the game's font and the HUD toggles' on/off colours; the page tabs highlight in the on colour. Installed by a postfix on `VirtualMFD.Start`, or later when the map is first opened.

## Why
Gerry (2026-12-20): "bindings should be in the control settings, not shown here; two tabs: Pings [default] and Settings, where you set what is shown and also the duration" (his words).

**0.2.3:** the page tabs got a size of their own (before, a sprite-less image in the layout had no height, so "Settings" could not be clicked); the active one is filled in the on colour. The settings page explains the Ping modifier.

**0.3.4:** "Fade unseen enemies" and its stepper "Red to yellow in" replace the faction-colour switch ([stale contacts](../nodes/stale-colours.md)).

**0.3.6:** the ping rows' icons are in the sender's player colour.

**0.3.11:** the footnote sits directly under the three starred rows; the fade rows follow it.

**0.5.0:** on the lowest free left button (`PanelButtons.Order`); the status line says where pings go (the whole team, the wingmen, or no wingman yet).

## Phase 7 (0.6.0)
Built from [GameLook](../nodes/game-look.md): the HUD screen's title as "NO-PINGS", outlined page tabs, TGT rows without a box (shape, "Ground · Gerry", "2.1nm | 0:24", DEL on own pings), CLEAR MY PINGS in the clear button's style (red with own pings, grey without). Settings as MAP OPTIONS rows in an outlined group: SHOW (PLAYER, TARGETS*, REQUESTS*, OBJECTIVES*), ENEMIES (MARK OUTDATED), LIFETIME (15S 30S 1M 5M, one for both kinds), PER PLAYER (1 3 5 10), SOUND; values from [PanelChoices](../nodes/panel-choices.md). Help lines small and grey.

## 0.8.0 (phases 10 and 11)
Now `PingsTab` (`src/Game/PingsTab.cs`) on the left button 4: the ping list only, like the TGT tab. The title; a green box with CLEAR PINGS (the CLEAR TARGETS copy) and the status hint; the list box filling the rest (`GameLook.List(fill)`). Rows with the checkmark (`PingVisibility.Click`: an own ping removed for everyone, someone else's hidden here until it expires), the ring or the unit's icon with the orange or blue frame (`PingMarks`), the name or code in the sender's colour, distance and time. The settings moved to [WING](../nodes/wing-tab.md). It also installs the three tabs (`VirtualMFD.Start` postfix) and retries them.

## 0.10.0
Laid out at the TGT tab's places (`TgtLayout`): the TGT title, a top box with CLEAR / PINGS (two lines, the TGT clear button's size) and one sharing line ("Pings: wingmen (2)", `PingRows.ShareLine`), the list box to the bottom. Rows: no frame, the unit's icon in its HUD side colour.

## 0.10.1
Rows: the unit's code (none for a ground ping), then sender | grid | range | time via RowLine; the grid from `TabUi.GridText` (`DynamicMap.i.gridLabels.GetGridPosition`). The top box is compact.

## 0.11.0
A unit ping's row icon in the ping colour (orange, teal); the row text follows `PingMarks.LabelColour` (the ping colour for unit pings).

## 0.11.1
Rows with `MainFixed` (the code never cut), ranges from `GameRange.Text`, columns reported as "PNG".

## 0.13.0 (phase 17)
The top box holds, under CLEAR PINGS and the sharing line, "Pings to WHOLE TEAM", "Sound PING SOUNDS", "Lifetime" and "Per player" (moved from WING; `Changed` applies them). The range column reads "-" for an outdated contact (`GameRange.ListText`).

## 0.14.0 (phase 18)
Top box: PING ENTIRE TEAM, PING SOUNDS (full width, no captions), Lifetime, Per player, then CLEAR PINGS with its line at the bottom.

## 0.14.1 (phase 19)
A unit ping of another side whose position fails the 100 m test shows "?" in the grid column and no range (`GameRange.Accurate(p, 100)`, `GameRange.OwnSide`).

## 0.14.2-0.14.4
Rows like the TGT rows: the label right behind the icon, sender | timer | grid | range, outdated "? | range" (0.14.3, the coordinator).

## 0.15.0 (phase 24)
Phase 24: commander rows: icon and code in lemon, sender "CMD ...", timer blank.

## 0.17.0 (phase 26)
Lifetime and Per player are gone from the top box, the time column from the rows: sender | grid | range.

## 0.17.1 (phase 27)
CLEAR PINGS calls `PingService.ClearAll`; LOCK PINGS is painted in the enemy unit ping's colour; the empty list's hint comes from `ControlHints.Pings`.

## 0.17.2 (phase 28)
Header "TARGET PINGS". LOCK PINGS prefers the players' targets, the commander's are the fallback (`Core.LockPings.Order`, `LockCandidate.Commander`).

## 0.18.1
The header is centred (`Core.PanelTitle.Place`): the TGT title is drawn at half scale, its width is scaled back up. Shared by PNG, WP and WING through `GameLook.Title`.

## 0.18.3 (phase 30)
LOCK PINGS is a double lock: the players' open targets first, the commander's once all of those are locked. `Core.LockPings.Order` decides from `LockCandidate.Locked`; no press is counted, so an unlocked or new player target comes first again (Gerry, 2026-12-30).
