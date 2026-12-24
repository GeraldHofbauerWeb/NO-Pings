---
kind: component
title: WP tab
summary: "The WP tab on the right button 4: the route only, laid out like the TGT tab (one control box, the list box filling the rest); click a row to make it active, untick to delete or hide, DONE, CLEAR."
anchors:
  - path: src/Game/WaypointTab.cs
    symbol: WaypointTab
    lines: [24, 326]
    hash: sha256:44fa345ab50276e0
    quote: internal static class WaypointTab
tags: [client]
updated: 2026-12-21T17:28:16Z
author: claude
---

## What (0.3.0)
- **Route:** the height group `GRD | 10k | 20k | 30k | 40k | 50k` (ft; `GRD | 3k ... 15k` m under metric units; 30k default, stored as `Waypoints.Height`), up to 7 waypoint rows from [WaypointList](../nodes/waypoint-list.md): `[x] WP1  30k ft  12.4km  [delete]`. The box shows or hides the waypoint on map and HUD; a click on the row makes it current and centres the map on it; delete on own rows; the current row is highlighted, done rows are grey with "done". A stepper "Reached within" sets `Waypoints.ArrivalRadius` (300 m to 5 km, 1.5 km default).
- **Wingmen:** "Pings to the whole team" (`Wingmen.ShareWithTeam`, on by default); up to 6 wingmen on the server: box = share switch, colour swatch (click: next colour), name, remove; "+N not on this server"; open requests with ACCEPT and DECLINE, outgoing ones as "Waiting for ...". The page tab shows the number of incoming requests.

## How
Installed by [MfdTabs](../nodes/mfd-tabs.md) on `rightButtons[3]` as a stripped copy of the target tab's screen (`MFD_SelectOptions`); the right column shows and hides at `+hidePos`/`+showPos` (`PressRightButton`). Refreshed every 0.4 s while open.

## Why this button
Plan decision 19 (Gerry, 2026-12-20): directly under MIS, built like the TGT pane, not the bottom-right one.

**0.3.2:** a clear button under the waypoint rows ([ClearButton](../nodes/clear-button.md)): own done waypoints with one click (deselect sound), else all own waypoints after a second click within 3 s (deselect-all sound); greyed without own waypoints. The follow waypoint and the wingmen's waypoints stay.

**0.3.4:** a "Route lines" switch on the Route page (`Waypoints.RouteLines`, on by default, Seb): off hides the lines between waypoints on the map; the hint below is one line now.

**0.3.6:** the Wingmen page lists you (your own colour), the wingmen and the other teammates with NO-Pings (grey, with ASK for a request); every row has a colour swatch that cycles the palette ([PlayerColours](../nodes/player-colours.md)); waypoint rows are in their player's colour.

**0.3.7:** a "Display wingman info" row on the Wingmen page, shown only while the switch could not be put on the game's MAP tab.

**0.5.0:** on the lowest free right button (`PanelButtons.Order`, bottom right); the wingman-info row is gone, "Wingman names on the HUD" is new on the Wingmen page.

## Phase 7 (0.6.0)
Built from [GameLook](../nodes/game-look.md): the TGT title as "WAYPOINTS", outlined page tabs, the height row segmented in an outlined group, TGT rows (box = shown on map and HUD, the waypoint sprite as icon, "WP1" in the owner's colour, "30k ft | 2.1nm" right; the current one tinted, bold, icon in `MapIconFriendlySelected`). No per-row delete: DELETE (clear-button style) removes the current waypoint, own ones only; CLEAR is red, the armed "clear all" yellow, grey without own waypoints. "Reached within" 0.5 to 3 nm and ROUTE LINES in a group. Wingmen: WHOLE TEAM and WINGMAN NAMES switches, TGT rows with the swatch as icon (click: next colour), the box = gets my waypoints, REMOVE and ASK as small outlined buttons; requests with ACCEPT (green) and DECLINE (red).

## Phase 8 (0.7.0)
A "Waypoint values" group: caption ("NEW WAYPOINTS", "WP3", "WP3 SEB (READ ONLY)"), HEIGHT and REACHED WITHIN from `WaypointEdit.View` (greyed and click-proof for a wingman's waypoint). The row click selects and centres the map, a second click clears; the selected row is outlined (`LookRow.SetSelected`). CLEAR, SET CURRENT and DELETE act per `WaypointEdit`; leaving the tab clears the selection. Phase 9: the ring icon and the "follow me" help are gone.

## 0.8.0 (phase 10 and Seb's later answers)
The route only, on the right button 4. One green box under the title (caption, HEIGHT, REACHED WITHIN, SET CURRENT, NEXT, CLEAR, ROUTE LINES), the hint, the list box filling the rest. Unticking a row deletes an own waypoint, hides a wingman's (`WaypointEdit.Check`); NEXT replaced DELETE (`RouteState.Next` on the selected waypoint's route, else the own). Heights in one style (`WaypointHeights.ShortText`). The wingmen moved to WING.

## 0.10.0
Laid out at the TGT tab's places (`TgtLayout`): the top box holds every control and the hint; CLEAR first, two-line at the TGT clear button's size; the list box to the bottom.

## 0.10.1
The TGT title; rows via RowLine (height | range or done).

## 0.11.1
Row ranges from `GameRange.Text`; columns reported as "WP".

## 0.13.0 (phase 17)
"Map ROUTE LINES" right under "Reached within"; the grey hint is gone.

## 0.14.2-0.14.4
WP1 right behind the icon (0.14.3, the coordinator).

## 0.17.0 (phase 26)
One marked row, the active waypoint: a row click makes it active and centres the map. SET CURRENT, NEXT and the separate selection are gone; DONE completes the active one. HEIGHT and REACHED WITHIN change the active waypoint; a new one copies the last placed (Seb's option B, a try).

## 0.17.1 (phase 27)
The empty list's hint comes from `ControlHints.Waypoints` with the player's real keys.
One row of three equal buttons: CLEAR WAYPOINTS, SHOW ROUTE LINES, DONE (`GameLook.EqualButton`); the "Map" row is gone.
