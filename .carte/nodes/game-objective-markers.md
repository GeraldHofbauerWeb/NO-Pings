---
kind: external
title: Objective markers (game)
summary: The game's objective markers on the map (ObjectiveMarkerManager/ObjectiveMarker) and the HUD (ObjectiveOverlayManager, PhysicalObjectiveOverlay), fed by MissionPosition results.
tags: [game]
updated: 2026-12-20T01:31:19Z
author: claude
---

`MissionPosition.GetAllPositionsResults` clears the list and adds the faction's active objectives; `ResultForPosition` builds a result for any position. Objective completion (`ReachWaypointsObjective.CheckComplete`) runs on the server; the objective lists (`activeObjectiveNames`, `activeObjectiveData`) are server-owned SyncLists.
