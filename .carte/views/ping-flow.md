---
kind: mermaid
title: "Flow: player pings and server pings"
summary: Player pings go over Steam to teammates on every server and, where the server runs NO-Pings, also to the server; server pings come from the commander.
links:
  KEY: plugin
  HOVER: map-layer
  RULE: ping-rules
  P2P: steam-transport
  SRV: server-transport
  SET: ping-settings
  MAP: map-layer
  HUD: cockpit-overlay
  API: ping-api
  NOC: no-commander
  FR: wingman-store
updated: 2026-12-19T21:39:01Z
author: claude
---

Planned flow after Gerry's decisions of 2026-12-19. The settings decide what a client shows.

```mermaid
flowchart TD
    KEY["Ping key pressed<br/>(BepInEx binding)"] --> HOVER["Map layer: what is under the cursor?"]
    HOVER --> RULE{"PingRules.KindFor"}
    RULE -- "friendly player" --> FR["Friend request over Steam<br/>(the other side accepts)"]
    RULE -- "ground / enemy / self" --> P2P["Steam transport:<br/>to modded teammates, any server"]
    P2P --> SET
    RULE -- "and, if the server said hello" --> SRV["Server transport:<br/>copy of the player ping"]
    SRV --> API["PingApi"]
    API --> NOC["NO-Commander:<br/>commander and web map"]
    NOC -- "mission targets, objectives,<br/>accepted requests" --> API
    API --> SRV2["Server transport:<br/>server pings to the team"]
    SRV2 --> SET{"Ping settings:<br/>type switched on?"}
    SET --> MAP["Map"]
    SET --> HUD["Cockpit overlay"]
```
