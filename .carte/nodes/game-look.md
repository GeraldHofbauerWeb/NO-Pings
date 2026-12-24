---
kind: component
title: GameLook
summary: "Phase 7: the PNG and WP panels' pieces copied from the game's screens (title, outlined and red buttons, MAP OPTIONS rows, TGT list and rows), each with the TabUi look as its fallback."
anchors:
  - path: src/Game/GameLook.cs
    symbol: GameLook
    lines: [29, 1335]
    hash: sha256:48c3d760ebf2a84d
    quote: internal static class GameLook
tags: [client, phase-7]
updated: 2026-12-21T17:28:15Z
author: claude
---

## What (0.6.0)
Found at run time by type and field, never by child name; the first piece found wins, a missing or failing one keeps the TabUi look, and each element logs once (`Panels: <element>: ...`).

| Element | Game piece | Fallback |
|---|---|---|
| Title | topmost plain text of the copied screen | TabUi label |
| Outlined button | `toggleLaser`, `toggleFollowHUD`, `HUDOptions.listModes`, the two buttonPrefabs | TabUi bar button |
| Red button | TGT clear button (smallest object holding `clearButtonImage` and `Label`) | outlined, painted red |
| List | the box around `TargetListSelector.container` (ScrollRect, outline parents, scrollbar re-hooked) | `TabUi.ScrollingList` |
| Row | `TargetListSelector.unitPrefab`; box = the Selectable calling `ToggleSelect` | TabUi bar row (whole, for rows that need the box) |
| Group | the buttons' sliced outline sprite | plain column |

## Copies
`Clone`: instantiated under an inactive holder, game scripts removed except `StyleApplierBase`, every stored listener emptied; Selectables inside get the copy's click (the click goes to the nearest handler above the hit). Parts are found again by sibling-index path. A box Toggle loses its `graphic`, so only the refresh shows the check.

## Colours
Read from the theme when painted: on `AllClear`, off `colorIsOff` (#808080), red `Alert`, idle `Color.gray`, armed `Warning`, the current waypoint's icon `MapIconFriendlySelected`. `WatchTheme` registers a flag owned by the screen; the tabs repaint on the next tick, after every applier.

## Gotchas
- Field refs are fault-tolerant (`Ref`/`Read`/`Safe`): a renamed field after a game update costs that piece, not the tabs.
- The TGT list has no row highlight; the current row's tint is the mod's (decision 65).

## 0.7.0
`Choice` takes `editable` (greyed via `LookButton.SetDisabled`, clicks ignored) and a chosen index of -1 (none lit); `LookRow.SetSelected` outlines the selected row with the buttons' sprite (a brighter row without it).

## 0.8.0
- **List margins** (Seb's clipping): `MeasureMargins` on the live TGT list (the widest sliced outline less the viewport's inset, plus 4 px; the scrollbar where it lies over the viewport; never less than the game's padding) sets the copied content's padding; `ListMargins` goes to the log and the panel dump.
- `List(fill)` (the box takes the rest of the screen and stays when empty), `ListNote` (a note inside a list box), `LookRow.SetIconFrame` (the unit ping's frame), `Title` auto-sizes, `TitleFits`, the theme's side icon colours.

## 0.10.0
`Title(…, height)` (the TGT title's height), `ClearStyle(…, size)` (the TGT clear button's size, two lines); `FindTitle`, `FindListTemplate`, `FindClearTemplate`, `RectIn` are internal for `TgtLayout`.

## 0.10.1 (phase 13)
- `Title(parent, source, text, measures, tab)`: a holder of the TGT title's height, the copy at the TGT title's left edge and width, its text settings copied exactly (auto-sizing only as the TGT title has it, never above its shown size); `TitleFits` at the TGT size (`PanelTitle`); `TitleReport` for the dump.
- `LookRow` keeps the template's name and distance texts as empty placeholders; `Name` is the RowLine's main label, `Line` the right group; `AddButton` registers with the RowLine.
- List margins: the scrollbar is no longer in the right padding (RowLine takes it off while it shows).

## 0.11.1
`DrawnTgtRowSizes`: the sizes of the TGT rows the game has drawn (auto-size done).

## 0.12.0
`Same` is internal (PingBoxes maps the lock box prefab's parts to its copy).

## 0.14.2-0.14.4
`ScreenScale(t)`: a text's scale on screen; `DrawnTgtRowSizes` reports drawn sizes times it (0.14.2, the coordinator).

## 0.17.1 (phase 27)
`TgtButtonText` gives a button the TGT clear button's text settings (fixed size as drawn, no shrinking): used by `ClearStyle` (PNG) and `EqualButton` (WP).
