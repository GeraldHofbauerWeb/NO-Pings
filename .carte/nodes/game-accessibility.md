---
kind: external
title: Colour menu (game)
summary: "Settings > Accessibility (AccessibilityMenu): the theme groups and their colour rows; where the NO-PINGS section goes."
tags: [game]
updated: 2026-12-21T01:10:26Z
author: claude
---

## What (0.35 IL)
- `AccessibilityMenu`: sections `colorThemeTransform`, `hudThemeTransform`, `tacScreenThemeTransform`, `menuThemeTransform`; `categoryTitlePrefab` (`CategoryTitle.Text`), `colorPickerPrefab` (`ColorPicker`: `SetValues(name, colour, tooltip)`, events `OnColorChanged`, `OnColorNameHoverIn/Out`, `Color`). `LoadColorPickers` on opening, theme switch, delete and the basic/advanced switch (basic hides HUD, TAC, MENU only).
- Save (`OnThemeGroupSave`) only for `ThemeGroup.Origin` JSON (`RefreshButtons`); built-in themes (Scriptable_Object) need New. New = copy ("default_xxxx"), switch, `SaveActiveThemeGroup`, rename field.
- Files: `persistentDataPath/themes/<theme group name>/COLOR.json, HUD.json, TAC.json, MENU.json`; Rename moves the folder, Delete removes it.
