---
kind: class
title: CockpitPick
summary: A cockpit ping marks what the game's own Target Select would pick near the target designator, else the ground point in view.
anchors:
  - path: src/Game/CockpitPick.cs
    symbol: CockpitPick
    lines: [25, 203]
    hash: sha256:0acf362af4c18861
    quote: internal static class CockpitPick
tags: [client]
updated: 2026-12-19T22:55:29Z
author: claude
---

## What (verified in the 0.35 IL of `CombatHUD.TargetSelect`)
- **Point:** `targetDesignator.transform.position` (screen pixels). The physical HUD disables only its image (`HUDModeManager.ApplyModeState`) and keeps moving it, and `TargetSelect` still uses it; the screen centre stands in when the designator is missing, inactive or off screen.
- **Candidates** within 100 px (`FastMath.InRange`):
  - legacy HUD (`_drawUnitMarkers`): `CombatHUD.markers` with an enabled image;
  - physical HUD: `PhysicalHUDMarkerManager.i.ActiveMarkers` (a NativeList, read by reflection), `persistentId` through `UnitRegistry.TryGetUnit`;
  - neither: the side's `trackingDatabase`, each contact projected with `WorldToScreenPoint`, in front only.
- **Best:** the game's own `CombatHUD.AssessUnitPriority`, called through a delegate; [CockpitPickRules](../nodes/input-gate.md) has its no-weapon formula as a fallback. Never the own aircraft. What only matters for selecting (the target tab's exclusions, already selected targets) is left out.
- **Classified** like the map pick ([HoverPick.Classify](../nodes/hover-pick.md)): enemy -> target; friendly player or own aircraft -> phase 2, nothing; friendly AI or a neutral unit -> the ground at the unit.
- **No candidate:** a camera ray through the point, `Physics.Raycast` on `PhysicsLayers.StaticsMask` (the terrain mask of `PathfindingAgent.RaycastTerrain`), or the sea surface (`Datum.LocalSeaY`), whichever is nearer, at most 40 km; the sky gives nothing.
