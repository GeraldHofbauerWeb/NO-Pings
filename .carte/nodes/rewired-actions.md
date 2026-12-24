---
kind: class
title: RewiredActions
summary: "Puts the mod's keys into the game's own controls settings: a Rewired action category NO-Pings with the Ping modifier (Left/Right Alt) and three unbound direct actions."
anchors:
  - path: src/Game/RewiredActions.cs
    symbol: RewiredActions
    lines: [34, 411]
    hash: sha256:65b66bcc1ecba18a
    quote: internal static class RewiredActions
tags: [client]
updated: 2026-12-20T02:51:22Z
author: claude
---

## What (verified in the 0.35 IL)
- **Before Rewired starts** (prefix on `MainMenuResourceLoader.CreateRewiredInstance`, which reads the Rewired prefab's data and then instantiates it): the action category "NO-Pings" (id 4096) and the actions "Ping modifier" (4097), "Ping", "Unping last", "Clear all pings" (4098-4100) go into the serialized fields `actions`, `actionCategories`, `actionCategoryMap`; the category goes into the ControlMapper mapping set that lists the game's `Select`.
- **Default keys at run time:** a keyboard `ActionElementMap` built from a key code looks it up through `Rewired.Keyboard`, which does not exist before Rewired runs (0.2.2 failed there with a NullReferenceException, leaving the actions unbound). `InputManager_Base.Awake` starts Rewired inside `Instantiate`, and Rewired's start calls `UserDataStore.Initialize`, whose `OnInitialize` loads all players' saved maps; so a postfix on `CreateRewiredInstance` runs after the load. It adds Left Alt, then Right Alt with the public `ControllerMap.CreateElementMap(action, Pole, KeyCode, modifiers)` to the keyboard map of that map category, decided by [ModifierDefaults](../nodes/modifier-defaults.md), and saves only that map one frame later (`UserDataStore.SaveControllerMap` writes the data store's file); never a full `Save`, which could write joystick data not loaded yet. A first-frame check covers a late Rewired.
- **Restore defaults:** ControlMapper's only call to `MapHelper.LoadDefaultMaps`; a postfix for the keyboard adds the keys again.
- **Saved bindings:** `ControlMapper.Close` saves through `ReInput.userDataStore`; ids are fixed and far above the game's own.
- **Off switch:** `Controls.InGameControls = false` skips the injection; `Mod` is then the Alt keys.
- `FromLeftOrRightMouse`: a direct action fired from the left or right mouse button counts on the map only.

## Why
Gerry (2026-12-20): the keys belong in the game's controls settings, with the defaults as before. Rewired's mouse maps carry no modifier keys, so Alt + mouse 5 cannot be one Rewired binding: the modifier is an action of its own, held with the game's Select or Cancel.

**0.3.0:** two click actions, "Map ping (click)" (4101) and "Place waypoint (click)" (4102). Their left and right mouse buttons are added at run time to the player's mouse map of the menu's map category (`Controls.DefaultClicksApplied`, again after "Restore defaults" for the mouse); Rewired keeps the game's own actions on the same buttons. When that fails the click state is Fallback and the bindings are rebuilt with the mouse buttons. Saves of keyboard and mouse maps queue up.

**0.3.7:** a direct "Place waypoint" action (4103, unbound, no modifier; Seb).

## 0.17.0 (phase 26)
Six rows: Ping modifier, Set ping, Remove ping, Set ground ping (4105), Lock all pings, Set waypoint. `EnsureActionKeys` gives P to Set ping and O to Set waypoint once, only while the action is unbound and the key is free (`Controls.DefaultActionKeysApplied`). The click actions 4101 and 4102 and "Clear all pings" (4100) are `Retired`: known to Rewired so saved maps load, not assignable (hidden in the menu), their bindings deleted by `DropRetired`.

## 0.17.1 (phase 27)
`KeyOf(action)` names the first bound key (keyboard, mouse, stick), `ModifierName` the modifier's or "Alt" in the fallback; used by the hints.
