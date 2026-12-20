---
kind: mermaid
title: "Plan: phases and decisions"
summary: The phases from scaffold to NO-Commander integration with their status, and who decided what.
links:
  P0: runtime-dump
  P1: steam-transport
  P1b: map-layer
  P1c: cockpit-overlay
  P1d: ping-settings
  P2: wingman-store
  P3a: distance
  P3b: stale-colours
  P4: server-transport
  P4b: ping-api
  NOC: no-commander
  PLAN: plan
updated: 2026-12-20T01:31:39Z
author: claude
---

Source: [the plan](../nodes/plan.md) (`docs/plan.md`). Status 2026-12-20: phase 1 is built (0.2.0); Gerry's first solo test worked on the map; the controls now reach into the cockpit (decision 14); 0.2.2 moves the keys into the game's controls settings and splits the PNG tab into Pings and Settings (decisions 15-17); 0.3.0 builds phase 2 and the stale colours of phase 3 (decisions 19-33).

```mermaid
flowchart LR
    P0["Phase 0<br/>Runtime UI dump<br/>(done)"] --> P1["Phase 1<br/>Player pings over Steam<br/>on every server<br/>(built, tested)"]
    P1 --- P1b["Map layer"]
    P1 --- P1c["Cockpit overlay"]
    P1 --- P1d["Ping settings<br/>on the map"]
    P1 --> P2["Phase 2<br/>Wingmen, waypoints,<br/>WP tab (0.3.0, test open)"]:::now
    P2 --> P3a["Phase 3<br/>Measuring line<br/>(deferred)"]
    P2 --> P3b["Phase 3<br/>Stale colours<br/>(0.3.0)"]:::now
    P3a --> P4["Phase 4<br/>Server pings and<br/>player-ping copies"]
    P3b --> P4
    P4 --> P4b["PingApi"]
    P4b --> NOC["NO-Commander:<br/>commander, web map"]
    classDef now stroke-width:3px
```

## Decisions

| # | Topic | Decision |
|---|---|---|
| 1 | Name | NO-Pings (Gerry) |
| 2 | GCR code | Own code, GCR only as a reference (Gerry) |
| 3 | Vanilla servers | Player pings over Steam on every server, from the start (Gerry) |
| 4 | Friends | Mutual, several, kept across rounds and servers; colour from the Steam ID, adjustable (Gerry) |
| 5 | Web map | Pings, waypoints and friend links in the faction views and the global map (Gerry) |
| 6a | Commander markers | Mission targets, objectives, accepted requests; each type switchable on the client (Gerry) |
| 6b | Early tick, `/ffe pinged` | Open, Seb decides |
| 7 | Round log and AARs | Open, Seb decides |
| 8 | Bindings | `Alt+Select` ping, `Alt+Cancel` unping last, `Alt+Cancel:hold` clear all; key or mouse button possible (Gerry) |
| 9 | Lifetimes and cap | Assumed 90 s ground, 300 s target, 5 per player; open, Gerry and Seb confirm |
| 10 | Own pings with player pings off | Assumed: still shown; open |
| 11 | Destroyed target | Assumed: the designation goes; open |
| 12 | Relay-only | Open: Steam's default applies; forcing relays needs a global Steam setting |
| 13 | Sounds | The game's target select, deselect and deselect-all sounds for ping, unping last and clear all (Gerry) |
| 14 | Controls | Not map-only: Alt+Select also pings in the cockpit (the game's target-select pick, else the ground point in view); Alt+left click pings on the map; left/right mouse bindings act on the map only (Gerry) |
| 15 | Where the keys are set | The game's own controls settings, category NO-Pings: Ping modifier (Left/Right Alt) with Select and Cancel, plus optional direct keys (Gerry) |
| 16 | PNG tab | Two pages: Pings (default) and Settings (what shows, lifetimes, pings per player, sounds) (Gerry) |
| 17 | Lifetime | One lifetime per kind for every ping, own ones included; changes apply to existing pings (Gerry) |
| 18 | Modifier defaults | Left/Right Alt as before, added once at run time; a deliberate unbind sticks; Restore defaults brings them back (Gerry) |
| 19 | WP pane position | 4th button of the right side panel, under MIS, built like the TGT pane (Gerry) |
| 20 | Placing waypoints | Modifier + right click, map only; the game's right-click move order is skipped meanwhile (Gerry) |
| 21 | Click actions | "Map ping (click)" and "Place waypoint (click)" rebindable in the game's controls; config as fallback (Gerry) |
| 22 | Deleting waypoints | In the WP tab, own rows (Gerry) |
| 23 | Height group | GRD, 10k-50k ft, 30k default; 3k-15k m under metric (Gerry; metric steps assumed) |
| 24 | Wingman list | The share selection like TGT; Team on by default (assumption); waypoints never to the whole team (Gerry) |
| 25 | Disconnect and rejoin | Drops out, comes back with its share switch (Gerry) |
| 26 | Measuring line | Deferred, low priority (Gerry) |
| 27 | Waypoint names | WP1, WP2 per owner; highest + 1 |
| 28 | Route | One current per route on the HUD; reached within 1.5 km horizontally (assumption); done ones stay dimmed (Gerry) |
| 29 | Units | The game's own readings, one unit; HUD "WP1 - 2.1nm" (Gerry) |
| 30 | Vanilla reuse | Game's objective marker, move-order line and HUD objective markers, client-side only (Gerry, Seb) |
| 31 | Stale contacts | Faction colour for unobserved enemies, on by default (Gerry) |
| 32 | Follow waypoint | Toggle on the own aircraft, moves with it, never completes (assumption) |
| 33 | Requests | Modded teammates only, expire after 2 min (assumption) |
| - | Readable chat callout as a fallback | Idea, waits for Seb's approval |
