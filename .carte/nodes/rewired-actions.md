---
kind: class
title: RewiredActions
summary: "Puts the mod's keys into the game's own controls settings: a Rewired action category NO-Pings with a ping modifier and three direct actions."
anchors:
  - path: src/Game/RewiredActions.cs
    symbol: RewiredActions
    lines: [28, 214]
    hash: sha256:abd1576327519db6
    quote: internal static class RewiredActions
tags: [client]
updated: 2026-12-19T23:24:02Z
author: claude
---

## What (verified in the 0.35 IL)
- **Hook:** `MainMenuResourceLoader.CreateRewiredInstance` reads the Rewired prefab's `InputManager.userData` and then instantiates it, which starts Rewired. BepInEx is done loading before that (Player.log). A prefix adds to the prefab's data:
  - the action category "NO-Pings" (id 4096) and the actions "Ping modifier" (4097, default Left and Right Alt), "Ping", "Unping last", "Clear all pings" (4098-4100, unbound), through the serialized fields `actions`, `actionCategories`, `actionCategoryMap` (the setters are internal);
  - the modifier's default keys in every keyboard map of the map category the controls menu shows;
  - the category in the ControlMapper mapping set that lists the game's `Select` (`_mappingSets`, by reflection).
- **Controls menu:** ControlMapper lists the user-assignable actions of each action category in a mapping set and names them by `descriptiveName`.
- **Saving:** `ControlMapper.Close` saves through `ReInput.userDataStore`; `UserDataStore_KeyValue.LoadControllerMap` adds the defaults of actions it has not seen (`AddDefaultMappingsForNewActions`), so the Alt default arrives in saved maps too; "Restore defaults" calls `LoadDefaultMaps`.
- **Ids** are fixed and far above the game's, so actions a game update adds cannot take over saved NO-Pings keys.
- `FromLeftOrRightMouse`: a direct action fired from the left or right mouse button counts on the map only.

## Why
Gerry (2026-12-20): "bindings should be in the control settings". Rewired's mouse maps carry no modifier keys, so Alt + mouse 5 cannot be one Rewired binding: the modifier is an action of its own, held with the game's Select or Cancel.
