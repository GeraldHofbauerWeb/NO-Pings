---
kind: component
title: ColourMenu
summary: "The NO-PINGS section at the bottom of the game's colour menu: the game's category title and colour rows, filled from the active set, read on Save."
anchors:
  - path: src/Game/ColourMenu.cs
    symbol: ColourMenu
    lines: [28, 213]
    hash: sha256:26e3fd81c8a4b00d
    quote: internal static class ColourMenu
tags: [client, phase-5]
updated: 2026-12-21T01:10:26Z
author: claude
---

## What (0.9.0)
- Postfix on `LoadColorPickers`: a copy of `categoryTitlePrefab` ("NO-PINGS") and of `colorThemeTransform` without its rows, one `colorPickerPrefab` per slot, as the last children of the sections' common parent; built once per menu, refreshed (`SetValues`) on every call; both modes.
- The rows call the menu's `OnColorPickerChanged` (Save lights up) and hover methods (the tooltip).
- Prefix on `OnThemeGroupSave`: the rows into the set (a derived value left as it is stays derived); `WriteAllowed` during Save and New.
- Fallback: no section when the fields, prefabs or the parent are missing (logged once); the first build writes the colour menu dump.
