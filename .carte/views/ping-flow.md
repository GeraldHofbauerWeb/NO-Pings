---
kind: mermaid
title: "Flow: player pings and server pings"
summary: Player pings go from the binding through the ping service to modded teammates over Steam (built); server pings come from the commander in phase 4.
links:
  KEY: ping-input
  HOVER: hover-pick
  RULE: ping-rules
  SVC: ping-service
  BOOK: ping-book
  P2P: steam-transport
  WIRE: ping-wire
  PEER: peer-roster
  SRV: server-transport
  SET: ping-settings
  MAP: map-layer
  HUD: cockpit-overlay
  API: ping-api
  NOC: no-commander
  FR: wingman-store
  SUP: input-patches
updated: 2026-12-19T22:26:13Z
author: claude
---

Phase 1 is built up to the Steam transport and both views; the dashed parts are planned (friends in phase 2, the server path in phase 4).

```mermaid
flowchart TD
    KEY["PingInput: binding fired<br/>(armed on the open map)"] --> HOVER["HoverPick: unit icon within 100 px?"]
    KEY -. "owns the press" .-> SUP["InputPatches: game's select/deselect skipped"]
    HOVER --> RULE{"PingRules.KindFor"}
    RULE -. "friendly player / self (phase 2)" .-> FR["Friend request, follow waypoint"]
    RULE -- "ground / enemy" --> SVC["PingService"]
    SVC --> BOOK["PingBook"]
    SVC -- "NOP1 lines" --> P2P["Steam transport<br/>(SteamNetworkingMessages)"]
    P2P --- WIRE["PingWire"]
    P2P --- PEER["PeerRoster: hello, ack"]
    P2P -- "checked messages from teammates" --> SVC
    SVC -. "phase 4: copy to the server" .-> SRV["Server transport"]
    SRV -.-> API["PingApi"] -.-> NOC["NO-Commander"]
    BOOK --> SET{"Ping settings:<br/>type switched on?"}
    SET --> MAP["Map layer"]
    SET --> HUD["Cockpit overlay"]
```
