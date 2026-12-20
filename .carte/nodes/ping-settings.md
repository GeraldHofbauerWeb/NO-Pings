---
kind: component
title: Ping settings (PNG tab)
summary: "The \"PNG\" tab on the map's left side panel with two pages: Pings (the active pings) and Settings (what shows, lifetimes, pings per player, sounds)."
anchors:
  - path: src/Game/SettingsTab.cs
    symbol: SettingsTab
    lines: [18, 258]
    hash: sha256:47747d46b40f7641
    quote: internal static class SettingsTab
tags: [client]
updated: 2026-12-20T22:02:49Z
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
