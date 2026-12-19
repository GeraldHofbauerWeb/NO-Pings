---
kind: mermaid
title: "Flow: a ping from the key to the team"
summary: What happens when a player presses the ping key on the map, on a server with NO-Pings and on a vanilla server.
links:
  KEY: plugin
  HOVER: map-layer
  RULE: ping-rules
  SRV: server-transport
  P2P: steam-transport
  MAP: map-layer
  HUD: cockpit-overlay
  API: ping-api
  NOC: no-commander
  WING: wingman-store
updated: 2026-12-19T21:20:07Z
author: claude
---

Planned flow. The server path is the main path on our own server; the Steam path covers vanilla servers and wingman pairing.

```mermaid
flowchart TD
    KEY["Ping key pressed<br/>(BepInEx binding)"] --> HOVER["Map layer: what is under the cursor?"]
    HOVER --> RULE{"PingRules.KindFor"}
    RULE -- "friendly player" --> WING["Wingman request<br/>(Steam, other side confirms)"]
    RULE -- "ground / enemy / self" --> HELLO{"Has the server<br/>said hello?"}
    HELLO -- "yes: server runs NO-Pings" --> SRV["Server transport:<br/>team list on the server"]
    HELLO -- "no: vanilla server" --> P2P["Steam transport:<br/>direct to modded teammates"]
    SRV --> MAP["Teammates' map"]
    SRV --> HUD["Teammates' cockpit overlay"]
    P2P --> MAP
    P2P --> HUD
    SRV --> API["PingApi"]
    API --> NOC["NO-Commander:<br/>commander and web map"]
```
