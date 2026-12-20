---
kind: component
title: WP tab
summary: "The WP tab on the 4th button of the map's right side panel (under MIS): pages Route (height group, waypoint list, arrival radius) and Wingmen (Team switch, wingmen with colour and share box, requests)."
anchors:
  - path: src/Game/WaypointTab.cs
    symbol: WaypointTab
    lines: [23, 483]
    hash: sha256:fafe22d43a837605
    quote: internal static class WaypointTab
tags: [client]
updated: 2026-12-20T22:02:50Z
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
