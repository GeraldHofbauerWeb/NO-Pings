# NO-Pings: plan

Status 2026-12-20: phase 1 is built (0.2.0 to 0.2.4). Phases 2 and 3 are built as 0.3.0 (wingmen, waypoints, the WP
tab, stale contacts; the measuring line is deferred) and wait for the in-game test. Spec by Seb and Gerry (Discord,
2026-12-19 and 2026-12-20), research against game 0.35 (build 7890779edb9c).

## What the mod does

Input happens on the in-game map and, for pings, in the cockpit too (Gerry, 2026-12-20). Pings and waypoints show on the
map and in the cockpit.

- **Ping key, by what is under the cursor:**
  - empty ground pings the team;
  - an enemy unit is designated as a target;
  - a friendly player is asked to become a wingman;
  - your own aircraft sets a follow waypoint for your wingmen.
- **Wingmen ("friends"):**
  - both sides confirm;
  - several at once;
  - kept by Steam ID across rounds and independent of the server (Gerry, 2026-12-19).
- **Waypoints** (Gerry, 2026-12-20): modifier + right click on the map places WP1, WP2 ... at the height chosen in the
  WP tab. Only you and the wingmen you selected see them. Each route has one current waypoint, the only one on the HUD
  ("WP1 - 2.1nm"); flying within the arrival radius completes it and the next becomes current. The map shows all of
  them, done ones dimmed.
- **WP tab on the map** (4th button of the right side panel, decision 19), built like the target tab:
  - page "Route": the height group (GRD, 10k to 50k ft), the waypoint list (`[x] WP1  30k ft  12.4km`, check box =
    shown on map and HUD, a click makes it current, delete on own rows), a clear button (decision 35), the arrival
    radius, a "Route lines" switch (decision 37);
  - page "Wingmen": "Team" (pings to the whole team or only to the selected wingmen), the wingmen on the server with
    colour and check box (who gets your waypoints, and your pings with Team off), remove, open requests with accept
    and decline.
- **Measuring line:** click, draw, click; shows km and nm. Deferred, low priority (decision 26).
- **Outdated contacts** (decision 51): an enemy contact whose position the game no longer calls accurate turns a light
  grey-red on the map at once, no fade; a parked unit seen once stays red.
- **Bindings** (Gerry, 2026-12-19 and 2026-12-20), set in the game's own controls settings (Controls > Edit bindings >
  NO-Pings): a "Ping modifier" (default Left or Right Alt) held with the game's own actions, plus optional direct keys
  "Ping", "Unping last" and "Clear all pings" (unbound by default):
  - ping: modifier + `Select`, or modifier + left click on the map;
  - unping your last ping: modifier + `Cancel`, a short press;
  - clear all your pings: modifier + `Cancel`, held.

  - place a waypoint: modifier + right click on the map (0.3.0), or the direct "Place waypoint" action (0.3.7, unbound;
    on the map at the cursor, in the cockpit at the point the cockpit ping would mark).

  The clicks are actions of their own in the same category, "Map ping (click)" (default left mouse button) and "Place
  waypoint (click)" (default right mouse button), so they can be rebound too (decision 21). The BepInEx config still
  holds the combinations (`Mod+Select, Mod+NOPingsMapClick`, `Mod+NOPingsWaypointClick`, `Mod+Cancel`,
  `Mod+Cancel:hold`, `Mod` being the modifier), for players who want fixed keys instead.

  A press counts on the open map (cursor on the map) or in the cockpit (flying, map closed). On the map a ping marks what
  is under the cursor; in the cockpit what the game's own Target Select would pick near the target designator, else the
  ground point in view. Bindings on the left or right mouse button act on the map only, because those buttons are Fire
  and Free Look in the cockpit.

  `Select` and `Cancel` are the game's own actions ("Target Select" and "Target Cancel" in its controls menu). So the
  pings follow the player's game bindings, and the scheme mirrors the game, where a short Cancel deselects the last
  target and a held one deselects all. The hold time is the player's own press delay (`PlayerSettings.pressDelay`). A
  keyboard key or a mouse button, each with modifiers, works too. The format is parsed in `Core/Binding.cs`. While the
  modifier is held, the game's own select and deselect (`ExtraUiInput.Update` → `CombatHUD.DeselectLast`/`DeselectAll`,
  the map's `SelectFromMap` and icon click, the cockpit's `CombatHUD.TargetSelect`) must not fire.
- **Settings on the map** (Gerry, 2026-12-19 and 2026-12-20), the "PNG" tab with two pages:
  - "Pings", the page it opens on: the active pings (kind, sender, distance, time left), a click centres the map, own
    pings can be removed one by one, "Clear my pings";
  - "Settings": which ping types show (on by default: mission targets, accepted requests, objectives, player pings), the
    fade of unseen enemies and its time, the lifetimes of ground pings and target designations, the pings per player, the sounds.

  The wingmen, the player colours (yours included; a default from the Steam ID, adjustable) and the requests are on the
  WP tab.

## Transport: two kinds of pings (Gerry, 2026-12-19)

The mod is optional. It adds no version tag, so the server list does not split. Players without the mod see nothing and
are not affected.

| Kind | Comes from | Carrier |
|---|---|---|
| **Player pings** | Other players | Steam directly between clients, on every server: `SteamNetworkingMessages` from Steamworks.NET, through Valve's relay network (Steam Datagram Relay). |
| **Server pings** | The server, i.e. the Claude commander: mission targets, objectives, accepted requests | Mirage, one string message type, only on a server that runs NO-Pings. |

- **Steam path:**
  - The game already sets up the relay.
  - Teammates come from `UnitRegistry.playerLookupSteamId`.
  - The receiver checks the sender's team before it shows anything.
  - Relayed or direct is Steam's choice, not the mod's: neither the game nor the mod sets any Steam networking config,
    so the default applies (`P2P_Transport_ICE_Enable` = "use the player's Steam setting"). As far as known, Steam
    then allows a direct connection, which shows both players each other's IP address, only between Steam friends.
    Forcing relays would take a global setting that also changes the game's own server connection (open, phase 1
    test: the debug log says per teammate whether the session is relayed or direct).
- **Server path:** the server says hello first, and clients send only after that. A client then also sends a copy of
  each player ping to the server (the server half's book). The commander does not see or use them: player pings are
  for comms between players only (decisions 6b and 136).
- **Friends** (wingmen) pair over Steam: mutual, several, kept as Steam IDs on each client, so they outlive rounds and
  servers. Both players must be online for a request to arrive; Steam keeps no messages.
- **Chat is not a carrier** (Gerry): every player would see the lines.
- **No chat fallback** (Seb, 2026-12-20): pings never go into the game chat; the readable team-chat callout idea is
  dropped.
- **Never send a Mirage message to a vanilla server.** An unknown message costs the client an error, then a kick, then
  "Error Auto Ban".

## Game hooks (0.35, from the IL)

- **Map:**
  - `DynamicMap`: `iconLayer`, `mapDisplayFactor`, `TryGetCursorCoordinates`, `IsCursorInMapRectangle`. The hover pick
    copies the nearest-icon search of `SelectFromMap`.
  - The tabs are `VirtualMFD` and `MFDScreen`; the target tab is `TargetListSelector`.
  - Do not replace `MapControls`; it changed in 0.35. 0.3.0 only swaps its one `Input.GetMouseButtonDown` call (the
    right click that gives move orders) for a wrapper (transpiler, `InputPatches.MapControlsPatch`).
- **Stale contacts:** postfix `UnitMapIcon.GetColor` (enemy and not `TrackingInfo.Observed()`: blend the theme's
  hostile colour toward yellow by the time since `lastSpottedTime`) and `UpdateIcon` (repaint).
- **Cockpit:** a screen-space overlay via `mainCamera.WorldToScreenPoint`, so it works in both HUD modes.
  `CombatHUD.HighlightMarker` can flash a designated target.
- **Free information:** every client already receives teammates' selected targets (`RpcSetStationTargets`).
## Phase 0 results (runtime dump, 2026-12-19, Gerry's game, 3440x1440)

- **Side panels:**
  - the left column holds PALA, MAP, HUD; the right column holds BDF, TGT, MIS;
  - each column has three more buttons without a screen, shown as `-`;
  - the **WP tab takes the bottom-right one** (`rightButtons[5]`), the spot in Seb's spec;
  - the ping settings and friends can take a free left button.
- **Colours** (spectator colours = `Faction.color`):
  - Boscali `#A76BFF` (violet), Primeva `#FFB800` (orange);
  - map icons: hostile `#FF4035`, friendly `#2AA3FF`, neutral `#808080` (as seen on screen; the theme values the
    colour menu shows are `#FF140A`, `#008FFF`, `#808080`, see phase 5: the map draws its icons lighter).
  - Seb's "red becomes orange" held for stale Primeva contacts only; 0.3.4 fades stale contacts instead (decision 31).
- **Input:**
  - Gerry's mouse bindings: Target Select on mouse button 5, Target Cancel on mouse button 4;
  - left mouse is Fire, right mouse Free Look, mouse button 3 is Camera Jump and Center View.

## NO-Commander

- **API:** NO-Pings ships `public static class PingApi`, server side:
  - `Place`, `Remove`, `Snapshot`, `Waypoints`, `Wingmen`;
  - events, plus an `ApiVersion`.
- **NO-Commander side:**
  - a soft dependency with one adapter class `MapPings`, and a bridge route `GET /v1/pings`;
  - the sidecar adds `pings` and `waypoints` to `/api/map/view`, and `map.js` gets a layer: the global map shows all
    sides, a faction view shows that side;
  - server pings from the commander: mission targets (markers for `assign_mission`, as in the GCR days). No free
    marker tool (Gerry). Objectives with a position and accepted requests were dropped in phase 24 (Seb, 2026-12-22);
  - players' pings do not reach the commander: they stay between players (decisions 6b and 136).
- **Rules text** goes through the Playbook for Seb's review.

## Phase 1 as built (2026-12-20)

- **Core** (Unity-free, tested): `Ping`, `PingBook` (cap per player, lifetime per kind, remove-last, clear, sweep),
  `PingWire` (one ASCII line, prefix `NOP1`, max 1000 bytes, strict decoding), `ChordTracker`/`BindingSet` (short
  versus hold), `PeerRoster` (hello back-off), `RateLimiter`, `PingLook`, `ScreenEdge`.
- **Steam transport:** `SteamNetworkingMessages` on channel `0x4E4F50`. Hello to every teammate after 0, 3, 7, 20 and
  60 s, then silent; whoever answers gets the own active pings. Pings carry their age, not a time stamp.
- **Input:** armed on the maximized map with the cursor on the map itself (not on a side panel), or in the cockpit (the
  local aircraft alive and shown by `CombatHUD`, `GameManager.flightControlsEnabled`); never while typing, with the chat
  or the game menu open. Left and right mouse bindings only on the map. While a press is owned, the game's map click
  (`UnitMapIcon`/`AirbaseMapIcon.ClickIcon`), `CombatHUD.TargetSelect` and the Cancel reactions inside
  `ExtraUiInput.Update` are skipped.
- **Cockpit pick:** as `CombatHUD.TargetSelect` does it: HUD markers (legacy) or the physical HUD's active markers, else
  the side's tracked contacts, within 100 px of the target designator, best by the game's `AssessUnitPriority`, never
  the own aircraft. Without one, the ground where the view ray meets the terrain or the sea, at most 40 km away.
- **Map, cockpit, tab:** markers under `iconLayer`; a screen-space overlay with edge arrows and km/nm; the "PNG" tab on
  the first free left side-panel button (a stripped copy of the HUD tab) with the pages "Pings" (`SetMapTarget` on a
  click, as the game's objective list) and "Settings" (toggles and steppers, stored in the BepInEx config).
- **Controls in the game's settings:** a prefix on `MainMenuResourceLoader.CreateRewiredInstance` adds the action
  category "NO-Pings" with four actions (fixed ids from 4096) to the Rewired prefab's data before Rewired starts, and the
  category to the ControlMapper mapping set that shows `Select`. The modifier's default keys (Left Alt, Right Alt) cannot
  be built before Rewired runs (a keyboard binding needs `Rewired.Keyboard`; 0.2.2 failed there), so a postfix adds
  them after Rewired's start, which loads the saved bindings synchronously, and saves that keyboard map once. A flag
  (`Controls.DefaultKeysApplied`) keeps a deliberate unbind; "Restore defaults" adds them again. Without the actions, or
  when the keys cannot be added, `Mod` means the Alt keys. `Controls.InGameControls = false` switches all of it off.
- **Assumptions for Gerry and Seb** (config values, see the table): ground pings 90 s, target designations 300 s, at most
  5 per player; own pings always show, even with player pings switched off; a designation goes when its target is
  destroyed; a binding without a hold partner fires on the press, one with a hold partner on the release.

## Phases 2 and 3 as built (0.3.0, 2026-12-20)

- **Core** (tested): `FriendBook` (request, accept, decline, remove, 120 s timeout, saved as one config line),
  `PlayerColours` (0.3.6: a palette of eight; the default from the Steam ID, the viewer's pick kept per Steam ID),
  `ShareRules` (who gets what), `RouteState` (current, done, hidden, arrival), `WaypointHeights`, `WaypointList` (the
  WP tab's rows), `StaleFade` (0.3.4), `ClickActions`. `PingWire` has five new lines: `W` waypoint (number, height in
  metres or `G`), `F` request, `K` answer, `U` unfriend, `X` take back my waypoints. Decoding stays strict.
- **Sharing:** pings go to every modded teammate while "Team" is on, else to the selected wingmen; waypoints and the
  follow waypoint only to the selected wingmen. A wingman's waypoints are taken only from a wingman and shown only
  while he is selected. Deselecting one sends him `X`, selecting him or a new pairing sends him the own waypoints, and
  so does the hello after he rejoins. Requests and answers are only accepted from teammates who run the mod.
- **Vanilla reuse** (Gerry and Seb, 2026-12-20). The waypoints are drawn with the game's own pieces, client-side:
  - map marker: a copy of the objective marker a mission's "reach waypoint" objective uses
    (`ObjectiveMarkerManager.markerPrefab` with its `waypointObjective` sprite and `objName` label);
  - route line: the move-order line (`DynamicMap.mapWaypointVector`), placed by the game's `MapWaypoint.PlaceMarker`
    (angle, length, zoom compensation);
  - HUD: the game's objective markers in both HUD modes (`ObjectiveOverlayManager`, `PhysicalObjectiveOverlay`). A
    postfix on `GetAllPositions` appends each route's current waypoint as a `MissionPosition.PositionResult` without
    an objective (`MissionPosition.ResultForPosition`); the game draws it with its own off-screen pointer, and the text
    postfixes rename "Waypoint 2.1nm" to "WP1 - 2.1nm". When the game's markers do not run (no mission runner), the
    mod's own cockpit overlay draws the current waypoints instead.

  Not reused: the mission-editor waypoint itself (`ReachWaypointsObjective`, `MissionManager` objectives). Objectives
  live in server-owned lists (`activeObjectiveNames`, `activeObjectiveData`), their completion runs on the server and
  counts for the score, so a client-made one would change mission state. The copies made here go into no game list,
  `DynamicMap.waypoints` and the objective marker manager's list included, and lose every game script. A mission with
  waypoints of its own shows them as before; the mod's waypoints come on top, labelled "WP1" and coloured. With the
  HUD set to show one objective, the mod's current waypoints are shown as well. The arrival test copies the idea of
  `ReachWaypointsObjective.CheckComplete` (the aircraft within the waypoint's range, 50 m by default there, 3D, on the
  server) but runs on the client, horizontally, with 1.5 km by default.
- **Outdated contacts** (0.3.4 as a red-to-yellow fade; since 0.4.4 the game's own test and one colour, decision 51): a
  contact is current while `FactionHQ.IsTargetPositionAccurate(unit, 20)` holds for the map's side, i.e. seen within
  4 s (`TrackingInfo.Observed()`) or its last known position still within 20 m of the unit, the test behind the HUD's
  outdated markers (`HUDUnitMarker.UpdateVisibility`) and the map tooltip's speed and heading. When it is not, the
  postfix on `UnitMapIcon.GetColor` mixes the theme's `MapIconHostile` half and half with light grey (`#DF6A65` for
  the vanilla theme's `#FF140A`); a postfix on `UpdateIcon` repaints an icon once when that flips. "Mark outdated enemies" is on the PNG
  settings page, below the footnote of the starred rows.
- **Rewired:** two more actions (4101, 4102). Their mouse buttons are added at run time to the player's mouse map, as
  with the modifier's keys (`Controls.DefaultClicksApplied`, "Restore defaults" adds them again). Without them the
  config falls back to Mouse0 and Mouse1. Rewired allows the game's Fire on the same button; the mod's actions act
  only with the modifier held on the map.

## Phase 4 as built (0.4.0, 2026-12-20): the server half and PingApi

- **PingApi** (`NOPings.Api`, `ApiVersion` 1, committed first for NO-Commander): `ServerActive`; `PlaceServerPing`,
  `RemoveServerPing`, `ClearServerPings` with `ServerPingKind` (MissionTarget, AcceptedRequest, Objective, the client
  toggles); snapshots `Pings`, `Waypoints`, `Wingmen` (null team = all) as immutable records without Unity types; events
  `PlayerPingPlaced` and `PlayerPingRemoved`. Main thread only; never throws into the caller.
- **Mirage carrier** (verified in the 0.35 IL): one message `NOPingsLine` (a NOP1 line), its serializer set by hand
  (`Writer<T>.Write`, `Reader<T>.Read` have public setters), `MessagePacker.RegisterMessage<T>()` (id =
  `StableHash(FullName) & 0xFFFF`; it throws on a clash, then the server path stays off). Handlers on
  `NetworkServer.MessageHandler` (authenticated only) and `NetworkClient.MessageHandler`; sent with `INetworkPlayer.Send`
  and `NetworkClient.Send`; the connection's player through `PlayerHelper.TryGetPlayer`.
- **The server speaks first:** a hello to every authenticated connection after 0, 2, 5, 15 and 45 s until it answers.
  A vanilla client only logs the unknown message: Mirage counts errors on the server's side of a connection only
  (`NetworkClient.Connect` makes its server connection without an error limit). A client sends nothing over Mirage
  before the hello, so it never talks to a vanilla server. A client answers every hello it gets, with its full copy:
  the server repeats the hello only while it has not taken an answer, which happens when the first answer came
  before the player object existed on the connection (seen in the host test, 0.4.1).
- **From the clients:** copies of their own pings, waypoints (with the follow waypoint), wingman list, Team switch and
  route state (current, done), sent with the hello's answer and on every change. Each line's sender must be the
  connection's player; the team is the server's (`Player.HQ`), never claimed; 120 lines burst, 10 per second per
  connection. A side change drops the old side's copies, a new mission clears everything.
- **To the clients:** the commander's server pings for their team (label, kind, TTL), and the team pings of teammates
  who share with the team, relayed so they arrive where Steam's peer-to-peer path does not. On the hello's answer, a
  side change or a new mission: the team's full state. Clients show server pings under their source's toggle, in the
  HUD's objective green `#00FF00` (apart from the player palette), labelled with their text ("Commander" without one).
- **Dedup:** the book keys pings by (sender, id), so a ping over Steam and from the server's relay is one ping; a
  removal or clear is remembered for 60 s, so a late copy does not bring it back. Server pings only come from the
  server (their sender is no Steam account).
- **Headless:** no `BepInProcess` filter any more (the Linux dedicated server is another process; NO-Commander has none
  either). In batch mode only the server half runs: no Harmony patches, no map, HUD, input or Steam client parts.
- **Left out until Seb decides:** no early tick for player pings, no "/ffe pinged", no pings in the round log or AARs;
  NO-Commander gets only the plain events.

## Phase 5 (plan, Seb 2026-12-20): NO-Pings colours in the game's accessibility settings

Seb: every NO-Pings colour gets its own section at the very bottom of the game's colour settings, fully adjustable in
the same range and fashion as the game's own colours, so it fits in seamlessly. Seb gives the default choices.

### How the game does it (0.35 IL)

- **Menu:** `AccessibilityMenu` (settings, Accessibility). Four sections, each a `Transform` with a list of
  `NuclearOption.UI.ColorPicker` rows: `colorThemeTransform`, `hudThemeTransform`, `tacScreenThemeTransform`,
  `menuThemeTransform`. A section title is a copy of `categoryTitlePrefab` (`CategoryTitle`), a row a copy of
  `colorPickerPrefab`. `LoadColorPickers()` fills them through `UpdateOrAddColorPickers(pickers, parent, list)`, where
  each entry is a `Tuple<string name, Color colour, string tooltip>`, set with `ColorPicker.SetValues(name, colour,
  tooltip)`.
- **One row:** name (hover shows the tooltip in the menu's tooltip box), colour preview, three sliders H, S, V, each
  0 to 255 in whole numbers with its own number field and a gradient background (`Color.HSVToRGB(h/255, s/255,
  v/255)`), and an RGB hex field. Opaque only: `SetValues` sets alpha 1, the hex field is `ToHtmlStringRGB`.
- **Basic and advanced:** `themeGroupSliderToggle` switches. Basic shows five base colours only (Primary = All Clear,
  Secondary = friendly, Warning, Danger, Neutral) and hides the HUD, TacScreen and Menu sections;
  `ApplyBasicModeColorDerivation` derives the full theme from the five in HSV. Advanced shows every colour of the
  colour theme ("HUD Unit Hostile", "Map Icon Hostile Selected", "Target Ping", "Chat System" …, each with a one-line
  tooltip such as "Color of hostile unit icons on the map.") and the three other themes.
- **Theme groups:** a dropdown of saved themes with New, Rename, Save, Delete and Open folder. A change only marks the
  theme edited (`OnColorPickerChanged`); **Save** (`OnThemeGroupSave`) collects every picker, writes the theme
  (`ThemeManager.SaveActiveThemeGroup`: `persistentDataPath/themes/<id>/COLOR.json`, `HUD.json`, `TAC.json`,
  `MENU.json`) and fires `ThemeManager.ThemeGroupChanged`. `ThemeManager.Vanilla` is the built-in theme.

- **Theme values** (active theme 'vanilla', read from the game server's ThemeManager through NO-Commander, 2026-12-20):
  Map Icon Friendly `#008FFF`, Hostile `#FF140A`, Neutral `#808080`, Friendly Selected `#00FF00`, Hostile and Neutral
  Selected `#FFEB04`. The map draws icons lighter than these (Gerry's screenshots: hostile about `#FF4C4A`, hostile
  selected about `#FFF35A`), so a colour picked in the menu looks a little brighter on the map.
- **Colour test document:** `~/Sync-Projekte/NuclearOption/design/no-pings-colours.sketch` (Lunacy), rebuilt by
  `make_sketch.py` there: every colour as a document colour variable, units placed on an empty map and on Gerry's
  screenshot, the swatches, and every aircraft icon in every state.

### Plan

1. **Runtime dump first** (as in phase 0): the menu's hierarchy, the common parent of the four sections (the scroll
   content the new section goes into, last), the title and row prefabs, and what Save does with an unedited premade
   theme. Not in the IL, only in the prefab.
2. **Core model `PingColours`** (Unity-free, tested): the list of NO-Pings colour slots, each with an id, the name and
   tooltip in the game's style, Seb's default, and an optional rule for basic mode (derived from one of the five base
   colours, like the game). JSON load and save, hex parsing, unknown or broken entries fall back to the default.
3. **The section:** a Harmony postfix on `LoadColorPickers` adds, as the last child of the scroll content, a copy of
   the game's category title ("NO-PINGS") and a section built like `colorThemeTransform`, with one copy of the game's
   `colorPickerPrefab` per slot. The rows are the game's own, so sliders, number fields, hex field, gradients and
   tooltip box behave exactly like the game's. Their changes call the menu's own `OnColorPickerChanged` (the Save
   button lights up), the hover events its tooltip methods.
4. **Saving with the theme:** a postfix on `OnThemeGroupSave` writes the rows to
   `persistentDataPath/themes/<id>/NOPINGS.json` next to the game's files, and NO-Pings applies them at once. Switching,
   copying (`CopyActiveThemeGroupWithNewId`), renaming and deleting a theme carry the file along. A theme without the
   file (the vanilla theme, premade themes, older themes) uses the defaults. `ThemeGroupChanged` reloads.
5. **Applying:** one place hands every colour to the code that draws it (map layer, minimap, cockpit overlay, edge
   arrows, HUD waypoint markers, route lines, PNG list shapes, WP swatches, outdated contacts). Alpha stays the mod's
   (label and fade alphas), as in the game, where the picker is opaque.
6. **Tests:** model defaults, JSON round trip, broken files, basic-mode derivation; in the game: the section sits last,
   rows behave like the game's, Save stores and applies, a theme switch changes the colours, the vanilla theme gives
   the defaults.

### Colour slots (current colours; Seb gives the defaults)

| Slot (name in the menu) | Today | Used for |
|---|---|---|
| Player colour 1 … 8 | `#FFFFFF`, `#40FFFF`, `#FF40FF`, `#40FF9F`, `#A98BFF`, `#FF8FD0`, `#A0FF50`, `#E6C8FF` | The palette a player's colour comes from (default from the Steam ID, the swatch in WP > Wingmen cycles through it): their pings, waypoints, route lines, edge arrows and labels everywhere |
| Commander: Mission target / Accepted request / Objective (three slots, Seb) | `#00FF00` each today (an assumption) | Server pings from the Claude commander |
| Map Icon Wingman | `#00FFFF` (Gerry, 2026-12-20) | A wingman's aircraft on the map and the HUD (phase 6) |
| Map Icon Outdated | `#DF6A65` (the vanilla theme's Map Icon Hostile `#FF140A` mixed half with light grey) | Enemy contacts whose position the game no longer calls accurate |
| Enemy unit ping frame / Friendly unit ping frame | `#FF7A00` / `#2F5BFF` (phase 11) | The frame around a pinged unit's NATO icon on the HUD and the map |

The PNG and WP panels keep taking the game's own HUD and menu colours (they follow any theme already) and get no
slots of their own, unless Seb wants them.

### Seb's answers (2026-12-20)

1. **Defaults:** today's colours (Seb, 2026-12-21); the three commander slots start at `#00FF00`.
2. **Per theme group:** `NOPINGS.json` next to the theme's own files; switching theme switches the NO-Pings colours.
3. **Basic mode too:** the NO-Pings section shows in basic and advanced mode.
4. **Commander markers: one slot per type:** Mission target, Accepted request, Objective.
5. **Label outline and map label backing stay fixed** (black), no slots.

### Built (0.9.0, 2026-12-21)

- **What the IL says:**
  - **Where:** `AccessibilityMenu` is the Accessibility page of the game's settings, in the main menu and in a mission.
    `Awake` switches to the saved theme and calls `LoadColorPickers`, which runs again on a theme switch, after Delete
    and on the basic/advanced switch (`OnSliderToggleChanged`); in basic mode it hides the HUD, TAC and MENU sections
    only. Rows are `colorPickerPrefab` copies (`UpdateOrAddColorPickers`) with public `SetValues` and the events
    `OnColorChanged`, `OnColorNameHoverIn`, `OnColorNameHoverOut`; `SetValues` sets the sliders without notifying.
  - **Folder:** a theme group lives in `persistentDataPath/themes/<theme group name>/` (its Unity object name, not the
    id; `ColorTheme.SaveToJson`, `Theme.SaveToJson`).
  - **Save:** the button works only for `ThemeGroup.Origin` = JSON (`RefreshButtons`); vanilla and the premade themes
    (Scriptable_Object) cannot be saved, renamed or deleted, so their colours are edited by New first.
  - **New** (`OnThemeGroupNew`): `CopyActiveThemeGroupWithNewId` (id and name "default_xxxx", JSON), `SwitchToThemeGroup`,
    `SaveActiveThemeGroup` at once, then the rename field.
  - **Rename** moves the folder (`Directory.Move`), **Delete** removes it (`Directory.Delete`, recursive).
  - **Switching** a theme fires `ThemeGroupChanged` (`SwitchToThemeGroup`); nothing saves a theme at start.
- **Core `PingColours`:** the 15 slots (`ColourSlots`: names "NO-Pings …" and tooltips "Color of …", the game's spelling in
  the game's menu), a set per theme (`PingColourSet`: stored values over the install-wide defaults over the slots'
  defaults; only values that differ from the default are stored, so the outdated colour, derived from the theme's Map
  Icon Hostile, follows the theme until set), `NOPINGS.json` (`{"version": 1, "colours": {...}}`, tolerant reading:
  unknown slots and broken colours are skipped), `FilePath`, `Writes` (JSON themes only), `MigrateWingman`.
- **`ColourStore`:** loads the active theme's file when the theme (or its name) changes, checked every frame and before
  the menu fills its rows; the save postfix on `SaveActiveThemeGroup` writes it, only while the menu's Save or New runs.
  New therefore writes the colours of the theme copied from into the copy's folder before anything reloads; Rename and
  Delete need nothing. `Display.WingmanColour` goes: a colour set there moves once to `BepInEx/config/NO-Pings-colours.json`,
  the install-wide wingman default under every theme without its own.
- **`ColourMenu`:** a postfix on `LoadColorPickers` adds (or refreshes) a copy of `categoryTitlePrefab` ("NO-PINGS") and a
  copy of `colorThemeTransform` without the game's rows, with one `colorPickerPrefab` per slot, as the last children of
  the four sections' common parent; the rows call the menu's `OnColorPickerChanged` and hover methods. A prefix on
  `OnThemeGroupSave` reads the rows into the set before the game saves. As with the game's colours, a change applies on
  Save (no live preview).
- **Applying:** the palette through `PlayerColourBook.Of`, the wingman colour (`WingmanUnits`), the outdated override
  (`StaleColours`, `TargetRowColours`), the frames (`PingStyle.FrameOf`), the commander markers by source
  (`Wingmen.ColourOf(Ping)`); `ColourStore.Signature` rebuilds the map layer's and the overlay's markers, the map icons
  and HUD markers repaint through their existing paths.
- **Fallback:** without the menu's fields, prefabs or the common parent there is no section (logged once,
  "Colours: …"); the colours still load from the files and the defaults.
- **Dump:** `BepInEx/NO-Pings-colours.txt` the first time the menu builds its rows in a game start (`Debug.PanelDump`).

## Phase 6 (Seb 2026-12-20): wingmen first, tidier panels (built 2026-12-20 as 0.5.0)

Seb's list, with what the 0.35 IL says and how to build it. Gerry picked the wingman colour in the Lunacy document the
same evening ("Game / Map Icon Wingman", `#00FFFF`).

1. **Pings to wingmen only by default.** "Pings to the whole team" (`Wingmen.ShareWithTeam`) defaults to OFF; the
   switch on the WP tab's Wingmen page stays. BepInEx keeps a value already in the config file, so the testers' files
   (written with ON) need a one-time reset: a hidden `Wingmen.TeamDefault = 2` marker, and a file without it is set to
   OFF once. Without wingmen a ping then reaches nobody but oneself; the PNG page says so ("Pings go to your wingmen;
   no wingman yet").
2. **PNG and WP on the lowest buttons.** Both side panels have six buttons; PNG takes the first free of
   `{3, 4, 5}` on the left and WP the same on the right. The order becomes `{5, 4, 3}`, so both sit at the bottom
   (plan decision 19 changes accordingly).
3. **Wingman info follows the game's tooltip mode, no own switch.** The "WINGMEN: INFO" row on the MAP tab and
   `Map.WingmanInfo` go. The game's own `MapOptions.tooltipType` decides (enum `None` = HIDE, `Info`, `Ammo`, `Order`):
   - HIDE: nothing extra, the name on hover as in the game;
   - INFO: the wingman's tooltip all the time (the copies of the game's `MapToolTip` already do this:
     `RefreshAirUnitTooltip` writes SPD, ALT, HDG and draws the line to the locked target), so "current target locked"
     comes with it;
   - AMMO: the tooltip all the time in the game's ammo form (the weapons as "n/m");
   - ORDERS: the name only, all the time (for aircraft the game's order form has nothing to show, and it would ask the
     server: `RefreshOrderFromServer`), so a small name label in the tooltip's style instead.
4. **A colour of their own for wingmen**, `#00FFFF` (Gerry), one colour for every wingman on the server:
   - map: the `UnitMapIcon.GetColor` postfix (already there for outdated contacts) gives a wingman's aircraft the
     wingman colour unless it is selected (selected keeps the game's colour);
   - 4b, HUD: the legacy HUD colours each marker in `HUDUnitMarker.SetFactionColor`/`UpdateColor` (postfix for a
     wingman's aircraft). The physical HUD caches one colour per side (`PhysicalHUDMarkerManager.cachedFriendlyColor`
     from `HudUnitFriendly`, `UpdateCachedThemeColors`); how it colours a single marker needs a look at the marker data
     first (research step), the legacy HUD comes first;
   - 4c, name on the HUD: the game shows an ally's name only while one looks at him (`AllyInfo` and
     `PhysicalAllyInfo.UpdateAllyInfoOnHover`). A new switch "Wingman names on the HUD" (default OFF) draws the name
     next to each wingman's aircraft all the time, with the cockpit overlay's labels (the objective-label style, already
     in the wingman colour), whichever way one looks, while the aircraft is in view.
5. **Unknown targets in the TGT tab in the outdated colour.** `TargetListSelector_UnitItem.Update` writes "?" instead
   of the grid when the game's own test fails (`ShouldShowGrid`: `IsTargetPositionAccurate(unit, 100)`) and leaves the
   name in the theme's red. A postfix colours `unitName` and `unitDist` with the outdated colour while the row shows "?",
   and gives the game's colour back when it shows a grid again. (The TGT tab's test is 100 m, the map's 20 m; each view
   follows its own game test, so the row and the "?" always agree.)

**Tests:** Core: the config reset rule, the button order, the tooltip-mode mapping (mode to what a wingman shows), the
row rule (grid shown or "?"). In the game: a ping with Team OFF reaches only wingmen; PNG/WP at the bottom; each tooltip
mode; a wingman in cyan on map and HUD; names on the HUD with the switch; a "?" row in the outdated colour.

**Built as 0.5.0 (2026-12-20)**, verified in the 0.35 IL:

- **1:** `Wingmen.ShareWithTeam` defaults to off; `Wingmen.TeamDefault` (2) marks a file that was reset once
  (`Core.TeamDefault`). The PNG page's status line says where pings go ("Pings go to the whole team.", "Pings go to your
  wingmen (n).", "Pings go to your wingmen; no wingman yet.").
- **2:** `Core.PanelButtons.Order` `{5, 4, 3}` for PNG (left) and WP (right).
- **3:** the MAP-tab row, `Map.WingmanInfo` and the WP fallback switch are gone. `Core.WingmanInfo.DisplayFor` maps
  `MapOptions.tooltipType` to what a wingman shows. ORDERS: the copy's icon stays null, so the game's `Refresh` (from
  `onMapChanged`) returns at once and never reaches `RefreshOrderFromServer`; the mod clears it with `ResetAll`, writes
  the player's name into `infoText` in the icon's colour, and places it every frame as `Refresh` does.
- **4 map:** the `UnitMapIcon.GetColor` postfix gives a wingman's aircraft the wingman colour unless selected; the
  aircraft come from `Wingmen.Online()` through `UnitRegistry.playerLookupSteamId` and `Player.Aircraft`, checked
  twice a second, and a change repaints the icons concerned (`iconLookup`, `UpdateColor`). Colour `Display.WingmanColour`
  (`#00FFFF`) until phase 5 makes it a slot.
- **4b legacy HUD:** postfix on `HUDUnitMarker.SetFactionColor` (constructor -> `SetNew`, theme and faction changes)
  sets the private `color`; the game's `UpdateColor` applies it, and a selected marker keeps `HudUnitSelected`. A list
  change calls both again for the markers concerned (`CombatHUD.markerLookup`).
- **4b physical HUD (research):** the HUD keeps a colour per marker. `PhysicalHUDMarkerManager.SetupMarkerForUnit`
  (called per unit from `LateUpdate`) builds a `MarkerInput` whose `color` is the selected colour, else the side's
  (linear, from `UpdateCachedThemeColors`), at half alpha when not observed; `FindMarkersJob` copies it into
  `MarkerData.color` for the GPU buffer (mixing in the warning colour while flashing). A postfix gives a wingman's
  unselected marker the wingman colour (`Color.linear`, the game's alpha). Built, as safe as the legacy one.
- **4c:** `Wingmen.NamesOnHud` ("Wingman names on the HUD", off): the wingmen's names under their aircraft in the
  cockpit view while in view, in the objective-label style and the wingman colour.
- **5:** postfix on `TargetListSelector_UnitItem.Update`: a hostile row whose text starts with "?" takes the outdated
  colour on `unitName` and `unitDist`; the game's colours (from `TargetListSelector_UnitItem_OnThemeGroupChanged`)
  come back with a grid, and a colour the game set meanwhile is not overwritten.

## Phase 7 (plan, Seb 2026-12-20): the PNG and WP panels in the game's own look

Seb: buttons, positions and colours copy the game's menus. The title centred and green; buttons in the game's style,
green when selected or on, grey when off; the waypoint list exactly like the target tab's list (green outline,
checkmark as the selection).

### What the game has (0.35 IL)

- **TGT tab** (`TargetListSelector`): `unitPrefab` is the row (`TargetListSelector_UnitItem`: `unitIcon`, `unitName`,
  `unitDist`, the missile and laser indicators, and its selection box), `container` the list inside the green outline,
  `buttonPrefab` the filter button (`TargetListSelector_ToggleButton`), plus the CLEAR TARGETS and RESET FILTER buttons
  with their own colours (`clearButtonImage`/`Label`, `clearColor`; `resetButtonImage`/`Label`, `resetColor`).
- **HUD tab** (`HUDOptions`): `buttonPrefab` is a `HUDOptions_ToggleButton` (`image`, `label`, `colorIsOn`,
  `colorIsOff`, `status`): the outlined button, green when on, grey when off.
- **MAP tab** (`MapOptions`): rows with a label on the left and outlined buttons on the right inside an outlined group
  (MARKERS, TOOLTIP, ICONS), multiple-choice rows as segmented buttons (TINY SMALL MEDIUM LARGE).
- **Theme styles:** the game's UI elements carry `TextStyleApplier`, `ImageStyleApplier` or `ButtonStyleApplier` with a
  `StyleLabel` and a theme context (HUD, TacScreen, Menu); `ThemeManager.ThemeGroupChanged` recolours them. A clone of a
  game element keeps its applier and so follows every theme, the user's own ones too (no NO-Pings colour slots needed
  for the panels in phase 5).
- **Titles:** the game's screens have a centred title in the primary (green) colour, e.g. "TARGET SELECTION",
  "MAP OPTIONS". The PNG and WP screens are copies of a game screen already (`MfdTabs`), so the title object can stay.

### Reference (Seb's TGT screenshot, 2026-12-20; `~/Sync-Projekte/NuclearOption/design/tgt-tab-reference.png`)

- Title "TARGET SELECTION" centred at the top, green; below it two outlined boxes: the filter box (buttons) and the
  list box, which fills the rest of the screen.
- Buttons: 2 px outline, upper-case text in the outline's colour. On `#80FF83` (the same green the mod's panels take
  from the HUD tab today), off `#808080` (LASER), ENEMY `#FF4035` and FRIENDLY in blue, RESET FILTER yellow and CLEAR
  TARGETS red as larger two-line buttons on the left. `#FF4035` is the panels' and HUD's red, not the map icons'
  (`#FF140A`), which explains the hostile colour of the phase-0 notes.
- List box: a double outline, light `#60C262` and dark `#39793C`. A row: the selection box (an outlined square with a
  checkmark, about the row's height), the unit's type icon in green, the missile badge, the name in the side's colour,
  the grid or "?" right-aligned. Background black (`#030406`).
- On this screenshot the WP tab still sits right under MIS; 0.5.0 moves it to the bottom (phase 6).

### Plan

1. **Runtime dump of the game's TGT, MAP and HUD screens** (extend `RuntimeDump`): hierarchy, sizes, layout
   components, sprites, fonts and sizes, colours, the style appliers and their labels, the row prefab's selection box.
   The prefab details are not in the IL.
2. **Building from the game's pieces instead of TabUi bars:**

   | NO-Pings element | Game model | How |
   |---|---|---|
   | Title "NO-PINGS" / "WAYPOINTS" | screen title ("TARGET SELECTION") | keep the copied screen's title, centred green, new text |
   | Page tabs PINGS/SETTINGS, ROUTE/WINGMEN | outlined toggle buttons | `HUDOptions.buttonPrefab`, the shown page green |
   | On/off settings (player pings, mission targets, requests, objectives, outdated enemies, sounds, route lines, Team, names on the HUD) | MAP OPTIONS rows | rows of outlined buttons in an outlined group, each button green when on, grey when off ("SHOW: PLAYER TARGETS REQUESTS OBJECTIVES") |
   | Height group GRD … 50k | ICONS row (TINY … LARGE) | segmented outlined buttons, the chosen one green |
   | Lifetimes, pings per player, arrival radius (today arrows) | segmented buttons | fixed value sets as segmented rows (values: Seb) |
   | Waypoint list | TGT list | a copy of the TGT list (`container` with its outline and scrolling), rows from `unitPrefab`: the selection box with the checkmark = shown, the waypoint icon, "WP1" in the owner's colour, "30k ft \| 2.1nm" on the right; the current waypoint highlighted like a selected target |
   | Ping list (PNG) | TGT list | the same rows: ping shape, "Ground · Gerry", distance and time on the right |
   | Wingman list | TGT list | the same rows: colour swatch as the icon, name, selection box = gets my waypoints |
   | Clear waypoints / Clear my pings | CLEAR TARGETS (red) | a copy of the game's clear button and colour |
   | Requests accept/decline | filter buttons | outlined buttons (accept green, decline red) |

3. **Behaviour stays:** only the look changes; the clicks, the double-click confirmation of "clear all", the scrolling
   and the row click (centre the map) work as now. The ScrollingList of 0.4.4 gives way to the game's own list.
4. **Tests:** Core is untouched apart from the value sets; in the game: each panel next to the TGT, MAP and HUD tabs at
   the same size, a theme switch recolours everything, nothing overlaps.

### Seb's answers (2026-12-20)

1. **Deleting a waypoint:** a DELETE button in the clear button's style (red), for the current waypoint; the rows stay
   exactly like the TGT rows.
2. **Segmented rows and values:**
   - one lifetime row for ground and target pings together (one setting for both): 15S, 30S, 1M, 5M, default 30S;
   - pings per player: 1, 3, 5, 10, default 5;
   - arrival radius: 0.5, 1, 2, 3 nm, default 2 nm (metric labels in km follow the game's unit setting); since 0.8.0
     1, 3, 5, 8 nm, default 3 nm (Seb, 2026-12-21; decision 87);
   - existing configs with other values snap to the nearest offered value.
3. **Help lines:** keep them for now (small, grey), refine later. Refined for PNG in 0.10.0 (Seb, 2026-12-21): only the
   sharing line ("Pings: wingmen (2)") next to CLEAR PINGS and "No active pings." in the list; WP and WING keep theirs.
4. **Ping list:** no selection box; shape, kind and sender, distance and time; a click centres the map, own pings keep
   their delete control.

### Built (0.6.0, 2026-12-21, without a runtime dump first)

Nobody could drive the game, so 0.6.0 finds the game's pieces at run time by type and field (0.35 IL), never by child
name, and every element falls back to the TabUi look of 0.5.x when its piece is missing or fails to copy. The log says
once per element which way it went (`Panels: <element>: ...`). `GameLook` holds the pieces:

| Element | Game piece (first found wins) | Fallback |
|---|---|---|
| Title "NO-PINGS" / "WAYPOINTS" | the topmost text of the copied screen (HUD for PNG, TGT for WP) that sits under no Selectable, click handler or ScrollRect; centred, new text | the mod's label in the theme green |
| Outlined buttons (page tabs, on/off switches, segmented rows, row buttons, accept/decline) | `TargetListSelector.toggleLaser` (the LASER button of the reference screenshot: `image` = the outline, `label`), then `toggleFollowHUD`, then `HUDOptions.listModes`, then `HUDOptions.buttonPrefab`, then `TargetListSelector.buttonPrefab` | the mod's bar buttons |
| Red buttons (CLEAR MY PINGS, CLEAR WAYPOINTS, DELETE) | the TGT clear button: the smallest object holding `clearButtonImage` and `clearButtonLabel` | outlined buttons painted red |
| Lists | the box around `TargetListSelector.container`: its ScrollRect, climbing past parents that only hold images (the outline), at most 3 levels; the copy's TGT rows removed, the scrollbar re-hooked | the mod's ScrollingList (0.4.4/0.5.1) with the copied scrollbar |
| Rows | `TargetListSelector.unitPrefab` (`TargetListSelector_UnitItem`: `unitIcon`, `unitName`, `unitDist`; the missile and laser fields emptied) | the mod's bar rows; a row that needs the box (waypoints, wingmen) falls back whole when the box cannot be told |
| Groups (MAP OPTIONS outline) | the buttons' outline sprite, sliced, in the theme green at 55 % | plain columns |

The IL behind it:

- **Colours:** on `ColorTheme.AllClear` (HUDOptions_ToggleButton sets `colorIsOn` from it in the default context), off
  `colorIsOff` (#808080); the clear button `ColorTheme.Alert` with something to clear and `Color.gray` without
  (TargetListSelector.AddItem/RemoveItem/Start); the reset button `ColorTheme.Warning`.
- **The row's selection box:** `TargetListSelector_UnitItem.ToggleSelect()` has no caller in code; it is a stored
  listener of a Selectable in the row prefab, and it only deselects the row's unit (CombatHUD.DeSelectUnit or
  DynamicMap.DeselectIcon). Every TGT row is a selected target, so the box is always checked; the item script handles no
  click itself. Which sprite the checkmark is cannot be read from the IL. 0.6.0 takes the Selectable whose stored
  listener calls `ToggleSelect`: a Toggle gives the box (`targetGraphic`) and the check (`graphic`, detached in the copy
  so the Toggle cannot fade it); a Button on a child gives the box (its `targetGraphic`) and the first other image below
  it as the check; a Button on the row itself means no box of its own. Without a check image the box colour shows the
  state (green or dim grey).
- **The TGT list highlights no row.** The current waypoint gets a faint green tint, a bold name and its icon in
  `MapIconFriendlySelected`, the map's colour for a selected friendly icon.
- **Theme appliers** (`StyleApplier<T>.Start` subscribes `Apply` to `ThemeManager.ThemeGroupChanged`) re-colour their
  graphic on every theme change. The copies keep them, the MfdTabs frame too now, so fonts and colours follow every
  theme. The panels register their own listener (owned by the screen, so SafeEvent drops it with the screen) that only
  sets a flag; the next tick puts the state colours back, after every applier.
- **Copies** are made under an inactive holder; every game script except the appliers is removed, every stored
  listener emptied (Button, Toggle, Scrollbar, Slider, ScrollRect, EventTrigger), and a Selectable left inside a copy
  gets the copy's click (Unity sends the click to the nearest handler above the hit).
- **Panel dump:** two seconds after the side panels with the mod's tabs are first built in a game start,
  `BepInEx/NO-Pings-panels.txt` (`Debug.PanelDump`, on by default in 0.6.x): the theme's colours, the TGT, MAP and HUD
  screens, the TGT row and button prefabs, the HUD button prefab and both NO-Pings panels, each object with anchors,
  rect, layout settings, sprites (with borders), fonts and sizes, colours, appliers with their style labels, stored
  listeners and the game scripts' references. The log line "Panel dump written to BepInEx/NO-Pings-panels.txt" says it
  is there.
- **Value sets** (`Core.PanelChoices`): one `Pings.Lifetime` for ground pings and target designations (15, 30, 60, 300 s;
  30 s); `Pings.MaxPerPlayer` 1, 3, 5, 10 (5); `Waypoints.ArrivalRadius` 926, 1852, 3704, 5556 m (0.5 to 3 nm; 2 nm),
  labelled in km with one decimal under metric units. ConfigVersion 5 migrates once (decisions 60 to 62); at every start
  a value outside its set snaps to the nearest, on a tie to the smaller.

## Phase 8 (plan, Seb 2026-12-21): editing a waypoint

Seb: selecting a waypoint in the list shows its height and arrival radius on the WP tab's buttons; pressing a button
while it is selected changes that waypoint.

### Today

- **Height** is per waypoint already (`Ping.Altitude`, on the wire in the `W` line); the height row sets it for NEW
  waypoints only.
- **Arrival radius** is one value for all (`Plugin.ArrivalRadius`, the "Reached within" row), read in
  `Waypoints` for the current waypoint's auto-complete.
- **A row click** makes the waypoint current and centres the map. The book keys pings by (sender, id), so sending a
  changed waypoint with the same id replaces it everywhere (`AddResult.Replaced`), on the wingmen's side and on the
  server too.
- **The wire decodes strictly:** a new field in the `W` line would make 0.4-0.6 clients drop the whole line.

### Plan

1. **Selection** (Core, tested): one selected waypoint or none, kept apart from "current". Clicking a row selects it;
   clicking the selected row again clears the selection. Deleting or clearing the selected waypoint clears it, and so
   does leaving the WP tab.
2. **The buttons follow the selection:**
   - no selection: the height and radius rows show and set the values for new waypoints, as today; the caption reads
     "Height of new waypoints";
   - a selection: both rows jump to the waypoint's own height and radius and the caption reads "WP3" (with the
     owner's name for a wingman's);
   - pressing a button changes that waypoint.
3. **Height change:** a new `Ping` with the same id, number and position and the new height. It is re-sent over
   Steam and the server path like a new waypoint, so wingmen and the HUD marker update, and the route lines too.
4. **Radius per waypoint:** `RouteState` keeps a radius per waypoint (by sender and id), set to the config value at
   placing; the config value becomes "radius for new waypoints". Auto-complete reads the current waypoint's own
   radius.
5. **Only own waypoints can be changed.** A wingman's selected waypoint shows its values with the buttons greyed
   (read only).
6. **Looks:**
   - the selected row gets the game's selection look (outline or brighter row);
   - the current one keeps its bold name and tinted icon;
   - a waypoint can be both selected and current;
   - since 0.8.0 the WP tab is laid out like the TGT tab: one green box with all controls, the list box below filling
     the rest, rows with a measured margin inside it (decisions 84, 85).
7. **Tests:**
   - Core: the selection rules, the per-waypoint radius in auto-complete, the replace-by-id for a changed height,
     own-only editing;
   - in the game: select, the buttons jump, change height and radius, a wingman sees the new height, deselect.

### Seb's answers (2026-12-21)

1. **A row click only selects** (the buttons show its values; the map centres on it). A **SET CURRENT** button next to
   DELETE makes the selected waypoint the current one.
2. **DELETE deletes the selected waypoint**; with nothing selected, the current one, as before.
3. **The radius is shared with wingmen:** a separate new wire line (built as `D`, decision 72; `R` is the remove line) after the `W` line,
   so wingmen complete the owner's waypoints at the owner's radius. 0.4-0.6 clients do not know the line and drop
   it; they keep using their own radius. The server path relays it like the waypoint and drops it with the waypoint.
4. **After placing a new waypoint the selection clears**, so the buttons show the values for new waypoints again.

### Seb's later answers (2026-12-21, built in 0.8.0)

Seb saw 0.6.1 in a mission (metric units, WP1-WP6) and changed the route list:

1. **Unticking a row deletes the waypoint** (parity with the PNG and TGT lists): an own one for everyone, a wingman's
   hidden here only, ticking it again shows it. The checkbox no longer means shown/hidden for own waypoints.
2. **DELETE became NEXT** (the game's outlined style, green while it can act): the current waypoint done, the next one
   in order current; greyed without a current one or when it is the last; on a selected wingman's waypoint it steps my
   view of his route. Deleting is only by unticking or CLEAR.
3. **Layout like the TGT tab:** one green box under the title with every control (the values caption, HEIGHT, REACHED
   WITHIN, SET CURRENT, NEXT, CLEAR, ROUTE LINES), the hint under it, the list box filling the rest.
4. **Clipping:** the rows' checkbox sat on the box's left outline and the right text ran under the right one ("3048m |
   don"). The rows now keep a measured margin inside the copied list box (decision 85).
5. **Heights in one style:** the preset label, else thousands with one decimal ("3k m", "9.1k m"), never "3048m".
6. **Reached within:** 1, 3, 5, 8 nm, default 3 nm.

### Built (0.7.0, 2026-12-21)

- **Core:** `WaypointSelection` (click selects, a second click clears, `Resolve` clears it once the waypoint is gone),
  `WaypointEdit` (`View`: what the rows show, the caption "New waypoints" / "WP3" / "WP3 Seb (read only)", the lit
  height and radius or -1; `CanEdit` own waypoints only; `WithAltitude` the same waypoint with a new height;
  `DeleteTarget`; `SetCurrentTarget`), `RouteState` radii by (sender, id) with `Advance` reading the current waypoint's
  own radius, `WaypointHeights.IndexOf`, `PanelChoices.RadiusIndex`, `ShareRules.RejectRadius`.
- **Wire:** the radius line is `D` (`NOP1|D|sender|id|metres`, whole metres 200 to 20000): `R` is the remove line
  already. It follows the waypoint's `W` line on the same reliable channel (Steam and Mirage keep the order) when a
  waypoint is placed, when its radius changes, in the hello resend, when a wingman is selected and in the server copy.
- **Mixed versions (checked in the 0.4.0 and 0.6.1 sources):** a 0.4-0.6 decoder answers `D` with "unknown type D".
  The Steam receiver then only writes a debug line (`Reject` is `Plugin.Debug`); the line has used one token of the
  sender's rate bucket (40, 5 per second), with no penalty beyond the dropped line, and the peer's state does not
  change (the roster is touched only after a successful decode). The server half does the same (debug, the first 20
  rejects; bucket 120, 10 per second). The client's server path never gets a `D` (the server relays no waypoint
  lines). The hello resend is at most 10 pings, 12 waypoints and 12 radius lines, under the old receivers' burst of 40.
- **Height change:** `PingService.AddOwn` with the replaced waypoint: the book replaces it, the line goes to the
  wingmen and the server, which replace it too. The book keeps a replacement with the same creation time (within half
  a second, also when rebuilt from the line's age) in its place, so an edited waypoint does not become the newest for
  the cap; a newer copy of an id moves to the end as before. `PingPositions.World` reads the height each time, so the
  HUD marker moves at once.
- **Receivers** take a radius only from a wingman and only for one of his waypoints in the book; a waypoint without one
  completes at the receiver's radius for new waypoints (`Waypoints.ArrivalRadius`, now described as that).
- **Server copies** keep the radius with the waypoint copy (`ServerCopies.RadiusOf`), not relayed (waypoints go to
  wingmen over Steam), dropped with the waypoint, on a player's drop and side change, at the sweep.
- **WP tab:** a "Waypoint values" group with the caption, HEIGHT and REACHED WITHIN (greyed and taking no clicks for a
  wingman's waypoint); the row click selects and centres the map; the selected row is outlined with the buttons'
  sprite (a brighter row without it); CLEAR, SET CURRENT (outlined, green while it can act) and DELETE (red while it can
  act); leaving the tab and placing a waypoint clear the selection.

## Phase 9 (plan, Seb 2026-12-21): retire "follow me"

Seb: the ping on one's own aircraft that sets a follow waypoint for the wingmen goes.

### Where it lives (0.6.1)

- Input: `HoverPick` reports `HoverTarget.Self` for the own aircraft, `PingRules.KindFor` turns it into
  `PingKind.Follow`, `PingInput` and `Waypoints` place or toggle the one follow waypoint ("Follow waypoint set for n
  wingmen" / "removed").
- Look and use: `WaypointList` ("Follow Seb" rows), `WaypointTab` (ring icon, the help line "On your aircraft: follow
  me."), `WaypointHud` (a wingman's follow marker on the HUD), `PingPositions` (tracks the aircraft), `PingBook` (cap
  of one), `Ping.Name`.
- Wire: the `L` line (a waypoint with a unit, number 0, no height) in `PingWire`, sent to the selected wingmen and
  copied to the server.
- Server and API: `ServerModel` views and `PingApi.WaypointInfo.Follow` (NO-Commander no longer reads waypoints since
  0.20.3).

### Plan

1. **Input:** the own aircraft is no ping target any more; a ping there behaves as on the ground below it (or does
   nothing, see the open question). `HoverTarget.Self` stays in Core for that decision.
2. **Remove** placing, toggling, the follow rows, the HUD marker, the tracking for `Follow`, the help line and the
   messages; `PingKind.Follow` goes from the rules (kept only as long as the wire needs it, point 3).
3. **Wire, mixed versions:** an `L` line from a 0.4-0.6 client still decodes (so the strict decoder logs no error) and
   is then dropped: no row, no marker. The new version never sends `L`. On the first start, an own follow waypoint
   left in the book is removed (and a removal sent).
4. **Server:** the server half drops `L` copies too; `WaypointInfo.Follow` stays in PingApi v1, always false (no API
   break).
5. **Tests:** the rules (own aircraft no longer gives Follow), decoding an `L` line and dropping it, no follow row,
   the server drops it; the old follow tests go.

### Seb's answer (2026-12-21)

1. **A ping on the own aircraft is a ground ping at that spot** (the ground below it), like anywhere else.

### Built (0.7.0, 2026-12-21)

- **Rules:** `PingRules.KindFor(Self)` gives `Ground`; `PingInput.Place` takes the own aircraft's position for it (the
  cockpit pick gives no ground point for a picked unit). `PingKind.Follow` stays only for the wire (`IsRetired`): no
  waypoint kind, not carried, so the book rejects it.
- **Gone:** `Waypoints.ToggleFollow` and its messages, the follow rows and their ordering in `WaypointList`, the ring
  icon, the HUD's follow markers (`WaypointHud.Targets`), the tracking (`PingPositions.Tracks` is targets only), the
  follow cap group, the name "Follow", the WP help line part "On your aircraft: follow me."
- **Wire:** an `L` line still decodes (no error), then `PingService.OnRemote` drops it with a debug line; `Encode` throws
  for the follow kind, so `L` is never sent. A guard on the first tick removes an own follow waypoint from the book and
  sends its removal; the book is not kept across game starts and takes none since 0.7.0, so it never acts in practice.
- **Server:** `ServerCopies` drops `L` copies ("follow waypoints are retired", a debug line); `WaypointView.Follow` and
  PingApi v1's `WaypointInfo.Follow` stay, always false.

## Phase 10 (plan, Seb 2026-12-21): one tab per page

Seb: pings, settings, route and wingmen each on their own button; settings and wingmen merged into one tab.

- **Buttons** (the side buttons are counted from the top; the faction buttons are the game's and stay):
  - left: faction, MAP, HUD, `-`, **PNG**, **WING**;
  - right: faction, TGT, MIS, `-`, **WP**, `-`.
  The fourth button stays empty on both sides; the right sixth stays empty too (Seb: a distance tool "DIST" comes
  later, nothing for now). PNG and WP move from the sixth button (0.5.0) to the fifth; WING takes the left sixth.
  `MfdTabs` installs each tab on its fixed button, falling back to the next free one if the game ever uses it.
- **PNG:** the ping list only (phase 11's TGT-tab look); its Settings page moves to WING.
- **WING**, title "GROUP MANAGEMENT AND SETTINGS": the wingman list, requests (ASK, ACCEPT, DECLINE, REMOVE), the Team
  switch and "Wingman names on the HUD", then all of PNG's settings (show toggles, lifetime, pings per player, sounds,
  outdated enemies).
- **WP:** the route only (heights, the list, SET CURRENT, DELETE, CLEAR, reached within, route lines).
- The page bars (PINGS/SETTINGS, ROUTE/WINGMEN) go.

### Built (0.8.0, 2026-12-21)

- **Buttons:** `PanelButtons.Plan(fixed)`: the fixed button, then the next ones, wrapping within 3 to 5. PNG `{4, 5, 3}`,
  WING `{5, 3, 4}`, WP `{4, 5, 3}`; installed in that order, each taking the first free one (`MfdTabs.Install`).
- **PNG** (`PingsTab`, a copy of the HUD screen): the ping list only (phase 11).
- **WING** (`WingTab`, a copy of the HUD screen): the title "GROUP MANAGEMENT AND SETTINGS", auto-sized down to 80 % of
  the game's title size; when it needs more than that once laid out, "GROUP AND SETTINGS" (logged as "Panels: wing
  title"). Then WHOLE TEAM and WINGMAN NAMES, the players (swatch, box, REMOVE, ASK), the requests, and the former PNG
  settings in an outlined group.
- **WP** (`WaypointTab`, a copy of the TGT screen): the route only, in Seb's layout (phase 8, later answers).
- The page bars are gone; every tab keeps the phase 7 game look and its fallbacks.

## Phase 11 (plan, Seb 2026-12-21): pings like the game's target lock

Seb: ping labels and the PNG list follow the game's target lock and TGT tab.

- **Three kinds:** ground ping, enemy unit ping, and new, the friendly unit ping. Any friendly unit, players included,
  gets it (Seb). So a ping on a friendly player no longer asks him to be a wingman; requests go only through ASK in
  WING. Incoming requests from older clients are still accepted.
- **No wire change:** a unit ping stays the `T` line with the unit's id. Each viewer decides friendly or enemy from the
  unit's side. Older clients show a friendly unit ping as their target diamond.
- **Labels on the HUD and the map, like the target lock:** the name or type above, the range below (instead of
  "Gerry 4.7nm" beside).
  - **Ground ping:** the ring as now, the pinging player's name above, the range below.
  - **Enemy unit ping:** the unit's own NATO icon (`UnitDefinition.hostileIcon` on the HUD, its map icon on the map),
    bigger and highlighted, with a thick ORANGE border; the unit's short code above (`UnitDefinition.code`, e.g.
    "MBT" for the Type-12, "SAM R" for the Boltstrike), the range below.
  - **Friendly unit ping:** the same with `friendlyIcon` and a thick BLUE border.
  - The label text keeps the sender's colour, so one sees who pinged (an assumption for Seb to confirm on the
    screenshots).
- **The PNG tab like the TGT tab:**
  - the title;
  - a green box with a CLEAR PINGS button that copies CLEAR TARGETS, and the grey hint text beside it;
  - a second green box with the list, rows like TGT rows:
    - enemy unit: the box with checkmark, the NATO icon with the orange border, the short code, distance, time;
    - ground: the box, the circle icon, the player's name, distance, time;
    - friendly unit: as enemy, with the blue border.
  - **The checkmark** (replaces phase 7's "no box"): unticking an own ping removes it for everyone (as unping);
    unticking someone else's hides it for oneself only, and it stays in the list unticked until it expires, so
    ticking shows it again.
- **Tests:** the kind rules (friendly unit and player give a friendly ping, no request), the viewer-side
  friendly/enemy decision, the label layout, the hide-vs-remove rule, `code` lookups with a fallback when a
  definition has none.
- **Order:** after 0.7.0 (phases 8 and 9), phases 10 and 11 together as 0.8.0.

### Built (0.8.0, 2026-12-21)

- **What the game does (0.35 IL):** the map's target marker (`TargetMarker`, a `UnitMapMarker`) frames the unit's map
  icon with `GameAssets.targetUnitSprite` (friendly: `targetUnitSpriteFriendly`) and writes `infoName` =
  `UnitDefinition.code`, `infoRange` ("RNG ..."); the legacy HUD marker shows `definition.friendlyIcon` or
  `hostileIcon` by side (`HUDUnitMarker.SetFactionIcon`); the TGT row takes an aircraft's `mapIcon`, else the side's icon.
- **Rules (Core):** `PingRules.KindFor` gives `Target` for enemies, friendly players and friendly AI, `Ground` for the
  own aircraft and the ground; `PingKind.Wingman` is no ping any more. `PingStyle.SideOf(known, sameSide)`: friendly on
  the viewer's side, an enemy on any other or none, unknown when this client does not know the unit (it keeps the
  diamond, with the orange frame). `PingStyle.Layout`: the name above a ground ping, the code above a unit ping
  (`UnitCode`: code, else the unit's name, else "UNIT"), the range below, the frame colour, the 1.5 icon scale.
  `PingStyle.LabelInSenderColour` (true) is the one place for the label colour.
- **Colours:** enemy frame `#FF7A00`, friendly frame `#2F5BFF` (decision 80).
- **HUD** (`CockpitOverlay`): on screen the name or code above, the range below; a unit ping's HUD icon half again as
  big, in the HUD's side colour (`HudUnitHostile`/`HudUnitFriendly`), with the frame; off screen one line at the game
  arrow's tail ("MBT 7.3nm"); waypoints unchanged ("WP1 - 2.1nm").
- **Map** (`MapLayer`): the same labels (the waypoint label's text style, maximized map only); a known unit's frame
  around the game's own map icon (`DynamicMap.iconLookup`: at the icon's world position, its size times 1.35, kept
  between 0.8 and 3 marker sizes), or around the unit's own NATO icon drawn by the mod when the map shows none.
- **PNG list** (`PingsTab`): the title; a green box with CLEAR PINGS (the CLEAR TARGETS copy) and the status hint beside
  it; the list box filling the rest. Rows with the checkmark: unticking an own ping removes it for everyone (the
  unping sound), someone else's hides it here (`PingVisibility`; not drawn on the map or the HUD, still listed until it
  expires, ticking shows it). Icons: the ring, or the unit's icon in the map's side colour with the frame.
- **Markers follow the unit:** a marker is rebuilt when its look changes (the unit becomes known or changes sides),
  checked once a second.

## Phase 12 (plan, Seb 2026-12-21): unit pings in the game's own lock look

Seb's 0.8.0 test:
1. the ping text follows neither the HUD/HMD text size nor the unit icon scaling;
2. the orange/blue frame draws a black box;
3. a pinged unit the player locks hides the game's lock look behind the ping's.

His fix: drop the frame; a pinged unit looks exactly like a locked target, only in red (enemy) or blue (friendly); when
the player locks it the game's own lock takes over (green), with nothing for us to do as long as the ping is scaled
like a lock.

### What the game does (0.35 IL)

- **Settings:** `PlayerSettings.hudTextSize` and `hmdTextSize` (text), `unitIconScaling` and `hmdIconSize` (icons).
  NO-Pings' cockpit labels use `overlayTextSize` (the objective labels' size) today, so they ignore the HUD ones.
- **Legacy HUD lock:**
  - `HUDUnitMarker.SelectMarker()` sets `selected` and swaps the marker's sprite for the lock frame,
    `GameAssets.targetUnitSpriteOld` (hostile) or `targetUnitSpriteFriendly`, in the selected colour;
  - `CombatHUD.ShowTargetInfo()` places one text block, `CombatHUD.targetInfo`, on the marker: the name, three line
    breaks, then `UnitConverter.DistanceReading` (name above, range below the marker).
- **Physical HUD (HMD):** each marker's `MarkerInput` has `isSelected`, `color` and `baseIconSize`, built in
  `SetupMarkerForUnit`, where NO-Pings already sets the wingman colour (phase 6); `HighlightMarker(unit)` gives a 4 s
  highlight.

### Plan

1. **No frame:** the orange/blue frame sprite and the own NATO icon copy go (no black box); the frame colour slots
   become the unit ping colours, red-ish for enemy, blue for friendly (phase 5 slots renamed: "Enemy unit ping",
   "Friendly unit ping").
2. **Legacy HUD: the unit's own marker in the lock look:**
   - while a unit is pinged and not locked by the player, its `HUDUnitMarker` gets the lock frame sprite (the same one
     `SelectMarker` uses), its selected size and the ping colour;
   - when the ping ends, the game's own sprite and colour come back (`SetFactionColor`/`UpdateColor`, as for wingmen).
3. **Physical HUD:** in the existing `SetupMarkerForUnit` postfix, a pinged unit's `MarkerInput` gets `isSelected` = 1
   and the ping colour, so the game draws its lock look itself, at its own size.
4. **The label like `targetInfo`:**
   - a copy of `CombatHUD.targetInfo` (the game's font, material and size rules) on the pinged marker, with the code
     above and the range below, built the same way (name, "\n\n\n", `DistanceReading`), in the ping colour;
   - its size follows `hudTextSize`, or `hmdTextSize` on the physical HUD, as the game's does.
5. **Lock versus ping:** when the player locks the pinged unit (`HUDUnitMarker.selected`, or the unit in
   `CombatHUD.targetList`), NO-Pings draws nothing for that unit (no colour, no label), so only the game's green lock
   shows. When the lock ends, the ping look comes back while the ping lives.
6. **Ground pings and all other cockpit labels** (waypoints, edge arrows) take their size from `hudTextSize` /
   `hmdTextSize` and their icons from `unitIconScaling` / `hmdIconSize`, not `overlayTextSize`.
7. **Map:** the same idea with the game's map target marker (`GameAssets.targetUnitSprite`, the code as `infoName`),
   in the ping colour, hidden while the player has the unit selected.
8. **Tests:** the lock-versus-ping rule, the label text layout, the size rules from the settings, colour slot renaming
   and migration.

### Seb's answers (2026-12-21)

1. **The map keeps the frame** (orange/blue around the game's map icon works there); point 7 is dropped. The frame
   must not appear on the HUD or in the PNG tab: the HUD uses the lock look (points 2-5); the PNG rows show the unit's
   icon without the frame box (tinted in the unit's side colour).
2. **"Color"** in the phase 5 tooltips, like the game.
3. **Colours:** the HUD lock look keeps the unit's normal HUD side colour (the theme's `HudUnitHostile` red /
   `HudUnitFriendly` blue, "keeping the red/blue color"), not new slots; the phase 5 frame slots (`#FF7A00` /
   `#2F5BFF`) stay, now for the map frame only. So point 1's renaming does not happen.

### Built (0.10.0, 2026-12-21)

- **What the IL says:**
  - **`SelectMarker` (legacy HUD):** a friendly unit gets `GameAssets.targetUnitSpriteFriendly`; a hostile one keeps
    its own `icon` (`targetUnitSpriteOld` only while outdated). The size is `customScale * distanceScale`, the same as an
    unselected marker in range (`UpdateMaximized`), with `customScale = scale * PlayerSettings.hmdIconSize`
    (`CustomizeIcon`); then `UpdateColor` (HudUnitSelected while selected). So on the legacy HUD the lock look of a
    hostile is its own icon at full size, plus `targetInfo`.
  - **Physical HUD:** the selected branch of `SetupMarkerForUnit` (`WeaponManager.CheckIsTarget`) picks the sprite
    (`targetUnitSpriteJammed` while jammed, `targetUnitSpriteOld` when the position is not accurate,
    `targetUnitSpriteFriendly` for FactionMode.Friendly, else `definition.hostileIcon`), the size `definition.iconSize`
    (never minimized) and the selected colour. `isSelected` itself only stops a selected marker flashing
    (`FindMarkersJob`), so setting it alone would show nothing. NO-Pings therefore sets `iconIndex`
    (`PhysicalHUDMarkerAtlas.GetSliceIndex`), `baseIconSize`, `isMinimized` and `isSelected`, in the side colour.
  - **`targetInfo`:** `ShowTargetInfo` places it on the marker image and writes the player's name and a line break for
    a piloted aircraft, then `code + "\n\n\n" + DistanceReading`. Its size is `PlayerSettings.hmdTextSize`
    (`CombatHUD.RefreshSettings`); `targetText` takes `overlayTextSize`.
  - **Sizes:** the game's HMD settings belong to the legacy canvas HUD (markers `hmdIconSize`, `targetInfo` and ally
    names `hmdTextSize`). The HUD settings belong to the physical HUD (`HUDApp` of type HUD: `hudTextSize`; icons
    `Clamp(unitIconScaling, 75, 150) / 100`, `PhysicalHUDScaling.UnitIconFactor`). Defaults (`LoadPrefs`):
    hmdIconSize 30, hudTextSize and hmdTextSize 40, overlayTextSize 32, unitIconScaling 100.
- **`PingLocks`:**
  - **Legacy HUD:** a pinged, known unit's marker gets `SelectMarker`'s sprite and size with `maximized` on, then the
    game's `UpdateColor`, so it shows the marker's own colour (side or wingman) at full alpha. A postfix on
    `UpdateMaximized` keeps the look when the game recomputes; `UpdateVisibility` and `UpdateColor` give it back when
    the ping ends.
  - **Physical HUD:** the selected branch's fields, in the side colour (`HudUnitHostile`/`HudUnitFriendly`, linear).
  - **Lock wins:** a unit in `CombatHUD.targetList`, with `HUDUnitMarker.selected`, or that `WeaponManager.CheckIsTarget`
    reports, gets nothing from NO-Pings.
- **Cockpit overlay:** for a known unit only the label, like `targetInfo` centred on the marker, in the HUD side colour
  (`PingLock.HudLabelInSenderColour` false; the map and the PNG list keep the sender's); off screen the arrow with
  "MBT 7.3nm"; nothing while locked. No frame on the HUD. Every label takes hmdTextSize or hudTextSize and every icon
  hmdIconSize or unitIconScaling, depending on which HUD draws the markers.
- **PNG rows:** the unit's icon without a frame, in the HUD side colour. **Map:** unchanged, its frame stays; the frame
  slots' tooltips now say "on the map".
- **Also in 0.10.0** (Seb's later notes):
  - the TGT-exact layout (`TgtLayout`: the boxes of PNG, WP and WING at the TGT tab's places, measured live, the TGT
    background on PNG and WING, CLEAR / PINGS two-line at the TGT clear button's size);
  - PNG's grey text reduced to one sharing line ("Pings: wingmen (2)");
  - the map pick that ignores the raycast flag (a locked target and the own aircraft can be pinged).

## Phase 13 (plan, Seb 2026-12-21): row info, titles, right edge

Seb's 0.10.0 test (screenshot "ui 2" pending):
1. the PNG rows end with "Player or You | grid | range | time", and a long name is cut to "Player…" instead of
   running over the border;
2. every tab title exactly like "TARGET SELECTION" (it is smaller today);
3. the range at a row's right end still runs into the right border in PNG and WP (the checkbox is fixed).

### Causes (0.10.0 code)

- **Title:** the copy of the TGT title runs with auto-sizing on (`fontSizeMin = template.fontSize × TitleMinScale`) in
  a box that is not the TGT title's, so it shrinks.
- **Right edge:** only the row's name field shortens (`TextOverflowModes.Ellipsis`); the right field
  (`DistanceLabel | RemainingLabel` in PNG, height and range in WP) has no width limit and no inset for the list's
  padding and the scrollbar.

### Plan

1. **PNG row:**
   - the box, the icon, the main label (unit pings: the code, e.g. "MBT"; ground pings: see the open question);
   - right-aligned: sender | grid | range | time, e.g. "You | Hc76 | 4.7nm | 0:41";
   - the sender is "You" for one's own; a long name is cut with "…" to a fixed share of the row;
   - the grid is the game's own grid label for the ping's position (the TGT row's "Hc76" format, from the game's
     grid code, not a mod one).
2. **Row columns that cannot overflow:**
   - the right group is laid out from the right edge inward with fixed widths for grid, range and time (measured for
     the longest value in the unit system: "15.2nm", "28.3km", "4:59");
   - the sender takes what is left up to its share and is cut first; the main label is cut next;
   - the right edge keeps the list's inner padding plus the scrollbar's width whenever the bar is shown;
   - the same for WP rows (height | range or "done") and WING rows.
3. **Titles:** every tab title copies the TGT title's text settings exactly: font, material, size, style, spacing,
   alignment, rect; auto-sizing as the TGT title has it (off, if it is off there). WING's long title switches to
   "GROUP AND SETTINGS" when it does not fit at the TGT size, instead of shrinking.
4. **Tests:** Core: the row text and column widths (long names, both unit systems, own as "You", the cut order), the
   title fit rule; in the game: PNG/WP/WING next to TGT with long player names and long ranges.

### Seb's answers and additions (2026-12-21)

1. **A ground ping row has no main label:** just the circle icon, then the info at the end.
2. **Build now** as 0.10.1.
3. **(Added) The PNG top box is compact:** the green box around CLEAR / PINGS hugs the button and the one status line,
   with the TGT filter box's inner spacing, no empty band below; the list box gets the freed height. The button size
   stays.

### Built (0.10.1, 2026-12-21)

- **Grid:** the game's own label, `DynamicMap.i.gridLabels.GetGridPosition(GlobalPosition)` (0.35 IL: what
  `TargetListSelector_UnitItem.Update` writes before " | " and the range). It is a capital for the 10 km column, a small
  letter "a" to "j" for the 1 km column and two digits ("Hc76"), or "" outside the grid. The row takes the ping's map
  position (`PingPositions.Map`, so a unit ping follows its unit), without TGT's "?" for an inaccurate position: the ping
  is drawn there.
- **PNG row:** box, icon, the unit's code as the main label (none for a ground ping and none for a unit this client does
  not know), then "sender | grid | range | time" at the end (`PingRowText`), "You" for one's own.
- **Columns (`Core.RowColumns`, `Game.RowLine`):**
  - the template's name and distance texts stay in the row, empty, so the TGT row's own layout (box, icon) is not
    disturbed;
  - the texts shown are copies of them outside that layout, one line, no auto-size, no margins, no rich text in names;
  - the right group is laid out from the row's right edge inward: fixed widths for grid, range and time, the same in
    every row of a list, the widest of the samples (every form of `UnitConverter.DistanceReading`: "914m", "10.0km",
    "150km", "1000yd", "15.1nm", "81.0nm"; "5:00"; four-character grid labels; every digit the font's widest) and of the
    values shown;
  - a separator only between two filled parts, an empty column keeps its place;
  - the sender takes what is left up to 40 % of the text room and is cut first (down to "Abc…"), then the main label;
  - the right edge is the row's (the list's inner padding), less the scrollbar while it shows (measured live) and any
    row button; the static padding no longer holds the scrollbar; WING's REMOVE / ASK and the row highlights keep off
    the bar too;
  - WP: height | range or "done"; WING: the name, cut before its button.
- **Titles:** the TGT title copied with its text settings (font, material, size, style, spacing, alignment, wrapping,
  margins, auto-sizing as there; with auto-sizing on, never above the TGT title's shown size) and its rect (height,
  left edge and width in the panel, from `TgtLayout`); no shrinking. WP takes the TGT title too now. WING switches to
  "GROUP AND SETTINGS" when the long title does not fit at that size (`PanelTitle`). The panel dump lists the TGT
  title's size and settings and ours.
- **Top boxes:** they hug what they hold (the TGT filter box's inner inset at top and bottom), no least height any
  more; this compacts PNG's and WING's (both had a band), WP's holds more than the TGT box anyway. The panel dump lists
  the heights next to the TGT filter box's.


## Phase 14 (plan, Seb 2026-12-21): outdated contacts on the HUD; pings that recolour like a lock

Seb's 0.10.0 test with reference shots "2a ref" (text size) and "2e ref" (several pings in one place), Discord
2026-12-21 ~03:03:
- **(2a)** the HUD ping labels are about three times the game's lock text ("BNKR 4.3nm", "RDR 9.9nm", "You 1.7nm"
  next to the game's small "VL-49" lock label and "Destroy Vehicle Depots 7.0nm");
- **(2e)** pinged vehicles in a convoy stack their labels into an unreadable block. Seb's "ui2" shot shows the same on
  the map ("APC/SPAAG 2.1nm").

### What the game does (0.35 IL)

- `CombatHUD.RefreshSettings` sets the lock text `targetInfo.fontSize = (int)PlayerSettings.hmdTextSize` (and
  `targetText` from `overlayTextSize`). The size is in the units of the HUD canvas `targetInfo` sits on. NO-Pings'
  label uses the same number on its own overlay canvas with another scale, so it comes out far bigger.
- Legacy HUD markers carry the game's own `outdated` flag (`HUDUnitMarker.SetOutdated`, half alpha; the test is
  `IsTargetPositionAccurate(unit, 20)`, the same as the map's outdated colour). The physical HUD halves the alpha of
  a marker that is not observed.
- A locked friendly gets `targetUnitSpriteFriendly`, the X that warns against friendly fire; a locked hostile keeps its
  icon and turns the selected (green) colour.

### Plan

1. **Outdated contacts on the HUD:** an enemy contact the game calls outdated gets the outdated colour (the map's and
   the TGT row's grey-red) on both HUDs, keeping the game's alpha. Selected and locked keep the game's colours.
2. **Colour order on a HUD marker:** the player's lock (the game's green) > ping > wingman > outdated > the game's side
   colour. Exactly one applies.
3. **(2b) Enemy ping:** the unit's OWN icon and its label turn orange (the "Enemy unit ping" slot, `#FF7A00`), like a
   lock turns it green. No frame and no sprite swap. The player's lock still overrides.
4. **(2c) Friendly ping:** the same in teal (the "Friendly unit ping" slot, new default teal), keeping the unit's own
   icon. Never the lock's X sprite: a ping only recolours and labels.
5. **(2a) Label exactly like the lock's:**
   - a copy of `CombatHUD.targetInfo` as a sibling on the same HUD canvas, so `(int)hmdTextSize` gives the same size
     on screen and follows the setting;
   - the same text layout as the game (name or code, three line breaks, `DistanceReading`);
   - the physical HUD the same way with its own lock text (research: `PhysicalHMDCenter.UpdateTargetInfo`);
   - ground pings and the edge arrows use the same text.
6. **(2e) No stacked labels:** within a small screen area only the newest ping's label shows (code and range); the
   others there keep only their colour. The area follows the label size. The same on the map.
7. **Tests:** the colour order, the label suppression by area and age, the friendly sprite rule (never the X), the
   size rule taken from the game's text.

### Seb's answers (2026-12-21)

1. **Teal:** picked by us, around `#00B39E`, checked for distance to the wingman cyan `#00FFFF`, the palette cyan
   `#40FFFF` and the HUD greens; added to the Lunacy colour doc for Seb to compare.
2. **Teal everywhere:** the map's friendly frame turns teal too. Friendly pings are teal on the HUD, the map and the PNG
   list; enemy pings orange everywhere. The phase 5 slot "Friendly unit ping" gets the teal default.
3. **(2e) on the HUD and the map.**

### Added: the fresh-ping flash (Seb, 2026-12-21)

- When a unit ping is new, the unit's marker and its label flash twice within about 1 s between the unit's normal colour
  and the ping colour, then stay in the ping colour: enemy red, orange, red, orange, then orange; friendly blue, teal,
  blue, teal, then teal. The game's normal side colour and the ping slot colour only, never the game's warning colour.
- All pings, one's own too (it confirms the ping landed); on both HUDs and on the map (frame and labels).
- The game's own marker flash is the missile warning (`ThreatList.OnMissileWarning` -> `CombatHUD.FlashMarker` ->
  `HUDUnitMarker.SetFlashing`; physical `MarkerInput.isFlashing`). It always wins: missile warning (game) > lock (game
  green) > ping (with its flash) > wingman > outdated > side. A ping flash is two flashes only and never the warning
  colour, so it cannot pass for that warning.
- Tests: the flash timeline (colour at t), the order with a missile warning, every ping flashes.

### Built (0.11.0, 2026-12-21)

- **Colour order** (`Core.HudColours`, `Game.PingLocks`): missile warning (game) > lock (game) > ping (with its flash) >
  wingman > outdated > side, one applies.
  - Legacy HUD: the game repaints a marker only on events (`UpdateColor`) and every frame only while `fresh` (a new
    contact's 1 s fade from the warning colour) or `flashing` (the missile warning, a 20 rad/s blink with the warning
    colour); NO-Pings paints pinged and outdated markers every frame after the HUD update, at the game's alpha
    (`opacity`, halved while outdated at full size), and leaves a marker to the game while it flashes, is selected, or
    (unpinged) fades in as new; a marker it stops painting gets `UpdateColor` back. Outdated markers are tracked through
    a postfix on `SetOutdated`, so only those are looked at.
  - Physical HUD: the same order in the `SetupMarkerForUnit` postfix (wingman colour included now); `isSelected` is no
    longer set for pings (0.10.0 did, which stopped a pinged unit's missile warning blink); the outdated test is the
    game's `IsTargetPositionAccurate(unit, 20)` (buildings, scenery, containers never).
- **Ping look:** the unit's own icon (no sprite swap, never the lock's X on a friendly), the lock's full size kept from
  0.10.0, in the ping colour; on the map the frame and labels in the ping colour; in the PNG list the icon and the row
  text. Unit-ping labels take the ping colour everywhere (`PingStyle.LabelInSenderColour` false); ground pings keep the
  sender's.
- **Teal** `#00AE9A` (near Seb's `#00B39E`, CIEDE2000 1.4 from it): CIEDE2000 21.0 from the wingman cyan `#00FFFF`,
  21.2 from the palette cyan `#40FFFF`, 31.9 from the green `#00FF00`, 24.1 from the spring green `#40FF9F`, 35.8 from
  the map's friendly blue `#008FFF`, 53 from the orange; CIE76 at least 30 from every meaning colour. The new default
  of "NO-Pings Friendly Unit Ping"; a theme file older than version 2 that still holds the old `#2F5BFF` takes the teal,
  one chosen later stays. Added to the Lunacy colour document's variables (`design/make_sketch.py`).
- **Flash** (`Core.PingFlash`, `Core.FlashClock`): 0.25 s steps, normal, ping, normal, ping, then steady from 0.75 s;
  counted from when this client first saw the ping (HUD and map in step), no flash for a ping first seen older than 2 s.
- **Labels (2a, `Game.HudLabels`):** pooled copies of the game's own lock text as siblings on its HUD
  (`CombatHUD.targetInfo` on the legacy HUD; `PhysicalHMDCenter.targetInfo`, placed with
  `CameraHelper.ScreenToCollimatedLocal` like `UpdateTargetInfo` does, on the physical one); size, font, material and
  layout copied from it every frame, so the text-size setting applies. Text as the game writes it: `"[player]\ncode\n\n\nrange"`
  at the marker for a unit, the sender's name the same way for a ground ping, one line at an edge arrow, one line under a
  waypoint's icon. The overlay's own labels stand in only while the game's text is not there.
- **No stacked labels (2e, `Core.LabelSpread`):** within 4 x 5 label sizes of a shown label only the newest ping's
  label shows; on the HUD and the maximized map; the markers keep their colours.
- **Physical lock text (IL):** `PhysicalHMDCenter.UpdateTargetInfo` takes the first target of
  `WeaponManager.GetTargetList()`, its screen position from `PhysicalHUDMarkerManager.TryGetMarker` (else
  `WorldToScreenPoint`), sets `targetInfo.transform.localPosition = CameraHelper.ScreenToCollimatedLocal(camera, screen,
  PhysicalHUDRoot.i.CollimationDistance)` and the text `"[player]\ncode\n\n\n" + DistanceReading` (the distance in 1 m steps
  below 1 km, else 50 m); `ApplyTextSizes` sizes it through `PhysicalTextScaler.Apply(PhysicalHUDScaling.TextFactor, ...)`.

## Phase 15 (plan, Seb 2026-12-21): 0.11.0 test; row text size, the PNG top box, brighter ping colours

Seb's 0.11.0 test (Discord 2026-12-21 ~04:03, reference shot "ehm2"):
- **Works:** no stacked labels in a convoy (HUD and map); HUD label and icon sizes follow the game's settings; titles.
- **Fresh-ping flash:** works, but is not obvious enough. First step: brighter, more neon orange and teal.
- **PNG top box:** unchanged, too big: much empty space around CLEAR PINGS and the share line.
- **Row text (PNG and WP):** overflows much more than before; the text is about twice the TGT row's. In "ehm2" the PNG
  rows read "| Hg96 | 5.6nm | 0:12" (the unit code and the sender cut to nothing) and the last column still touches
  the right border; WP rows "10k ft | 3.4nm" the same size.

### Causes (0.11.0 code)

- **Row text:** since 0.10.1 a row shows copies of the TGT row template's texts (`RowLine.Copy`), with auto-sizing off
  and `fontSize` taken from the template. The TGT row's texts are auto-sized; a template that has never been drawn holds
  its stored size (clamped only to its auto-size maximum), not the size the TGT rows show. 0.10.0 drew in the template's
  own texts, so TMP sized them ("ui2" shows the right size). The fixed column widths were then measured for the wrong
  size, so the cut took the code and the sender, and the columns ran into the border.
- **PNG top box:** `TgtLayout.Measure` takes the box's inner inset at the top from the TGT filter box's top to the CLEAR
  TARGETS button's top. In the TGT box that button sits in the second row, under RESET FILTER, so the inset holds a
  whole button row; `TopBox` uses it above and below, which centres CLEAR PINGS in a box about twice too tall.

### Plan

1. **Row text at the TGT row's shown size** (PNG, WP, WING):
   - the size from a TGT row the game has drawn (`TargetListSelector`'s list, name and distance texts after their
     auto-size ran); without one, the template copy laid out once at the real row height with a sample ("SAM R",
     "Hb99 | 2.0nm") and its auto-size forced (`ForceMeshUpdate`), and that size frozen;
   - never above what fits the row height; the column widths measured only after the size is known (and again when it
     changes);
   - the main label (the unit code, at most 6 characters) is never cut; the sender is cut first, to "…".
2. **Right edge:** the right group ends at the TGT row's own inner right inset (its distance text's right edge to the
   row's), less the scrollbar while it shows; the panel dump lists per list: the TGT row text's shown size and ours,
   each column's measured and drawn width, and the right inset.
3. **PNG top box:** the inner inset at the top from the box's top to its topmost control (RESET FILTER), at the bottom
   from its lowest control (CLEAR TARGETS) to the box's bottom; CLEAR PINGS and the share line then sit like CLEAR
   TARGETS. WING and WP use the same insets. The panel dump lists the TGT box's insets and ours.
4. **Brighter ping colours** (the first step for the flash): new defaults for the two slots, a colour file
   version 3 moving untouched old defaults (`#FF7A00`, `#00AE9A`) to the new ones; the colour checks in the tests
   updated (CIEDE2000 to the cyans and greens at least 14).
5. **Tests:** Core: the size rule (shown size, row-height cap), the cut order with an uncut main label, the inset rule,
   the version-3 colour migration.
6. Version 0.11.1.

### Seb's answers (2026-12-21)

1. **Colours: the brightest pair.** Enemy unit ping `#FFA726` (CIEDE2000 33 from the enemy red it flashes against, was
   19 with `#FF7A00`; 24 from the selected yellow), friendly unit ping `#00F5C4` (47 from the friendly blue, was 36;
   14.4 from the wingman cyan `#00FFFF` and the palette cyan `#40FFFF`, 15.5 from the panel green `#80FF83`, 21 from
   the lock green). Seb accepts the teal being close to the wingman cyan.
2. **Plan only for now:** no build until Seb says so (more test points may come first).

### Added: the game's "?" icon for outdated air contacts on the HUD (Seb, 2026-12-21)

Seb: the outdated colour works; on the map the colour alone is enough and stays as it is. On the HUD the air contact's
triangle needs more: a small "?" inside the triangle of an outdated air contact.

- **What the game does (IL):** `HUDUnitMarker.SetOutdated` stores `outdated`; only a SELECTED (locked) marker swaps its
  sprite, to `GameAssets.targetUnitSpriteOld` (`SelectMarker` the same; the physical HUD in `SetupMarkerForUnit`). An
  unlocked outdated contact keeps its triangle; 0.11.0 adds only the outdated colour at the game's alpha.
- **Seb (2026-12-21):** the game offers an icon with a "?", but only when an outdated ground or air contact is locked.
  Decided: use that game icon, air only.
- **Plan:**
  1. An UNLOCKED outdated air contact (aircraft and helicopters; the same 20 m test as the colour) shows the game's own
     `GameAssets.targetUnitSpriteOld` instead of its triangle, in the marker's colour from the colour order (outdated
     grey-red; orange or teal when pinged), at the game's alpha, so it stays apart from a lock's green. Back to the
     triangle as soon as the game calls the contact accurate again.
  2. A locked outdated contact stays exactly as the game draws it. Ground and sea contacts keep their icon (the colour
     only). Minimized markers keep the game's minimized sprite. The map is unchanged (the colour alone).
  3. **Legacy HUD:** a postfix on `SetOutdated` / `SelectMarker` / the per-frame paint sets the image's sprite, and puts
     the marker's own `icon` back when it is accurate, unlocked or minimized (the game itself only swaps while selected).
  4. **Physical HUD:** the sprite is already in its atlas (`PhysicalHUDMarkerAtlas.GetAllSprites` lists it, and
     `SetupMarkerForUnit` uses it for a selected outdated unit), so the marker's sprite index is set the same way,
     without the selected flag (which would stop the missile-warning blink).
  5. **Tests:** Core: when the "?" icon shows (outdated, air, not minimized, not locked, not ground) and when the
     triangle comes back.

### Added: every distance the way the game measures it (Seb, 2026-12-21)

Seb: "regarding the distance discrepancy - fix it fully, use the same system as vanilla".

- **What the game does (IL):** `CombatHUD.ShowTargetInfo`, `PhysicalHMDCenter.UpdateTargetInfo`,
  `TargetListSelector_UnitItem.Update` (the TGT row), `TargetMarker.Update` (the map's lock box, "RNG ") and
  `ObjectiveInfoList_Item.Refresh` all show `UnitConverter.DistanceReading(FastMath.Distance(own aircraft, target))`:
  the 3D distance from the player's aircraft. For a unit, the target point is the faction's KNOWN position
  (`FactionHQ.TryGetKnownPosition`, the last seen place of an outdated contact), else its position; an objective its
  mission position. NO-Pings measured horizontally (`Core.Distance.Metres`, x/z) to the ping's point.
- **Plan:**
  1. One distance for every range NO-Pings shows: the PNG rows, the HUD labels on both HUDs, the edge arrows, the
     overlay waypoints, the map labels (phase 16's "RNG"), the WP rows. `FastMath.Distance` from the player's aircraft
     (`CombatHUD.aircraft`, as the game) in 3D, the reading from the game's own `UnitConverter.DistanceReading` (never
     a copy); without an own aircraft no range, as the game.
  2. **The target point:** a unit ping: the viewer's faction's known position of the unit (`TryGetKnownPosition`),
     else the ping's stored point; a ground ping: its point on the ground (with the terrain height); a waypoint: its
     point at its height (on the ground for GRD).
  3. **Not changed:** a waypoint's "reached within" test (`Routes`) stays horizontal: in 3D a ground waypoint could
     never be reached within 1 to 8 nm from high above. The column widths (`RowColumns`) keep their samples.
  4. **Tests:** Core: a 3D distance like `FastMath.Distance` (heights count), the known-position choice, no range
     without an aircraft, the reach test still horizontal.
  5. Closes the open point from 0.11.0 ("the range is horizontal; the game uses 3D").

### Built (0.11.1, 2026-12-21)

- **Row text size** (`Core.RowTextSize`, `Game.RowTextSizes`):
  - the row copies take the size the TGT rows SHOW: the largest size of a TGT row the game has drawn (looked for once
    a second until one is there);
  - else the template's own texts in one of our rows, laid out once at the row's real size with "SAM R" and
    "Hb99 | 2.0nm" and their auto-size forced (`ForceMeshUpdate`);
  - else the stored size; never above what fits the row height (a line's height per point measured in the font);
  - the column widths are measured at that size (and again when it changes).
- **Cut order:** a PNG row's unit code is never cut (`RowSpace.MainFixed`); the sender gives way first, to "…", then to
  nothing. WP and WING rows cut their names as before.
- **Right edge:** the right group ends at the TGT row's own inner right inset (`Core.RowInset`: the distance text's
  right edge to the row's, 0 to 30 px), less the scrollbar while it shows and a row button.
- **Panel dump**, "Row texts" per list: the TGT row texts' shown size and where it came from, ours, each column's
  measured and drawn width, the right inset, what was cut.
- **Top boxes** (`Core.BoxInsets`): the TGT filter box's inner inset at the top to its topmost control (RESET FILTER),
  at the bottom from its lowest (CLEAR TARGETS); PNG, WP and WING take both. The dump lists the TGT insets and ours.
- **Colours:**
  - `#FFA726` and `#00F5C4` are the slots' defaults;
  - colour file version 3: a file older than that holding `#FF7A00` or `#00AE9A` takes the new default (each retired
    default carries the version that retired it, so a `#2F5BFF` chosen in a version 2 file stays);
  - the Lunacy variables are updated;
  - CIEDE2000 of the teal: 14.4 from `#00FFFF` and `#40FFFF`, 15.5 from `#80FF83`, 21.4 from `#00FF00`, but only 9.5
    from the palette spring green `#40FF9F` (not in Seb's list);
  - the orange: 32.7 from the enemy red, 23.9 from the selected yellow, 7.4 from the Primeva faction orange `#FFB800`.
- **"?" icon** (`Core.OutdatedAirIcon`):
  - Legacy HUD: each frame, an unlocked, full-size marker of an outdated enemy aircraft or helicopter (the `outdated`
    flag, the "Mark outdated enemies" switch) gets `GameAssets.targetUnitSpriteOld`, also again after the game's
    `UpdateMaximized`; the unit's `icon` comes back when that ends, unless the game manages the sprite (selected,
    minimized).
  - Physical HUD: `iconIndex` = `PhysicalHUDMarkerAtlas.GetSliceIndex(targetUnitSpriteOld)` (looked up until the atlas
    has it, logged once) when the game's 20 m test says outdated, the marker is not minimized and not selected;
    `isSelected` untouched.
- **Distances** (`Core.GameDistance`, `Game.GameRange`):
  - every range is `UnitConverter.DistanceReading(FastMath.Distance(CombatHUD.aircraft, P))`: PNG rows, HUD labels on
    both HUDs, edge arrows, overlay waypoints, map labels, WP rows;
  - P (`PingPositions.RangePoint`) is the unit's known position for the viewer's side, a waypoint at its height, else
    the ping's ground point without the 3 m drawing offset;
  - no own aircraft means no range; the lists take it through `rangeOf`; the reach test stays horizontal.

## Phase 16 (plan, Seb 2026-12-21): map pings and the game's lock box without conflict

Seb, with three shots in Discord (2026-12-21 04:16):
- **"map lock icon plus our ping":** a pinged, locked aircraft. The game's white lock square with its texts (name
  above, RNG below, SPD / ALT / HDG right); inside it our smaller orange frame, and our orange "VT-7" / "2.7nm" lying
  on the game's "VT-7" / "RNG".
- **"multiple vanilla locks":** zoomed out, the game draws one lock box full and the others near it grey and dim.
- **"multiple pings":** each ping its own small frame, none dimmed; only the newest label (2e works).

Seb's points: 0) the map's ping highlight in exactly the HUD's ping colours; 1) our square identical in size to the
game's lock square, so nothing conflicts when a pinged contact gets locked, the text the same; 2) copy the game's
dimming of crowded lock boxes for our pings, so 1) does not conflict either.

### What the game does (0.35 IL)

- **The lock box:** `UnitMapIcon.OnSelectIcon` instantiates `DynamicMap.targetMarker` (a `TargetMarker`) in
  `DynamicMap.infoLayer` and adds it to `DynamicMap.mapMarkers`. `TargetMarker.Update` sets its `localScale` to one
  times 1 (maximized) or 0.5 (minimap), divided by the map image's scale (the same size on screen at every zoom), its rotation to
  zero and its `localPosition` to the icon's. Its texts (`UnityEngine.UI.Text`): `infoName`, `infoPlayer`,
  `infoSpeed`, `infoAlt`, `infoHeading`, `infoRange` (`"RNG " + UnitConverter.DistanceReading(` the 3D distance `)`).
- **Full:** `Show(true)`: the square (`MapMarker.markerImg`) and the texts white at alpha 0.75.
- **Masked:** `TargetMarker.DynamicHide`: without `MapOptions.showTargetInfo` or off the maximized map, `Show(false)`;
  else a box with a NEWER `TargetMarker` (later in `mapMarkers`) within 80 units (`transform.position`) is masked:
  `Mask()` turns the square and the texts grey at alpha 0.5 and hides `infoRange`.

### Plan

1. **Colours (0):** the map's ping look takes the HUD's ping colours from the same slots and the same function (phase
   15's `#FFA726` / `#00F5C4` included); the same flash timeline; the same order (missile warning > lock > ping >
   wingman > outdated > side).
2. **The unit's map icon** turns the ping colour too, like the HUD (Seb): through `UnitMapIcon.UpdateColor` (a postfix,
   the colour order deciding); back to the game's colour when the ping ends. The game's selected colour wins while
   locked.
3. **The ping box (1):** a copy of the game's lock square: the `markerImg` of `DynamicMap.targetMarker` (sprite, size,
   image type), placed and scaled the way `TargetMarker.Update` does (the icon's `localPosition`, one times 1 (maximized) or 0.5
   over the map image's scale, upright), in the ping colour. It replaces the frame sized from the icon.
4. **The labels:** copies of the lock box's `infoName` (above) and `infoRange` (below) at their places, font and size:
   the name or code as `infoName` shows it, and `"RNG " + DistanceReading(` the 3D distance `)` exactly as the game
   writes it. No SPD / ALT / HDG (those stay the lock's).
5. **Lock wins:** while the unit has the game's lock box (its `UnitMapIcon.targetMarker` is set), our box and labels
   hide; the game's box sits in the same place at the same size, so nothing jumps or overlaps. The PNG row and the HUD
   are unchanged by this.
6. **Crowding (2), the game's rule:** a ping box is masked when a newer ping box, or any game lock box, lies within the
   game's 80 units (`transform.position`, on the maximized map). Masked: the box in the ping colour at half strength
   (Seb), the name dimmed the same way, the RNG line hidden, as the game's `Mask` does. Without the target-info option
   or on the minimap: the box only, as the game's `Show(false)`. This replaces the map's own 2e label rule
   (`LabelSpread` stays for the HUD).
7. **Tests:** Core: the masking rule (newest wins, a lock box always counts, 80 units), the label texts (RNG format,
   3D distance), the hide-while-locked rule, the icon colour order.
8. Version: after phase 15 (0.11.1), as 0.11.2 or folded into 0.11.1, as Seb decides.

### Seb's answers (2026-12-21)

1. **Masked ping box:** the ping colour at half strength (still readable as a ping), the RNG line hidden.
2. **Range text:** "RNG 7.1nm", the 3D distance like the game's lock box.
3. **The map icon:** recoloured too, like the HUD (icon, box and labels in the ping colour).

### Built (0.12.0, 2026-12-21)

- **Colours (0):** the map takes the HUD's ping colours, the same slots and function (`PingLocks.PingColour`, phase 15's
  `#FFA726` / `#00F5C4`), the same flash and order.
- **The unit's map icon (Seb's answer 3):** `StaleColours`' `UnitMapIcon.GetColor` postfix decides by `HudColours`:
  the game's selected colour (a lock) > ping (with its flash) > wingman > outdated > side. `UnitMapIcon.UpdateColor` is
  called when a ping comes or goes and on every frame of its flash, then once more.
- **The ping box (1, `Game.PingBoxes`):**
  - a copy of `DynamicMap.targetMarker` (its game script stripped) in a container of ours in `DynamicMap.infoLayer`;
  - placed and scaled as `TargetMarker.Update` does: the unit icon's `localPosition` (else the ping's map point),
    rotation zero, `localScale` one times 1 on the maximized map or 0.5 on the minimap, over the map image's scale (IL;
    the plan text had 0.5 and 1 the other way round);
  - the square is `GameAssets.targetUnitSprite` for both sides, never the friendly X (`targetUnitSpriteFriendly`, which
    `ExtraSetup` puts on a friendly lock), in the ping colour, at full strength (or 0.6 while the ping fades);
  - it replaces the icon-sized frame; the 0.11 frame stays as the fallback when the prefab is not there.
- **Labels:** the copy's own `infoName` (the unit's code) and `infoRange` (`"RNG "` + the game's 3D range, none without
  an own aircraft), their place, font and size; the other texts (player, SPD, ALT, HDG) off. Texts only with
  `MapOptions.showTargetInfo` on the maximized map; the minimap shows the box only.
- **Lock wins:** while the unit's `UnitMapIcon.targetMarker` is set, our box and texts hide.
- **Masking (2, `Core.MapBoxRules.Masked`):** on the maximized map, a ping's mark within 80 units (`transform.position`)
  of a newer ping's mark or of any game lock box (`DynamicMap.mapMarkers`' `TargetMarker`s) is masked:
  - a box: half strength, its name dimmed the same, no RNG line;
  - a ground ping: its name dimmed, no range.
  This replaces the map's 2e rule; the HUD keeps `LabelSpread`.
- **Prefab sizes:** read at run time; the log's "ping boxes" line lists the square's size and sprite and the name and
  range texts' font, size and place.

## Phase 17 (plan, Seb 2026-12-21): outdated pings without a range; no flash, a TGT / PNG line instead; box-only map pings

Seb's 0.12.0 test results and fixes:
1. **Outdated contact pings:** a ping on an outdated contact shows no range: on the map "RNG -" as the game's lock box
   does, on the HUD nothing. When the contact reappears while the ping is still on, the ping updates and shows its
   range again.
2. **No flash:** the fresh-ping flash is not satisfactory; remove it. The HUD and the map simply switch from the game's
   red (or blue) to orange (or teal). Instead, to tell a ping from a lock and make it more obvious, a third text line
   above the unit's code:

   | Ping (orange) | Lock (the game's, green) |
   |---|---|
   | TGT | |
   | MBT | MBT |
   | icon | icon |
   | 3nm | 3nm |

   Locking a pinged unit removes the TGT line (it is now targeted); unlocking brings it back.

### What the game does (0.35 IL)

- **Map lock box:** `TargetMarker.Update` checks `FactionHQ.IsTargetPositionAccurate(unit, 20)` at every refresh.
  Accurate: "SPD ", "ALT ", "HDG " and `"RNG " + DistanceReading(FastMath.Distance(aircraft, unit))` (the unit's true
  position; "" without an own aircraft). Outdated: "SPD -", "ALT -", "HDG -", "RNG -". It switches back by itself.
- **HUD lock text:** `CombatHUD.ShowTargetInfo`: the name, three line breaks, the range to the faction's known position.

### Plan

1. **Outdated: no range** (the same 20 m test as the outdated colour and the "?" icon, checked at every label update):
   - map: "RNG -", exactly as the game's lock box;
   - HUD (legacy and physical): no range line; the code and the top line stay in their places;
   - the PNG row's range column: "-" (Seb).
   When the game calls the contact accurate again, the range returns at the next update: the label update must react to
   the accuracy changing, not only to the shown metres changing (`ShownMetres` caches today). With no range shown while
   outdated, the known-versus-true position difference of 0.12.0 no longer shows.
2. **The flash goes:** HUD and map switch straight from the game's colour to the ping colour when a ping starts and back
   when it ends. `PingFlash` / `FlashClock` and the map icon's repaint during the flash are removed; decision 112 is
   superseded. The game's missile-warning blink is unchanged and still wins.
3. **The top line** (unit pings only; ground pings keep their label, Seb):
   - an enemy unit ping: "TGT"; a friendly unit ping: "PNG" (Seb; "TGT" on a friendly could read as "shoot this");
   - in the ping colour, one line above the code, in the same font and size as the code (the game's lock text on the
     HUD, `infoName` on the map);
   - the HUD keeps the game's lock text layout: the code, the gap for the icon and the range stay where the game puts
     them; the top line goes one line above the code;
   - it shows, hides, dims and is masked together with the code (2e on the HUD, the 80-unit masking on the map);
   - **lock wins:** while the unit is locked, the game's lock look shows alone (no TGT / PNG line); unlocking brings the
     ping's lines back.
4. **The map icon keeps the game's colour (Seb, point 3):** on the map only the ping box and its texts (TGT / PNG, the
   code, RNG) take the ping colour; the unit's map icon underneath stays as the map draws it (side colour, the outdated
   grey-red, the game's selected colour), so an outdated or locked unit stays recognisable while pinged. This takes back
   phase 16's map icon recolouring (the `UnitMapIcon.UpdateColor` ping postfix); the HUD keeps recolouring its marker
   (phase 14). The outdated colour on map icons (0.4.4) stays.
5. **WING and PNG tidy-up (Seb, point 4):**
   - **To the PNG tab's top box** (under CLEAR PINGS and the "Pings: ..." line, in the same row style, the box hugging
     them): "Pings to WHOLE TEAM", "Sound PING SOUNDS", "Lifetime" and "Per player". Their settings and effects stay as
     they are; only their place changes.
   - **WING's top box:** "Enemies MARK OUTDATED" takes the place "Pings to WHOLE TEAM" leaves, above "On the HUD
     WINGMAN NAMES".
   - **WING's grey texts:** "No other player with NO-Pings on your side." stays; "N not on this server" goes; "Swatch:
     ... to be your wingman." goes; "Lifetime and pings per player apply to every ping you see." goes.
   - **The keys hint** ("Keys: Controls > Edit bindings > NO-Pings.") goes to the very bottom of WING's settings box, as
     its last line. The "* needs a server with NO-Pings (later)" note stays.
6. **WP tidy-up (Seb, point 5):** "Map ROUTE LINES" moves up, directly under "Reached within" (above the CLEAR / SET
   CURRENT / NEXT row); the grey hint "Heights in ft, GRD = on the ground. ... untick it to delete it." is removed, so
   the box hugs its controls.
7. **Tests:** Core: the label lines per kind (enemy TGT, friendly PNG, ground none, locked none), the outdated range
   ("RNG -" on the map, none on the HUD, "-" in the list) and its return, no flash (the ping colour from the first
   frame), the map icon's colour without the ping colour.
8. Version 0.13.0 (the look changes).

### Seb's answers (2026-12-21)

1. **Friendly unit ping:** "PNG" as the top line.
2. **The PNG list for an outdated contact:** "-" in the range column, back when accurate.
3. **Ground pings:** no top line; only unit pings get TGT / PNG.
4. **The map icon (Seb's point 3):** try the box-only look: the ping box and texts in orange / teal, the unit's map
   icon in its game colour, to tell locked and outdated units apart even when pinged.
5. **UI tidy-up (Seb's points 4 and 5):** the ping settings (WHOLE TEAM, ping sounds, lifetime, per player) move to the
   PNG top box; MARK OUTDATED to WING's top; three grey lines go from WING and the hint from WP; the keys hint to the
   bottom of WING's settings box; ROUTE LINES under "Reached within".

### Built (0.13.0, 2026-12-21)

- **Outdated: no range** (`Core.PingRange`, `Game.GameRange.Accurate`):
  - the test is the viewer side's `IsTargetPositionAccurate(unit, 20)`; buildings, scenery, containers, own-side and
    sideless units count as accurate;
  - it is asked at every label update: the map box writes "RNG -" (as `TargetMarker.Update`), the HUD labels on both
    HUDs leave the range line empty with the lines in place, the PNG range column reads "-";
  - the range is back at the next update once accurate; the overlay's and the map fallback's text keys hold the
    test's result, not only the metres.
- **No flash:** `PingFlash`, `FlashClock`, `PingService.Flash` / `FlashAge` and the map icon's repaint are gone; the HUD
  marker, its label and the map box take the ping colour from the first frame (`HudColours.Pick`). The missile-warning
  blink stays the game's and still wins.
- **The top line** (`Core.PingLines`):
  - "TGT" on an enemy unit ping, "PNG" on a friendly one, none on ground pings;
  - HUD (game lock text copies): `top\n` + the game's text + `\n ` (a balancing line), so the code, the icon gap and
    the range stay where the game puts them; an empty range keeps its line as a space;
  - at an edge arrow: the top line over the one-line "code range";
  - map: a copy of the box's `infoName` one line higher (the font's line height at its size), dimmed and masked with
    the name, hidden with the texts;
  - lock wins: a locked unit shows the game's look alone (the HUD label and the map box hide, as before).
- **Map icon:** `UnitMapIcon.GetColor` takes no ping colour any more (`Core.MapIconTint`: selected > wingman >
  outdated > side); the box and its texts carry the ping colour. The HUD marker recolour stays.
- **PNG top box:** "Pings to WHOLE TEAM", "Sound PING SOUNDS", "Lifetime" and "Per player" under CLEAR PINGS and the
  "Pings: ..." line, the same MAP OPTIONS rows and settings (applied through `PingService.ApplyConfig`); the box hugs
  them.
- **WING:** "Enemies MARK OUTDATED" above "On the HUD WINGMAN NAMES" in the top box; "N not on this server", the
  swatch line and the lifetime sentence are gone; the keys hint is the settings box's last line, under the server note.
- **WP:** "Map ROUTE LINES" directly under "Reached within"; the grey hint is gone.
- **Not touched:** the tab row text sizing (`RowLine` sizes, `RowColumns` widths), Gerry's open point.

## Phase 18 (plan, Seb 2026-12-21): full-label buttons, the TGT / PNG line kept while locked, waypoints 1 to 10

Seb, after 0.13.0:
- **WING:** remove the captions "Enemies" and "On the HUD"; the buttons get their full names and a matching size:
  "Highlight outdated contacts", "Wingman names on HUD".
- **PNG:** CLEAR PINGS and its grey line move to the bottom of the top box, below the other buttons; remove the
  captions "Pings to" and "Sound"; full-name buttons: "Ping entire team", "Ping sounds".
- **Try:** keep the orange / teal TGT / PNG line while a pinged unit is locked, so it shows that it is both pinged and
  locked.
- **Waypoints:** the numbers do not grow without end: at most 10; after that the next placement is WP1 and the old WP1
  goes, and so on.

### Plan

1. **WING top box:** no caption column; two buttons, one per row, across the box's inner width: "HIGHLIGHT OUTDATED
   CONTACTS" (the MARK OUTDATED switch, `StaleContacts`) and "WINGMAN NAMES ON HUD" (`WingmanNames`). Upper case like
   every button of the game's panels; their settings are unchanged.
2. **PNG top box**, top to bottom:
   - "PING ENTIRE TEAM" (was "Pings to WHOLE TEAM", `ShareWithTeam`) and "PING SOUNDS" (was "Sound PING SOUNDS"), no
     caption column, one per row, across the inner width;
   - "Lifetime" and "Per player" as now (caption and choices);
   - at the bottom: CLEAR PINGS with its grey "Pings: ..." line beside it, CLEAR at the TGT clear button's size as now.
   The box hugs its rows (phase 15 insets).
3. **Pinged and locked (a try):** while a pinged unit is locked, the game's lock look shows as now (green, the game's
   map box and texts, our box hidden), and the ping's top line stays: "TGT" / "PNG" in the ping colour, at the same
   place above the code:
   - HUD: above the game's lock text (its code), for a locked unit with or without the game's lock text shown;
   - map: above the game's lock box name (`infoName`), dimmed when the game masks that box;
   - unlocking gives the full ping look back; ending the ping leaves the game's lock alone.
   This replaces phase 17's "lock wins" for the top line only; the colours and the box stay the lock's.
4. **Waypoints 1 to 10:**
   - at most 10 own waypoints (`PingLimits.DefaultMaxWaypoints` 12 to 10; the server keeps its wider cap);
   - a new waypoint takes the first free number from 1 to 10, searching on from the last placed number (Seb: no
     removal while a number is free; e.g. WP5 unticked, the next one is WP5);
   - only when all 10 numbers are taken does the oldest waypoint go, and the new one takes its number (WP11 becomes
     WP1 while the old WP1 is removed, then WP2, ...);
   - with no waypoints left, numbering starts again at WP1 (as now);
   - **route order by placement, not by number:** `Routes.Ordered` sorts by number today, which would put a new WP1
     before WP2 to WP10; the route (current, next, NEXT, SET CURRENT, the route lines, the WP list) follows placement
     order, the number is only the label.
5. **Tests:** Core: the numbering (first free from the last placed, all taken = the oldest goes, empty = 1), the route
   order by placement across a wrap, the cap of 10, the top line while locked (HUD and map, masked), the button labels.
6. Version 0.14.0. The tab row text size (open point 0) stays Gerry's; not touched here.

### Seb's answers (2026-12-21)

1. **Waypoint numbers with a gap:** the first free number; nothing is removed while one is free.

### Built (0.14.0, 2026-12-21)

- **WING top box:** "HIGHLIGHT OUTDATED CONTACTS" (`StaleContacts`) and "WINGMAN NAMES ON HUD" (`WingmanNames`), one
  per row across the inner width, no caption column (`Core.PanelLabels`); settings unchanged.
- **PNG top box,** top to bottom: "PING ENTIRE TEAM", "PING SOUNDS" (full-width, no captions), "Lifetime", "Per
  player", then CLEAR PINGS (TGT clear button size) with its "Pings: ..." line at the bottom; the box hugs its rows.
- **Pinged and locked:**
  - HUD: while the player has a pinged unit locked, our marker look and our label stay off (the game's lock look), but
    the top line is drawn as a copy of the game's lock text (`PingLines.LockedHudText`): "TGT" / "PNG" with every other
    line blank, at the unit's HUD marker (else its known position's screen point), so it sits above the game's code
    whether the game shows its lock text for that unit or not. Off screen there is no line (no code to sit above).
  - Map: our box stays placed like the game's lock box with its square, name and range off; its top line stays above
    the game's `infoName`, hidden with the game's texts and at half strength while the game masks that box
    (`PingBoxes.LockBoxState`: `infoName` off = `Show(false)`, `infoRange` off = `Mask`; `Core.LockedTopLine`).
  - Unlocking gives the full ping look back; a ping's end leaves the game's lock alone.
- **Waypoints 1 to 10** (`Core.WaypointNumbers`):
  - `PingLimits.DefaultMaxWaypoints` 10 (the server half keeps 50);
  - a new own waypoint takes the first free number, searching from the last placed number itself (so a just-unticked
    last waypoint's number comes back: Seb's "WP5 unticked, the next is WP5") upward, wrapping after 10;
  - with all 10 taken the oldest is removed first (sent as a removal, so every receiver drops it) and the new one takes
    its number; with none left the numbering starts at 1 again.
- **Route order by placement:** `RouteState.Ordered` sorts by creation time, then id; the current pointer remembers (id,
  creation time); "the next after where it was", NEXT, SET CURRENT, the reach logic, the WP list and the map's route
  lines (`WaypointMap`) follow placement. An edited waypoint keeps its creation time (`WaypointEdit.WithAltitude`), and
  a wingman's waypoints carry their age on the wire, so the order holds on every client.
- **Server half and PingApi:**
  - route state on the wire is by id (`NOP1|V`: current id and done ids), never by number;
  - the server book keeps 50 waypoints per player and accepts repeated numbers (test);
  - `PingApi.Waypoints` lists them with their names in book order;
  - NO-Commander takes no waypoints (only commander-to-player pings since 0.20.3);
  - nothing assumed unique or increasing numbers, so neither needed a change.
- **Not touched:** the tab row text sizing (open point 0, Gerry's).

## Phase 19 (plan, Seb 2026-12-21): a pinged unit is always fully visible while the ping lasts

Seb: in some situations the game hides unit icons (for example most units while the landing gear is down, or by a
client setting). A pinged ground unit whose icon the game hides is only half visible today: our text and range show,
the icon does not. While something is pinged it must always be fully visible; when the ping ends, it disappears again
and the game's settings apply.

### What the game does (0.35 IL)

- **Legacy HUD:** `HUDUnitMarker.UpdateHidden(gearExtended)`, called on `Aircraft.onSetGear` and on
  `OnMapShowTypesChanged`: with the gear down a marker is `hidden` unless `alwaysMaximized` (set in its constructor for
  aircraft only); with the gear up a downed pilot (`PilotDismounted`) is hidden when `MapOptions.showPilotIcons` is off.
  Hidden means only `image.enabled = false`, which is why our label stays and the icon goes.
- **Physical HUD:** `PhysicalHUDMarkerManager.LateUpdate` builds no marker at all for a unit that is not an `Aircraft`
  while `gearDeployed` or `CombatHUD.landingMode`, nor for a `PilotDismounted` with `showPilotIcons` off.
- **Map:** to be checked for the same kinds of rules (pilot icons, any type filter behind `OnMapShowTypesChanged`).

### Plan

1. **The rule:** while a unit ping is active and shown to this player (not unticked in the PNG list), the unit's icon
   shows in full on both HUDs and the map, whatever the game's hiding rules say (gear down, landing mode, pilot icons
   off, map type filters). When the ping ends, is removed or is unticked, the game's rules apply again at once.
2. **Never a label without its icon:** our TGT / PNG line, code and range show only together with the icon; where the
   icon cannot be shown (the unit is not known to this side), the ping falls back to its plain marker at the ping's
   point, as today for an unknown unit.
3. **Legacy HUD:** a postfix on `UpdateHidden` that clears `hidden` and turns the image (with its own sprite) back on
   for a pinged unit; when its ping ends, `UpdateHidden(CombatHUD.aircraft.gearDeployed)` runs again so the game's
   state returns.
4. **Physical HUD:** the gear / landing-mode and pilot-icon filter in `LateUpdate` lets pinged units through (a
   transpiler on that condition, or our own marker added for a dropped pinged unit through the game's marker path), so
   their marker is built like any other: tracking, outdated rule, the "?" icon, colours, lock.
5. **Map:** the same rule for any game rule that hides a unit's map icon (research list in the Built section).
6. **Not affected:** ground pings (no unit); a unit this side does not know (no marker to show); locks (the game's look
   as in phase 18).
7. **Tests:** Core: the forced-visible rule (active, shown, unticked, ended), restore at the end, the label only with
   its icon, the per-reason list (gear, landing mode, pilot icons).
8. Version 0.14.1. The tab row text size (open point 0) stays Gerry's.

### Added: the PNG row of an outdated contact like the TGT row (Seb, 2026-12-21)

Seb: for a ping on an outdated contact the PNG row takes exactly the style of the TGT row for a lock on such a target:
instead of the grid and "-" for the range, a single "?"; grid and range come back when the target is revealed again.

- **What the game does (IL):** `TargetListSelector_UnitItem.Update` writes `"?"` instead of the grid when its
  `ShouldShowGrid` is false: `IsTargetPositionAccurate(unit, 100)` for a unit of another side (own-side units always show
  the grid). It then appends `" | " + DistanceReading(` the distance to `TryGetKnownPosition )` while the side tracks the
  unit, so the game's row can read "? | 6.0nm"; Seb wants the single "?".
- **Plan:**
  1. The PNG row of a unit ping: while the unit fails the TGT row's own test (`IsTargetPositionAccurate(unit, 100)`,
     own-side units never), the grid and range columns are replaced by one "?" (no separator, no range, no "-"); sender
     and time stay. Back to "grid | range" as soon as the test passes again (the list's refresh).
  2. **The threshold (Seb):** 100 m for the row, like the TGT row, so the PNG row matches the TGT row for the same unit.
     The HUD, the map ("RNG -"), the outdated colour and the "?" icon keep the 20 m test of the game's map lock box and
     HUD; between 20 and 100 m the row still shows grid and range while the map says "RNG -" (accepted).
  3. Phase 17's "-" in the PNG range column is replaced by this.
  4. The "?" takes the grid column's place; the column widths stay as they are (open point 0: the row text sizing is
     Gerry's).
  5. **Tests:** Core: the row text for an outdated unit ("?", no range), own side never, the 100 m threshold, the
     return of grid and range.

### Added: one text style on the map (Seb, 2026-12-21, point 1)

Seb: the font size and style of a ground ping and of a waypoint on the map should match our ping box (and the game's
lock box), for one design.

- **Today:** ground-ping labels and waypoint labels are copies of the game's objective-marker label
  (`ObjectiveMarkerManager.markerPrefab`'s `objName`, `WaypointMap.LabelTemplate`) with a dark outline of ours; the unit
  ping box uses copies of the lock box's `infoName` / `infoRange` (`PingBoxes`, phase 16).
- **Plan:**
  1. Ground-ping and waypoint labels on the maximized map become copies of the lock box's texts: the top text (the
     sender, or the WP number) from `infoName`, the ground ping's bottom text (its range) from `infoRange` (a waypoint has
     only the top text, point 2 below): their font, size, style and effects,
     scaled like the lock box (`TargetMarker.Update`'s scale over the map image's scale), so every map text is the same
     size on screen at every zoom. Our extra dark outline goes (the lock box texts have none).
  2. **Placement:** at the same offsets from the marker's centre as `infoName` / `infoRange` from the lock square, so
     names and ranges of boxes, ground pings and waypoints line up the same way.
  3. **Unchanged:** what the texts say (the sender and the range of a ground ping; no "RNG " prefix unless Seb asks), their
     colours (the sender's colour, the route colour), the current waypoint in bold, the masking and "show target info"
     rules of phase 16 for ground pings, no labels on the minimap.
  4. The game's own waypoint objective markers (the route waypoints drawn through `ObjectiveMarkerManager`) get the same
     text style for their labels; their icons stay.
  5. Without the lock box prefab (fallback), the current look stays.
  6. **Tests:** Core: one text spec for all three kinds (box, ground ping, waypoint), the offsets, the fallback.

### Added: map waypoints without the height (Seb, 2026-12-21, point 2)

Seb: for waypoints on the map remove the height text next to the number; just "WP1", "WP2" is fine; the height is in the
WP tab; the range on the HUD stays as it is.

- **Today:** `WaypointMap` writes `Waypoints.Title(p)` + " " + `Waypoints.HeightText(p)` (e.g. "WP1 10k ft"), plus
  " (done)" for a reached one.
- **Plan:**
  1. The map label of a waypoint is its title only: "WP1", "WP2", ... in the lock box's name style (point 1 above). The
     " (done)" mark of a reached waypoint stays (the map shows no other sign of it); the current one stays bold.
  2. **Unchanged:** the HUD's waypoint labels (number, height and range as now), the WP tab rows (height and range), the
     route lines.
  3. **Tests:** Core: the map label text per state (open, current, done) without the height.

### Built (0.14.1, 2026-12-21)

- **The game's hiding rules (0.35 IL):**
  - Legacy HUD, `HUDUnitMarker.UpdateHidden(gearExtended)` (on `Aircraft.onSetGear` and `onShowTypesChanged`): with the
    gear down `hidden = !alwaysMaximized` (aircraft only stay); with the gear up a `PilotDismounted` is hidden while
    `MapOptions.showPilotIcons` is off. Hidden: `image.enabled = false`, and `UpdatePosition` returns at once.
  - Physical HUD, `PhysicalHUDMarkerManager.LateUpdate`: over the tracked units, `(gearDeployed || landingMode)` skips
    every unit that fails `isinst Aircraft`, and `!showPilotIcons` skips every `isinst PilotDismounted`; a skipped unit
    gets no `MarkerInput` at all.
  - Map: one rule only, the pilot icons. `UnitMapIcon.UpdateIcon` (run for every icon by `DynamicMap.UpdateIcons`,
    active or not, a fifth per frame) switches a `PilotDismounted`'s GameObject off while `showPilotIcons` is off (and
    back on when it is on); `SetIcon` and `MapOptions.ToggleShowPilotIcons` do the same. The other options behind
    `ShowTypeChanged` (objectives, target info, jamming) hide no unit icons; there is no gear rule on the map, and
    airbase icons are not units.
- **Forced visible** (`Core.PingVisibilityRules`; the unit pinged, the ping drawn = not unticked, the unit known; the
  same set as the ping colour):
  - Legacy HUD: a postfix on `UpdateHidden` clears `hidden` for a pinged unit and puts its own sprite back; each frame a
    pinged unit's marker still hidden gets `UpdateHidden(gearDeployed)` run again, and one whose ping ended or was
    unticked gets it run again too, so the game's state returns at once.
  - Physical HUD: a transpiler swaps `LateUpdate`'s `isinst Aircraft` for `PingLocks.PassesGearFilter` (aircraft or
    pinged) and its `isinst PilotDismounted` for `PingLocks.HiddenPilot` (a pilot not pinged), so a pinged unit's marker
    is built the game's way; the swap counts are logged.
  - Map: the same swap on `UpdateIcon`'s pilot test, and a postfix that switches a pinged pilot's icon back on (hidden
    before by `SetIcon` or the toggle); when the ping ends the game's next `UpdateIcon` hides it again.
- **Never a label without its icon:** a known unit's HUD label goes with the game's marker; where the game draws none
  on screen, our own icon of the unit (in the ping colour) shows at the ping's point. On the map our box or our icon
  is always under the texts; an unticked ping now hides its info-layer copies too.
- **PNG "?"** (`PingRowText.Columns`, `UnknownPosition`): a unit ping of another side failing
  `IsTargetPositionAccurate(unit, 100)` shows "?" in the grid's place and no range (sender and time stay); back once
  accurate (the list's 0.5 s refresh). Phase 17's "-" is gone; the HUD, map, colour and "?" icon keep 20 m.
- **One text style on the map** (`Core.MapTextSpec`, `PingBoxes.MakeTexts`):
  - ground pings: the sender and range as copies of the lock box's `infoName` / `infoRange` (no square, no top line);
  - waypoints: the title as a copy of `infoName`;
  - both placed in the info layer at the mark's point and scaled like `TargetMarker.Update`, so the texts keep the
    lock box's offsets from the centre;
  - colours, the bold current waypoint, the masking and no minimap labels are unchanged; our dark outline is gone;
    without the prefab the old labels stay.
  - The objective-marker copies NO-Pings draws for waypoints keep their icons; the mission's own objective markers are
    not touched.
- **Map waypoint labels:** the title only ("WP1", "WP2 Seb"), " (done)" kept; the HUD labels and the WP rows unchanged.
- **Not touched:** the tab row text sizing (open point 0, Gerry's).

## Phase 20 (plan, Seb 2026-12-21): the 0.14.2 test, PNG rows like the TGT rows

Seb's 0.14.2 test, so far:
- **Works:** a pinged unit stays visible with the gear down; the tab row text size is "much better" (the drawn-size fix).
- **(1) The last column clips** at the right edge of the box again: the timer in PNG, the last entry in WP.
- **(2) Outdated contact:** locking one in TGT still shows its range; the "?" replaces only the grid. The PNG row must do
  exactly that. The map keeps "RNG -", as the game's map lock box does (and as our ping box does now).
- **(3) The gap after the unit icon:** the TGT row keeps a space between the icon and the name for its "lased" and
  incoming-missile indicators. PNG does not need it: the code goes right behind the icon, which leaves more room for the
  sender and the timer. The same in the WP tab ("WP1", "WP2" right behind the icon; Seb).
- **(4) Order like TGT:** "sender | timer | grid | range": our own information first, grid and range last as in the TGT
  row.

### Causes and plan

1. **Right edge (PNG, WP, WING):**
   - Today `RowLine.Layout` ends the right group at the ROW's right edge, less the scrollbar, the row buttons and the TGT
     row's own right inset. If the row reaches further right than what the list shows (its viewport mask, the list
     box's inner border), the right-aligned last column is cut. The oversized text of 0.11 to 0.14.1 hid this; with the
     right size it shows again.
   - The column widths are measured on the list's refresh. If the text size changes afterwards (a drawn TGT row found
     later, `RowTextSizes`), the widths stay at the old size.
   - **Fix:** the right group ends at the VISIBLE right edge: the smallest of the row's right edge, the scroll view's
     viewport right edge and the list box's inner right edge (all in the row's space, `GameLook.RectIn`), less the
     scrollbar while it shows and the TGT inset. The column widths are measured again whenever `RowTextSizes` changes.
   - **Dump:** the "Row texts" part lists per list the row, viewport and box right edges, the edge used, and the last
     text's right edge, so a still-clipping case shows its numbers.
2. **Outdated contact in PNG, as the TGT row (Seb):** "?" in the grid's place (the TGT row's own test,
   `IsTargetPositionAccurate(unit, 100)`, own-side units never), and the range STAYS: the distance from the player's
   aircraft to the side's known position (`TryGetKnownPosition`, as `TargetListSelector_UnitItem.Update` measures it);
   no range only without an own aircraft or a known position, as the game. This revises phase 19's single "?".
   Unchanged: the map box's "RNG -" (phase 17, the game's map lock box) and the HUD without a range line for outdated
   contacts (phase 17, Seb).
3. **PNG and WP: the label right behind the icon:** the main label (PNG: the unit's code; WP: "WP1", "WP2", ...) starts at
   the icon's right edge plus the TGT row's own gap between its checkbox and its icon (measured in the row), instead of
   the name placeholder's left edge. Seb: neither tab needs the TGT row's lased / incoming-missile indicator space.
   WING keeps its layout unless Seb asks.
4. **PNG order:** the right group becomes sender | timer | grid | range (`PingsTab` `Line.Set(sender, time, grid,
   range)` and the column samples in that order). The sender is still cut first ("…"); the code is never cut.
   Outdated: "Seb | 0:41 | ? | 6.0nm".
5. **Tests:** Core: the visible edge (the smallest of row, viewport and box), re-measuring on a size change, the PNG
   order, the outdated row ("?" and the range to the known position, own side never "?"), the main label's start after
   the icon (PNG and WP).
6. Version 0.14.3.

### Built (0.14.3, 2026-12-21)

- **Right edge (`Core.RowEdges.RightInset`, `RowLine.Layout`):** the right group ends at the TGT row's own inset counted
  from its distance text's right edge LESS that text's TMP right margin (`margin.z`, in the row's scale): the copies have
  no margin (`RowLine.Copy` sets it to zero since 0.10.1), so the inset measured from the rect alone let the last column
  run into the border. When the list's viewport cuts the row, the inset counts from the visible edge. The column widths
  are measured on every list refresh (PNG every 0.5 s), so a later size change is followed.
- **Dump:** "Row texts" lists per list the row right edge, the viewport right edge, the TGT text's right edge and its
  margin, the last text's right edge and where the main label starts (after the icon or at the TGT name's place).
- **Outdated row (`PingRowText.Columns`):** "?" in the grid's place, the range (`GameRange.Text`: 3D from the aircraft to
  the known position) kept, as `TargetListSelector_UnitItem.Update`; e.g. "Seb | 0:41 | ? | 6.0nm".
- **Label after the icon (`Core.RowEdges.AfterIcon`, `RowLine.MainAfterIcon`):** PNG and WP rows start their label at the
  icon's right edge plus the row's own checkbox-to-icon gap (2 to 12 px); WING unchanged.
- **Order:** PNG rows `Line.Set(sender, time, grid, range)` with the time, grid and range samples in that order.
- Tests 748 (`Phase20Tests`; phase 19's outdated-row test now expects the range). Built by me, not the agent.

## Phase 21 (plan, Seb 2026-12-21): no duplicate pings of one unit

Seb's bug: pressing the ping button on the map repeatedly with a unit nearby creates duplicate pings of the same unit
that fill up the list.

- **Cause:** every press makes a new ping with a new id (`PingService.PlaceOwn`); nothing checks for an active ping on
  the same unit, only the per-player cap (1 / 3 / 5 / 10) pushes the oldest out. The cockpit press goes the same way.
- **What the game does (0.35 IL):** `DynamicMap.SelectFromMap` takes the nearest unit icon within 100 px of the mouse
  whose image is a raycast target; `MapIcon.SelectIcon` turns that off for a selected icon, so a click next to a lock
  goes to the nearest unit NOT locked yet. Our ping pick (`HoverPick.NearestUnit`) uses the same 100 px but ignores
  the raycast condition (0.10.0, decision 104), so a locked unit can be pinged.

### Seb's answers (2026-12-21)

1. **Like the map lock:** a press near an existing ping first pings another unit close by, within the game's distance;
   only when no other unit is in range, or all in range are pinged already, the existing ping is refreshed.
2. **Two senders, one unit:** merged into one ping; the newer sender takes it over.

### Plan

1. **The map pick for a press** (`HoverPick`): of the pickable unit icons within 100 px (the game's radius; locked units
   still count, decision 104), the nearest unit WITHOUT an active unit ping (from anyone) is pinged. When every unit in
   range has one, the press refreshes the nearest of them. No unit in range: a ground ping, as now. The own aircraft
   keeps its ground ping below it (phase 9).
2. **Refresh** (`PingService`): an own active ping on that unit keeps its id; its creation time becomes now (the timer
   restarts), its point becomes the side's current known position, it moves to the top of the list and is sent again
   (receivers replace it by id and move it to the newest, `PingBook.Add`), with the ping sound. A unit pinged by another
   player: the press takes it over (point 3).
3. **One ping per unit** (`Core.PingBook`, on every client and the server half alike, so no new wire message): when a
   unit ping arrives (own or a teammate's) for a unit that already has an active unit ping from another sender, the
   older one leaves the book; the newest sender's ping stays. The PNG row, the HUD and the map show that one ping.
4. **Cockpit press:** the game's target-select pick stays (no cycling there); a press on a unit that already has an
   active ping refreshes it (own) or takes it over (another sender's) instead of adding a duplicate.
5. **Not changed:** ground pings (each press is a new ping, as now; Seb reported unit pings only), waypoints, the
   per-player cap.
6. **Tests:** Core: the pick order (the nearest unpinged within 100 px first; all pinged: the nearest pinged refreshed;
   none in range: ground), refresh (same id, new time, newest in the list), one ping per unit (the newer sender wins, on
   arrival in any order of senders), no duplicate from the cockpit press.
7. Version 0.14.4.

### Built (0.14.4, 2026-12-21)

- **One ping per unit (`Core.PingBook.Add`):** a player's unit ping on a unit that already has another active player ping
  (another sender, or a sender's duplicates from an older client) takes it out (`LastMerged`); an older one arriving
  after a newer one is not kept (`AddResult.Superseded`). Server markers and ground pings are not merged. The server half
  uses the same book, so every client and the server agree without a new wire message.
- **Refresh (`PingService.PlaceOwn`):** a press on a unit with my active ping (`PingBook.OnUnit`) sends that ping again
  with its id and the time now: it moves to the top here and at the receivers (`Add` replaces it by id, a newer copy goes
  to the end) and its timer restarts; the cockpit press goes the same way.
- **Map pick (`HoverPick.NearestUnit`, `Core.MapPickRules.Choose`):** within the game's 100 px the nearest unit without an
  active ping (`PingBook.PingedUnits`, anyone's), else the nearest pinged one; locked units still count.
- Tests: `Phase21Tests` (merge in both arrival orders, duplicates, refresh order, the pick, the hold binding). Built by me.

## Phase 22 (plan, Seb 2026-12-21): holding "Unping last" clears all your pings, like the game's unlock

Seb: the game's target lock clears ALL locked targets when the unlock key is held for a while; holding the "remove ping"
key should remove the whole list of your own pings the same way.

- **What the game does (0.35 IL, `ExtraUiInput.Update`):** on its "Cancel" action,
  `GetButtonTimedPressDown("Cancel", PlayerSettings.pressDelay)` calls `CombatHUD.DeselectAll(true)` (with
  `deselectAllSound`) and `DynamicMap.DeselectAllIcons()`; otherwise `GetButtonUp("Cancel")` calls
  `CombatHUD.DeselectLast()`. The single deselect fires on RELEASE, the clear-all once the hold reaches the player's
  press delay.
- **NO-Pings today:** the default config bindings already work that way: "Mod+Cancel" (unping last) and
  "Mod+Cancel:hold" (clear all) on the same chord, `Core.ChordTracker` firing "short" on release only when the hold did
  not fire. But the mod's own actions in the game's Controls menu (`RewiredActions`: "Unping last", "Clear all pings")
  are bound without a hold (`Binding.Direct(action)`), so a key bound to "Unping last" there removes one ping on the press
  and does nothing on a hold. Seb tested exactly that key.

### Plan

1. The Controls action "Unping last" gets a hold binding on itself: `Binding.Direct(RewiredActions.UnpingLast, hold:
   true)` for `PingAction.ClearAll`, so its chord group has both: a short press removes the last own ping on RELEASE, a
   hold to the player's press delay (`PlayerSettings.pressDelay`, the game's) removes all own pings once
   (`PingService.ClearOwn`, the "clear all" sound); the release after a hold does nothing.
2. **Pings only:** waypoints stay (the WP tab's CLEAR is theirs), as the default "Mod+Cancel:hold" does.
3. **Unchanged:** the default config chords; the separate Controls action "Clear all pings" (clears on the press).
4. **Note for players:** a key bound to "Unping last" now removes the last ping on release instead of on the press (the
   game's Cancel does the same).
5. **Tests:** Core: a game action with a short and a hold binding forms one chord group (short on release, hold once at
   the delay, no short after the hold); the "Unping last" action's group has both.
6. Folded into 0.14.4 with phase 21 (Seb decides).

### Built (0.14.4, 2026-12-21)

- `PingInput.Rebuild` adds `Binding.Direct(RewiredActions.UnpingLast, hold: true)` for `PingAction.ClearAll`; the chord
  group then has both (`ChordKey` ignores the hold flag): a short press removes the last own ping on release, a hold to
  `PlayerSettings.pressDelay` clears all own pings once. Tested in `Phase21Tests` (one group, short on release, hold once,
  nothing after the hold).

## Phase 23 (plan, Seb 2026-12-21): the wingman map info after the first MP test

Seb's first multiplayer test (with Gerry, 2026-12-21 ~18:06):
1. The wingman's player name keeps the game's blue while his icon has our colour; both should match.
2. The MAP tab's INFO on a wingman doubles the name: "Gerry3010 [TA-30 Compass]", below it "Gerry3010". Once is enough.
3. The MAP tab's INFO on a wingman shows weapon range circles as for a ground SAM; never for air units.

### What the game does (0.35 IL)

- Our wingman info (`WingmanTips`) is a copy of the game's map tooltip per wingman, refreshed by the game
  (`MapToolTip.Refresh`, `RefreshAirUnitTooltip`) and shown all the time; the game shows its own only on hover.
- **The text:** `Refresh` writes `MapIcon.GetInfoText()` into `infoText`; for a player's aircraft that is `unitName`
  ("Gerry3010 [TA-30 Compass]") + "\n" + `Player.GetDisplayName()` ("Gerry3010"), so the game itself names him twice.
  Its colour comes from the side (the icon's `GetColor`), while NO-Pings paints only the icon in the wingman colour.
- **The circles:** `RefreshAirUnitTooltip` enables `circle1` (red, the selected weapon's `targetRequirements.maxRange`)
  and `circle2` (cyan, size 0) for an aircraft of the viewer's own side, plus `line1` to its locked target.

### Seb's answers (2026-12-21)

1. The blue name was the map info next to the icon.
2. All three fixes only in our wingman info; the game's own hover tooltip stays as the game draws it.

### Plan

1. **Colour:** after every game refresh of one of our copies, its text takes the wingman icon's current colour
   (`iconImage.color`: the wingman colour, a ping colour while pinged, the game's selected colour while locked), as the
   ORDERS name-only label already does. A postfix on `MapToolTip.Refresh` that acts only on our copies (`WingmanTips`'
   own tooltips), never on the game's.
2. **One name:** in our copies the text keeps the first line ("Gerry3010 [TA-30 Compass]") and drops a second line
   that only repeats the player's name (`Core.WingmanInfo`: drop line 2 when line 1 already contains it).
3. **No range circles:** in our copies `circle1` and `circle2` are switched off after every refresh. The line to the
   wingman's locked target (`line1`) stays (Seb named only the circles).
4. **Unchanged:** the game's own hover tooltip (name twice, the circle on hover), SAMs and ground units, the ORDERS
   name-only label.
5. **Tests:** Core: the name rule (duplicate second line dropped, other lines kept, a non-player unchanged).
6. Version 0.14.5.

### Added: "Wingman names on HUD" as the game's own name tags (Seb, 2026-12-21, point 4)

Seb: the switch "WINGMAN NAMES ON HUD" still uses the old oversized font; it should show the game's own name tags,
permanently instead of only while the player looks at the wingman.

- **What the game does (0.35 IL):** `AllyInfo.UpdateAllyInfoOnHover` (legacy HUD) writes into `hoveredAllyInfo` (a TMP
  text on the HUD canvas) the player's display name, "\n", the aircraft's `definition.code` and "\n\n\n " (the gap for
  the marker), in the theme's `HudUnitFriendly`, at the hovered ally's `HUDUnitMarker`, enabled only while that marker is
  within 200 px of the screen centre (`GetLocalPosition().sqrMagnitude < 40000`); `RefreshSettings` sizes it to
  `PlayerSettings.hmdTextSize`. The physical HUD does the same with `PhysicalAllyInfo` (a 3D TextMeshPro at the
  collimation distance, sized by its `PhysicalTextScaler`).
- **Today:** `WingmanNames` draws its own overlay labels (`HudText`, the objective label's style), which come out far
  larger than the game's tag (the same cause as the 0.11 ping labels).
- **Plan:**
  1. Each wingman in view gets a copy of the game's tag (legacy: `hoveredAllyInfo` as a sibling on the same canvas;
     physical: `PhysicalAllyInfo`'s text with its scaler), with the game's text (name, code, the gap), font and size
     (following `hmdTextSize` / the physical text size), placed at the wingman's marker the way the game places its tag,
     shown all the time while the switch is on (no 200 px condition).
  2. **Colour:** the wingman's marker colour (the wingman colour; a ping colour while pinged), so name and icon match as
     in point 1. The game's own hover tag on a wingman takes the same colour (a postfix on `UpdateAllyInfoOnHover`), and
     our copy for that wingman hides while the game's tag shows him, so there is never a second tag.
  3. The old `HudText` labels of `WingmanNames` go. Off-screen wingmen: no tag (as now). Switch off: no copies.
  4. **Tests:** Core: the tag text (name, code, gap), shown while on and in view, hidden for the one the game tags itself.

### Built (0.14.5, 2026-12-21)

- **Our wingman map info** (`WingmanTips`, only our copies; the game's own hover tooltip is untouched): a postfix on
  `MapToolTip.Refresh` (and a pass every frame while a copy shows, because the theme's text applier can paint over the
  colour after a refresh):
  - the text takes the wingman icon's current colour (`iconImage.color`); the game's `Refresh` copies it too;
  - the repeated name goes: `GetInfoText` is `unitName` + "\n" + the display name, and `Core.WingmanInfo.OneName` drops
    a second line the first already holds (other lines kept, one-line texts unchanged);
  - `circle1` and `circle2` (enabled per refresh by `RefreshAirUnitTooltip`, `Behaviour.enabled`) are switched off;
    `line1` to the locked target stays.
- **Wingman names on HUD** (`WingmanNames`, rewritten; the old `HudText` labels are gone):
  - legacy: a sibling copy of `AllyInfo.hoveredAllyInfo` per wingman, at his marker image's `localPosition` (as
    `AllyInfo.LateUpdate` does), size, font and material copied from the game's text every frame (`RefreshSettings`:
    `(int)hmdTextSize`);
  - physical: a sibling copy of `PhysicalAllyInfo.hoveredAllyInfo` (a 3D TextMeshPro), at
    `CameraHelper.ScreenToCollimatedLocal(camera, marker screenPos, PhysicalHUDRoot.i.CollimationDistance)` (as
    `PhysicalAllyInfo.LateUpdate`), its size copied every frame (the game's `PhysicalTextScaler.Apply(TextFactor)` sets
    it on the original);
  - text as the game writes it (`Core.WingmanTag.Text`: display name via `Player.GetDisplayName(Other)`, "\n", code,
    "\n\n\n "), no 200 px condition; hidden like the game's tag while the wingman is locked (`GetTargetList`) or the
    HUD jammed (`jamAccumulation`), off screen, with the switch off, outside the cockpit view, and for the ally the game
    tags itself (`hoveredAlly` while its tag is enabled);
  - colour: the wingman colour, the teal ping colour while he is pinged; postfixes on both `UpdateAllyInfoOnHover` give
    the game's own hover tag on a wingman the same colour.
- **Not touched:** the tab row text sizing (`RowLine` / `RowColumns`).

## Phase 24 (plan, Seb 2026-12-22): commander markers for mission targets only, in a look of their own

Seb, after the commander-marker survey of 2026-12-22 (no round running; code of NO-Commander 0.20.3/0.20.4 and NO-Pings
0.14.5):
1. Objective and accepted-request markers are not needed: remove them. Commander pings are for mission targets.
2. Suggest fixes for the conflicts 1 (newer player pings mask commander markers), 2 (two markers on one unit) and 4
   (markers left after the official round end).
3. Levers: suggest a unique yellow; the top line of a commander target "CMD PRIO TGT" instead of "TGT"; a recon marker
   simply "RECON".
4. Plan fixes for the housekeeping points.

### The survey's facts this rests on

- **Sources** (NO-Commander `MapPings`, `PingMarkers`):
  - MissionTarget: strike / hunt = the target unit; SEAD = up to 3 radar SAMs; recon = a ground point at the 10 km
    square's centre; labels "Strike", "SEAD", "Hunt", "Recon I9"; TTL 0, kept until success / cancel / `/unable`.
  - Objective: "Objective" / "Supporting objective" ground points after every end_turn (`mark_objectives`).
  - AcceptedRequest: "CAP for Gerry" etc. for orders with `forPlayer`, 600 / 900 s.
- **Look today:** a commander marker on a unit looks exactly like an enemy player ping (the orange lock-box copy, "TGT"
  over the code, the HUD marker orange); its label shows only in the PNG sender column. Ground markers: a ring in the
  commander colour; all three commander colour slots default to `#00FF00` (the game's HUD objective green).
- **Conflicts:** (1) newest wins on the map (80-unit masking) and the HUD (`LabelSpread`), and commander markers keep
  their first creation time, so a newer player ping masks them; (2) phase 21's one ping per unit excludes server
  markers, so a player ping on a commander target gives two boxes, labels and rows; (3) forced visibility for the whole
  mission (not asked to change); (4) after the official round end mission markers stay until the next mission.

### Plan (suggestions for Seb to confirm)

1. **Only mission targets** (Seb):
   - NO-Commander (its session, on Seb's go): no more objective markers (the hidden `mark_objectives` after end_turn,
     `MapPings` objective sync) and no accepted-request markers (`LiveApi` forPlayer → `MapPings.Accepted`); the
     orders themselves stay as they are.
   - NO-Pings: clients no longer show the sources Objective and AcceptedRequest (also from an older NO-Commander); the
     server half keeps accepting them unchanged for PingApi v1, so nothing on the commander side breaks before its
     change. The WING switches REQUESTS* and OBJECTIVES* and their colour slots go; TARGETS* becomes COMMANDER.
2. **Conflict 1, priority:** commander markers are never masked by player marks. On the map's 80-unit masking and the
   HUD's label spreading, commander marks rank above player marks (the player's mark near a commander target is the one
   that dims and loses its range text); among commander marks, and among player marks, the newest still wins.
3. **Conflict 2, one marker per unit, the commander's wins:**
   - a press on the map prefers units without a player ping AND without a commander marker (`MapPickRules.Choose`
     counts both as taken); a press that still lands on a commander-marked unit adds no player ping (the unit is
     already marked for the whole side); the cockpit press likewise;
   - when the commander marks a unit that already has a player ping, that player ping leaves the book on every client
     (`PingBook`: a server marker on a unit supersedes player pings on it; the PNG row, HUD and map then show the
     commander's).
4. **Conflict 4, round end:** NO-Commander (its session) removes its mission markers at the official round end
   (`PingApi.ClearServerPings` for MissionTarget, the so far unused `NOP1|E` line), so none is left standing; the next
   mission clears as now.
5. **Look of a commander marker:**
   - **colour:** one new slot "Commander target", default lemon `#F2FF00` (Seb; first suggested `#FFF59D`, a pale yellow): CIEDE2000 12 from the
     game's map lock yellow `#FFEB04`, 25 from the ping orange, 20 from the Primeva orange, 25 / 22 from the HUD and
     panel greens, 22.5 from white. Saturated yellows (`#FFFF00` 5.5, `#FFF700` 3.4 from the lock yellow) would read as
     a locked unit on the map. Alternative: lemon `#F2FF00` (7.4 from the lock yellow, 21 from the HUD green);
   - **a target on a unit:** the same lock-box copy and HUD treatment as a ping, in the commander yellow, with the top
     line "CMD PRIO TGT" instead of "TGT" (HUD and map), the code and the range below; while the player locks it, the
     game's lock look shows with "CMD PRIO TGT" kept above the code (as phase 18 keeps TGT);
   - **recon (a ground point):** the ring in the commander yellow, the top text "RECON" (instead of "Recon I9"), the
     range below;
   - **PNG row:** the icon in yellow, the code (none for recon), then "CMD Strike" / "CMD SEAD" / "CMD Hunt" / "CMD
     Recon" in the sender column (the survey's unused `PingRow.KindLabel`), timer blank, grid, range.
6. **Housekeeping:**
   - NO-Pings: the WING note "* needs a server with NO-Pings (later)" and the asterisks go (point 1);
     docs/plan.md lines that still say player pings reach the commander (89-90, 140) corrected to decisions 6b / 136;
     `PingRow.KindLabel` used (point 5) instead of computed and unused.
   - NO-Commander (its session, already passed to Seb): `rules/players-and-comms.md:27` (says mission targets are no
     longer marked); the comment at `plugin/src/LiveMissions.cs:42` (fixed in NO-Commander 0.20.5, 2026-12-22); the
     phase 4 "rules text" item: the commanders'
     rules say that their mission targets show to players with NO-Pings as "CMD PRIO TGT".
   - Moot with point 1: the request-marker robustness notes and the ASCII / 48-character label limits (the shown texts
     are now fixed).
7. **Tests:** Core: the source filter, the priority in masking and label spreading, the one-per-unit rule with
   commander markers (both arrival orders), the pick counting commander markers as taken, the top lines, the colour
   distances, the PNG row text.
8. Version: NO-Pings 0.15.0; NO-Commander's part as its own version by its session.

### Seb's answers (2026-12-22)

1. **Colour: lemon `#F2FF00`** for the slot "Commander target" (CIEDE2000 7.4 from the game's map lock yellow
   `#FFEB04`, 21 from the HUD green, 31 from the ping orange); not the pale yellow.
2. **Conflict 1:** commander markers always on top; a player's mark near one dims and loses its range instead.
3. **Conflict 2:** no player ping on a commander target: the pick prefers other units, a press that still lands on one
   adds nothing.
4. **Conflict 2b:** the commander takes over a unit that has a player ping: the player ping leaves on every client.
5. **Conflict 4:** NO-Commander clears its mission markers at the official round end (its session).

### Built (NO-Pings 0.15.0, 2026-12-22)

NO-Pings' part; NO-Commander's (no objective / request markers, the round-end clear, the rules text) is its session's.

- **Sources** (`DisplaySettings.Shows`, `ShownOnClients`):
  - a client never shows AcceptedRequest or Objective markers, whoever sends them; that keeps them off the map, the
    HUD, the PNG list, the forced visibility and the colours, since all of those ask `PingService.Drawn`;
  - the server half and PingApi v1 accept them unchanged;
  - WING's "Show" row reads PLAYER / COMMANDER; the REQUESTS* / OBJECTIVES* row and the "* needs a server" note are
    gone; their config keys stay, described as unused.
- **Priority** (`MapBoxRules.Masked` with ranks, `LabelSpot.Rank`): on the map's 80-unit masking and the HUD's label
  spreading a commander mark (rank 1) ranks above player marks; within a rank the newest wins; a game lock box masks
  any ping mark as before.
- **One marker per unit, the commander's wins:**
  - `PingBook.Add` keeps no player ping on a unit with an active commander target (`Superseded`);
  - a commander target arriving for a unit removes the player pings on it (`LastMerged`), on every client alike;
  - server markers are never removed by player pings;
  - the map pick counts commander targets as taken (`PingBook.CommanderUnits` with the pinged units into
    `MapPickRules.Choose`);
  - a press that still lands on one, map or cockpit, adds nothing (`PingService.PlaceOwn`,
    `CommanderLabels.AllowsPlayerPing`).
- **Look:**
  - one colour slot "NO-Pings Commander Target" (the id `commanderMission` kept, so a chosen colour stays), default
    lemon `#F2FF00`; colour file version 4 moves an untouched old `#00FF00`; the old request and objective slots are
    skipped as unknown;
  - a commander target on a unit: the ping look (lock-box copy, HUD marker recolour, labels) in lemon
    (`PingMarks.Commander`, `PingLocks.ColourOf`), top line "CMD PRIO TGT" (`PingLines.TopLine(kind, commander)`), kept
    above the code while locked;
  - recon (a ground mission target): the ring in lemon, "RECON" as its name (`PingMarks.SenderName`), the range below;
  - PNG row: icon and code in lemon (none for recon), sender column "CMD Strike" / "CMD SEAD" / "CMD Hunt" /
    "CMD Recon" (`PingRow.KindLabel` = `CommanderLabels.Sender`: "CMD " and the label's first word, "CMD Target"
    without one), the timer blank (TTL 0), grid, range.
- **Housekeeping:** the plan's server-path lines say player pings stay between players (decisions 6b, 136);
  `PingRow.KindLabel` is used (above). The server views' `ServerColour` for the web map stays `#00FF00` (PingApi v1
  unchanged).

- **Seb, 2026-12-22 (before release):** the PNG sender column of a commander target is not built from its label: every
  mission against a unit reads "CMD PRIO TGT", recon "RECON"; no other texts or styles (`CommanderLabels.Sender`).

## Phase 25 (Gerry, 2026-12-23): LOCK PINGS, the pinged units become targets

Gerry's idea: a button that takes the pings over as targets. Gerry's answers (2026-12-23): all visible pings (own,
teammates', the commander's CMD PRIO TGT); added to the current targets, none is dropped; a button and a key.

### Built (NO-Pings 0.16.0, 2026-12-23)

- **Button** "LOCK PINGS" beside CLEAR PINGS on the PNG tab, green while there is something to lock, else grey.
- **Key** "Lock pings" in Controls > NO-Pings (Rewired id 4104), unbound by default; in the cockpit and with the cursor on
  the map.
- **Which units** (`Core.LockPings`): alive enemy units the game has a HUD marker or map icon for. Left out: ground pings,
  own-side and sideless units, pings unticked in the PNG list or switched off, units already locked (the game's
  `AddTargetList` does not check for duplicates), and units the TGT tab's filters exclude (the game's own select skips
  those as well). An outdated contact is locked like in the game.
- **Order:** the farthest is added first; the game inserts at the top, so the nearest pinged unit tops the list, above
  the targets locked before. At most 128 targets in all (the game's limit), the nearest first.
- **How** (`Game.TargetPings`): the steps of `CombatHUD.SelectUnit`, with the select sound once for the whole press.
- The pings stay. Client only: no wire message, server half or PingApi change.

## Phase 26 (Seb, 2026-12-24): permanent pings, one active waypoint, tidier keys

Seb's four points after the multiplayer test; his answers to the open questions are in the decisions below (155 to 160).

### Built (NO-Pings 0.17.0, 2026-12-24)

- **Waypoints on the map only.** The waypoint key and any waypoint binding are not armed in the cockpit
  (`BindingGroup.WorksIn`); the cockpit placement is gone.
- **Pings stay until removed.** No lifetime, no fade, no time column on PNG; the config entries Lifetime and MaxPerPlayer
  and their buttons are gone. 10 per player, fixed, ground and unit pings together; the 11th drops the oldest for everyone.
  They still go with their unit, when the player leaves or changes side, and with the mission. A commander ping keeps its TTL.
- **What the timer used to hide:** destroyed units are now checked twice a second whether drawn or not; the server half
  drops its copies on destroyed units itself (`ServerCopies.DropTargets`); a new or newly selected wingman, and the whole
  team when PING ENTIRE TEAM goes on, get the pings already placed. A wingman who is deselected keeps those he has until
  they are removed.
- **Keys** (Controls > NO-Pings): Ping modifier, Set ping, Remove ping, Set ground ping (new, id 4105, map and cockpit, never a
  unit), Lock all pings, Set waypoint. P and O are given to Set ping and Set waypoint once, only while the
  action is unbound and the key is free. The separate "Clear all pings" key is gone too (Seb: there is
  a button; holding Remove ping clears all as well). It and the "(click)" actions are hidden (not assignable) and their saved bindings deleted;
  the left and right mouse button with the modifier are fixed.
- **One active waypoint** across all routes (`RouteState.Active`): click a row to make it active; DONE (or flying within the
  radius) completes it and the next in line follows. SET CURRENT, NEXT and the separate selection are gone. HUD and map mark
  only the active one.
- **HEIGHT and REACHED WITHIN** change the active waypoint; a new one copies the last placed one (Seb's option B, a try).

**Mixed versions:** the server half before 0.17.0 drops its copies after 30 s, and older clients expire pings by their own
timer without telling anyone, so everyone and the server need 0.17.0.

## Phase 27 (Seb, 2026-12-24): small adjustments and UI cleanup

### Built (NO-Pings 0.17.1, 2026-12-24, client only)

- **LOCK PINGS** in the target ping's colour (the colour settings' "NO-Pings Enemy Unit Ping") while there is something to lock.
- **WING:** the Show switches PLAYER and COMMANDER are gone, every ping shows; their config entries go (ConfigVersion 8), with
  the two unused since phase 24. Two lines say where the keys and the colours are set.
- **CLEAR PINGS** (also holding Remove ping, and the modifier with the held unlock key) removes the own pings for everyone and
  hides the other players' on this client, as unticking does; ticking a row shows it again. Commander markers and later pings
  stay visible. The button is red while there is either.
- **Hints** in the empty PNG and WP lists name the player's real keys (`RewiredActions.KeyOf`, `ControlHints`): the first
  binding, keyboard before mouse before stick, or that there is none. Bindings typed into the config file are not named.
- **WP:** CLEAR WAYPOINTS, SHOW ROUTE LINES and DONE in one row, equal widths, the TGT buttons' height and text size; the "Map"
  row is gone.
- **PNG:** CLEAR PINGS and LOCK PINGS take the TGT buttons' text settings too (fixed size, no margin). The frames had their
  60x40 already; the text shrank to fit (panel dump of 0.16.0).

## Phase 28 (Seb, 2026-12-25): LOCK PINGS priority, the PNG header

### Built (NO-Pings 0.17.2, 2026-12-25, client only)

- **LOCK PINGS** (button and key) takes the players' pinged targets, own and teammates'; the commander's CMD PRIO TGT only while
  no player ping has a target. Player targets already locked still count, so a second press adds nothing; a player ping that
  cannot be locked (ground, friendly, hidden, unknown, filtered) does not. A unit pinged by both counts as a player's.
- **PNG header** "TARGET PINGS" instead of "NO-PINGS", like the game's "TARGET SELECTION".

## Phase 29 (Seb, 2026-12-26): synced player colours, wingman green, ORDERS shows the target

### Built (NO-Pings 0.18.0, 2026-12-26, client and server)

- **Four player colours:** 1 green `#00FF00` (the game's default HUD colour, `PlayerSettings.hudColorR/G/B` 0/255/0), 2 blue
  `#5C7CFF`, 3 yellow `#F2FF00` (the commander's default), 4 pink `#FF40FF`. Everyone starts with green. MY COLOR on the WING tab
  picks the own one (`Colours.MyColour`, 1 to 4); each player picks only his own, the square in the player list just shows it.
- **Sync:** the line `NOP1|O|sender|n` carries the number, never the shade. It goes to a teammate as soon as he turns out to run
  the mod, to all on a change (at most every 0.5 s), and to a server that runs NO-Pings, which relays it to the side, sends it to
  late joiners and reports it in PingApi's `Colour` (default shade). 0.17.x drops the line as an unknown type and shows green here.
- **Colour settings:** "NO-Pings Player Color 1" to "4" (ids `playerColour1` to `4`) instead of Player 1-8. A change is local. The
  old rows' values and the picks per viewer (`Colours.Players`) are dropped.
- **Uses:** ground pings, waypoints with lines and labels, the square. Pinged units stay orange and teal, commander targets lemon.
- **Wingman aircraft** `#00B400` instead of `#00FFFF`: of 13 greens on a map screenshot the best balance between the HUD green and
  the map's muted fields; `#00A000` is the second choice. An own colour set before is kept.
- **Map info:** INFO and AMMO as before without the line to the locked target. ORDERS: the player's name, below it the first
  target's code ("+n" for further known ones), and the line. No target, or none the side has a position for: the name only. The
  mod draws this line itself, because the game's `RefreshAirUnitTooltip` keeps the last line after the target is dropped and
  ignores whether the position is known.
- **0.18.1 (Seb, 2026-12-26), client only:** the target's code under the player's name in ORDERS is gone (confusing): the
  player's name and the line only. "WINGMAN NAMES ON HUD" shows the name without the aircraft type; while the switch is on
  the game's own tag on a wingman one looks at does the same.
- **Wingman colour back to `#00FFFF` in 0.18.1 (Seb, 2026-12-26):** the green of 0.18.0 was never saved as a default, so nothing
  has to be moved; an own colour set before is kept.
- **Player colour 2 is the wingman blue `#00FFFF` since 0.18.1 (Seb, 2026-12-26):** `#5C7CFF` was too dark. The server half uses
  the new shade in PingApi's `Colour` only after a server update.
- **Tab headers centred in 0.18.1 (Seb, 2026-12-26: PNG):** the TGT title is drawn at half scale and our copy took the scaled
  width from its left edge, so it sat 20 px too far left. One fix for PNG, WP and WING (`Core.PanelTitle.Place`).
- **Waypoint marker on the physical HUD in 0.18.1 (Seb, 2026-12-26):** circle, off-screen arrow and size indicator take the player's
  colour like the text (`WaypointHud.PhysicalMeshes`), the circle's glow too; mission objectives keep the game's colour.
- **Ground ping ring on the HUD in 0.18.1 (Seb, 2026-12-26):** same size, half the line, as thin as the classic HUD's waypoint
  circle (`Ui.HudRing`). Map and lists keep the old ring.
- **New waypoints** go on copying the last height and radius (Seb, 2026-12-26: keep it).
- **0.18.2 (Seb, 2026-12-26), client only:** the wingman request and "already your wingman" messages named the WP tab on the right
  panel, where the wingmen were until 0.7.0; now the WING tab on the left panel.
- **Hover in 0.18.2 (Seb, 2026-12-26), client only:** with INFO, AMMO or ORDERS the game's own tooltip no longer opens on a wingman
  whose info shows (a prefix on `MapToolTip.ShowTooltip`); until then our copy hid and the game's showed the name twice. HIDE, all
  other units and the case that our copy fails keep the game's tooltip.
- **Build path (Gerry, 2026-12-26), after 0.18.2:** the DLL held the full path of its .pdb, with the builder's user name. `PathMap` in
  `NOPings.csproj` makes it `/_/src/obj/...`, and `scripts/build.sh` stops before packing when a home folder path is in the DLL.
- **Open:** the in-game test. The server half needs a server update; without it the colours go over Steam only.

## Phase 30 (Gerry, 2026-12-30): LOCK PINGS as a double lock

### Built (NO-Pings 0.18.3, 2026-12-30, client only)

- **First press** (button or key): the players' pinged targets, own and teammates', as in phase 28. **Second press:** the
  commander's CMD PRIO TGT, added on top. Until now a second press added nothing.
- **No press counter** (Gerry): each press looks at the target list. While a player's pinged target is not locked, the press takes
  those; when all are locked, or there are none, it takes the commander's. So a player's target that was unlocked or pinged in
  the meantime comes first again, and with all of them locked by hand the first press already takes the commander's.
- **Unchanged:** which units can be locked, a unit pinged by both counts as a player's, the nearest on top, at most 128 targets. The
  button stays in the ping colour while the commander's are still open.

## Phases

0. Runtime UI dump in the game: done 2026-12-19 (results above).
1. Player pings over Steam: map, cockpit, bindings, cancel, the settings on the map. These work on any server
   (decision 3). Built 2026-12-20, in-game test open.
2. Friends: requests, colours from the Steam ID, waypoints and the follow waypoint for friends. Built 2026-12-20 as
   0.3.0, in-game test open.
3. Client-only tools: stale contacts built in 0.3.0, fading since 0.3.4; the measuring line deferred (decision 26).
4. Server path and NO-Commander (NO-Pings side built 2026-12-20 as 0.4.0, see above):
   - server pings from the commander;
   - player-ping copies to the server;
   - PingApi, web map layer, rules text.
5. Colours in the game's accessibility settings (plan above, Seb 2026-12-20): built 2026-12-21 as 0.9.0, in-game test
   open (Settings > Accessibility, also from the main menu).
6. Wingmen first, tidier panels (Seb 2026-12-20): built 2026-12-20 as 0.5.0 (see above), in-game test open.
7. The PNG and WP panels in the game's own look (plan above, Seb 2026-12-20): built 2026-12-21 as 0.6.0 from the
   game's TGT and HUD pieces found by type and field, with the panel dump for the in-game check (open).
8. Editing a waypoint (plan above, Seb 2026-12-21): select a row, the height and radius rows show and change it;
   SET CURRENT and DELETE act on the selection; the radius goes to wingmen in its own `D` line. Built 2026-12-21 as
   0.7.0 with phase 9, in-game test open.
9. Retire "follow me" (plan above, Seb 2026-12-21): a ping on the own aircraft is a ground ping; built 2026-12-21 as
   0.7.0 with phase 8, in-game test open.
10. One tab per page (plan above, Seb 2026-12-21): PNG and WP on the fifth buttons, WING (wingmen and settings) on the
    left sixth; the right sixth stays empty for the distance tool later. Built 2026-12-21 as 0.8.0 with phase 11 and Seb's
    later WP answers, in-game test open.
11. Pings like the game's target lock (plan above, Seb 2026-12-21): name or code above, range below; unit pings as the
    unit's NATO icon with an orange or blue border; the PNG tab like the TGT tab. Built 2026-12-21 as 0.8.0 with
    phase 10, in-game test open.
12. Unit pings in the game's own lock look (plan above, Seb 2026-12-21): no frame; the unit's own marker in the lock
    look in red or blue; labels like the lock's; HUD text and icon settings; the player's own lock wins; the map keeps its frame.
    Built 2026-12-21 as 0.10.0 with the TGT-exact layout, the shorter PNG text and the map pick fix, in-game test open.
13. Row info, titles, right edge (plan above, Seb 2026-12-21): sender | grid | range | time at a PNG row's end with
    long names cut; titles exactly like TGT's; no text into the right border; a compact PNG top box. Built 2026-12-21 as
    0.10.1, in-game test open.
14. Outdated contacts on the HUD; pings that recolour like a lock (plan above, Seb 2026-12-21): one colour order per HUD
    marker; enemy pings orange, friendly teal, the unit's own icon; a fresh ping flashes twice; labels as copies of the
    game's lock text; no stacked labels. Built 2026-12-21 as 0.11.0, in-game test open.
15. 0.11.0 test fixes (plan above, Seb 2026-12-21): row text at the TGT row's shown size, a right inset like TGT's, the
    PNG top box with the TGT box's real insets, brighter ping colours for the flash; the game's "?" icon for unlocked
    outdated air contacts on the HUD; every distance 3D to the known position, as the game measures it. Built 2026-12-21
    as 0.11.1, in-game test open.
16. Map pings and the game's lock box (plan above, Seb 2026-12-21): the HUD's ping colours on the map, the unit's map
    icon recoloured; the ping box a copy of the game's lock square with its name and RNG texts; hidden while locked; the
    game's 80-unit masking for crowded ping boxes. Built 2026-12-21 as 0.12.0, in-game test open.
17. Outdated pings without a range; no flash, a TGT / PNG line instead (plan above, Seb 2026-12-21): "RNG -" on the map,
    no range on the HUD, "-" in the list, back when accurate; the flash removed; enemy unit pings "TGT", friendly "PNG"
    above the code, gone while locked; on the map the box only in the ping colour, the icon in the game's colour; the
    ping settings in the PNG top box, WING and WP tidied. Built 2026-12-21 as 0.13.0, in-game test open.
18. Full-label buttons, the TGT / PNG line kept while locked, waypoints 1 to 10 (plan above, Seb 2026-12-21): WING and
    PNG buttons without captions; CLEAR PINGS at the bottom of the PNG box; the top line stays on a locked ping; at
    most 10 waypoints with numbers reused, the route in placement order. Built 2026-12-21 as 0.14.0, in-game test open.
19. A pinged unit always fully visible (plan above, Seb 2026-12-21): while a unit ping is shown, its icon shows on both
    HUDs and the map despite the game's hiding (gear down, landing mode, pilot icons, map filters); the game's rules
    again when the ping ends; never our label without its icon; the PNG row of an outdated contact a single "?" as in TGT;
    ground-ping and waypoint labels on the map in the lock box's text style; map waypoints labelled "WP1" without height.
    Built 2026-12-21 as 0.14.1, in-game test open.
20. PNG rows like the TGT rows (plan above, Seb 2026-12-21, 0.14.2 test): the right group ends at the visible edge; an
    outdated contact "?" for the grid with its range kept; the label right behind the icon (PNG and WP); sender | timer |
    grid | range. Built 2026-12-21 as 0.14.3, in-game test open.
21. No duplicate pings of one unit (plan above, Seb 2026-12-21): a press pings the nearest unpinged unit within the game's
    100 px first, else refreshes the pinged one; one ping per unit across senders, the newest wins. Built 2026-12-21 as 0.14.4, in-game test open.
22. Holding "Unping last" clears all your pings (plan above, Seb 2026-12-21): the Controls action gets the game's
    press-and-hold: release removes the last ping, a hold to the press delay removes all own pings. Built 2026-12-21 as 0.14.4, in-game test open.
23. The wingman map info (plan above, Seb 2026-12-21, first MP test): the text in the icon's colour, the name once, no
    range circles; only in our wingman info, the game's hover tooltip unchanged. "Wingman names on HUD" as the game's own name
    tags, permanently, in the wingman colour. Built 2026-12-21 as 0.14.5, in-game test open.
24. Commander markers for mission targets only, in a look of their own (plan above, Seb 2026-12-22): no objective and
    request markers; commander marks above player marks; one marker per unit, the commander's wins; cleared at the
    official round end; lemon yellow `#F2FF00`, "CMD PRIO TGT" / "RECON"; housekeeping. NO-Pings' part built
    2026-12-22 as 0.15.0, worked in several live rounds (Seb, 2026-12-25); NO-Commander's part is its session's.
25. LOCK PINGS (above, Gerry 2026-12-23): a button and a key that add the pinged enemy units to the target list. Built
    2026-12-23 as 0.16.0, tested by Gerry.
26. Permanent pings, one active waypoint, tidier keys (above, Seb 2026-12-24). Built 2026-12-24 as 0.17.0, server
    half live since; played in a live round as part of 0.17.1.
27. LOCK PINGS orange, no Show switches, hints with the real keys, CLEAR PINGS hides the others' (above, Seb 2026-12-24).
    Built 2026-12-24 as 0.17.1, used by several players in a live round, no issues found so far (Seb, 2026-12-25).
28. LOCK PINGS prefers the players' pings, PNG header TARGET PINGS (above, Seb 2026-12-25). Built 2026-12-25 as 0.17.2,
    in-game test open.
29. Four synced player colours, wingman green, ORDERS shows the locked target (above, Seb 2026-12-26). Built 2026-12-26 as
    0.18.0, in-game test and server update open.
30. LOCK PINGS as a double lock: the players' targets, then the commander's (above, Gerry 2026-12-30). Built 2026-12-30 as
    0.18.3, in-game test open.

**Fourth try, 0.14.2 (Seb, 2026-12-21: "try another fix without Gerry for now"; the entries should use the TGT tab's font
size):** the three earlier fixes compared font size NUMBERS only. The visible row texts are copies placed directly under
the row at scale 1 (`RowLine.Copy`), while the TGT row's texts (and our row's empty slots, cloned from the same template)
carry the template's own scale chain; the titles, which look right, keep the template's scale. 0.14.2 compares DRAWN sizes:
a drawn TGT row's size is its number times its scale relative to its MFD screen (`GameLook.ScreenScale`), the template's
laid-out and stored numbers carry our slot's scale, and every source is converted onto the copy's scale
(`Core.RowTextSize.AtScale`) before the pick and the row-height cap. The panel dump's "Row texts" part now lists the
scales (TGT drawn, our slots, our copies) and the sizes before conversion. Seb's test: "text size is much better"; the right-edge clipping that showed again is
phase 20.

**Open, for Gerry (Seb, 2026-12-21, after testing 0.12.0):** "text size issue inside PNG and TGT tab persists". The row
text in the mod's own tabs (PNG, WP, WING) is still too big next to the game's TGT rows. Seb clarified: the game's TGT
tab itself is unchanged and works, so only our rows' copies are sized wrong. Gerry fixes this himself; the panel dump's "Row texts" part and
`RowLine` / `RowColumns` are the places to start (phases 13 and 15 above).

## Decisions

| # | Topic | Decision |
|---|---|---|
| 1 | Name | NO-Pings (Gerry, 2026-12-19) |
| 2 | GCR code | Own code; GCR only as a reference (Gerry) |
| 3 | Vanilla servers | Player pings go over Steam on every server, from the start (Gerry) |
| 4 | Wingman | Friends: mutual, several, kept across rounds, independent of the server; the colour scheme is decision 39 (Gerry) |
| 5 | Web map | Pings, waypoints and friend links in the faction views and the global map (Gerry) |
| 6a | Commander markers | Mission targets, objectives, accepted requests; no free marker tool; each type switchable on the client (Gerry) |
| 6b | Player pings to the commander: early tick, `/ffe pinged` | Seb 2026-12-20: neither. Player pings are for players talking to players only; the commander never sees them or is told about them, it only gives pings to players. (Reverses the 2026-12-19 wish that Claude sees player pings and the ping chat lines live in NO-Commander 0.20.0; to be removed there once Gerry confirms.) |
| 7 | Pings in the round log and AARs | Seb 2026-12-20: no |
| 8 | Bindings | `Alt+Select` = ping, `Alt+Cancel` = unping last, `Alt+Cancel:hold` = clear all; game action, key or mouse button, all customizable (Gerry); several per action since decision 14 |
| 9 | Ping lifetimes and cap | Assumed defaults: ground 90 s, target 300 s, 5 per player; adjustable on the PNG tab's settings page (decision 16). Settled by Seb in phase 7: one lifetime of 30 s, 5 per player (decisions 60, 61) |
| 10 | Own pings with player pings off | Assumed: own pings still show. Open, Gerry and Seb confirm |
| 11 | Designated target destroyed | Assumed: the designation goes on every client. Open, Gerry and Seb confirm |
| 12 | Relay-only for player pings | Open: Steam's default (direct only between Steam friends, as far as known); forcing relays needs a global Steam setting that also affects the game's server link |
| 13 | Sounds | Ping, unping last and clear all play the game's own target select, deselect and deselect-all sounds; switch `Sound.PingSounds` (Gerry, 2026-12-20) |
| 14 | Controls | Not map-only: Alt+Select also pings in the cockpit (the game's target-select pick, else the ground point in view); Alt+left click pings on the map; left/right mouse bindings act on the map only (Gerry, 2026-12-20) |
| 15 | Where the keys are set | In the game's own controls settings, category NO-Pings: a "Ping modifier" action (default Left/Right Alt) with the game's Select and Cancel, plus optional direct "Ping", "Unping last", "Clear all pings"; not on the PNG tab (Gerry, 2026-12-20) |
| 16 | PNG tab | Two pages: "Pings" (default; the active pings, centre the map, remove own) and "Settings" (what shows, lifetimes, pings per player, sounds) (Gerry, 2026-12-20) |
| 17 | Lifetime | One lifetime per kind for every ping on a client, own ones included; a change applies to the pings already there (Gerry, 2026-12-20) |
| 18 | Modifier defaults | Left Alt and Right Alt, as before, added once at run time; removing them on purpose sticks, "Restore defaults" brings them back; the other three keys stay unbound (Gerry, 2026-12-20) |
| 19 | Tab positions | Since 0.8.0 (decision 76): PNG on the left 4, WING on the left 5, WP on the right 4. Before: PNG and WP took the lowest free side-panel button (`{5, 4, 3}`, phase 6; Seb 2026-12-20), so WP sits bottom right as in Seb's first spec; 0.2.4-0.4.4 put WP on the 4th right button under MIS (Gerry, 2026-12-20) |
| 20 | Placing waypoints | Modifier + right click, on the map only; the game's right-click move order is skipped while the modifier is held (Gerry, 2026-12-20) |
| 21 | Click actions | Every click action can be rebound in the game's controls: "Map ping (click)" (default left mouse button) and "Place waypoint (click)" (default right mouse button), acting only with the modifier on the map; the config texts stay as a fallback (Gerry, 2026-12-20) |
| 22 | Deleting waypoints | In the WP tab, on own rows; Unping last and Clear my pings leave waypoints alone (Gerry, 2026-12-20) |
| 23 | Height group | GRD, 10k, 20k, 30k, 40k, 50k ft, 30k default (9,144 m above sea level); under metric units GRD, 3k, 6k, 9k, 12k, 15k m; GRD is the ground at the spot; stored and sent in metres (Gerry, 2026-12-20; metric steps and MSL: assumption) |
| 24 | Wingman list | The share selection, like the target tab's: checked wingmen get your waypoints, and your pings while "Team" is off; "Team" is on by default (assumption); waypoints never go to the whole team (Gerry, 2026-12-20) |
| 25 | Disconnect and rejoin | A wingman who leaves drops out of the list and comes back with his check box as it was (kept per Steam ID in `Wingmen.List`) (Gerry, 2026-12-20) |
| 26 | Measuring line | Deferred, low priority (Gerry, 2026-12-20) |
| 27 | Waypoint names | WP1, WP2 ... per owner in placement order; a new one gets the highest number plus one, so numbering starts again at WP1 once all are deleted (Gerry asked for simple; this is the choice) |
| 28 | Route | One current waypoint per route, the only one on the HUD; the map shows all. Reached within 2 nm horizontally since 0.6.0 (1.5 km before; decision 62; per waypoint since 0.7.0, decision 71), height ignored ("Reached within" on the WP tab), the next becomes current; done ones stay, grey in the list, dimmed on the map; deleting the current one or clicking another moves the current; for a wingman's route the own aircraft decides (Gerry, 2026-12-20) |
| 29 | Units | All distances and heights in the player's unit setting with the game's own readings (`UnitConverter.DistanceReading`, `AltitudeReading`); one unit instead of "km / nm"; HUD label "WP1 - 2.1nm" (Gerry, 2026-12-20) |
| 30 | Vanilla reuse | Map marker, route line and HUD markers are the game's own (copies and its objective markers), client-side only; the mission's objectives and the server are not touched (Gerry and Seb, 2026-12-20; see "Phases 2 and 3 as built") |
| 31 | Stale contacts (superseded by 51) | An unobserved enemy fades from the game's hostile red through orange to a warm yellow `#FFD23F` (not the designation's `#FFEE2F`), from the moment it stops being observed, over 1 min by default (15 s to 5 min on the PNG settings page, "Fade unseen enemies", on by default); seen again, it is red at once; selected icons keep the game's colour; only units that can move fade (decision 38). Replaces the faction colours of 0.3.0, whose Primeva `#FFB800` read like the ping yellow; a player sees only red enemies and blue friends (Gerry, 2026-12-20, 0.3.4) |
| 32 | Follow waypoint | Modifier + Select on the own aircraft switches it on and off; it moves with the aircraft and goes to the selected wingmen; it is not part of the route and never completes (assumption). Retired in 0.7.0 (decision 75) |
| 33 | Requests | Only between teammates who run the mod; they expire after 2 minutes; notices in the game's own message line (`GameplayUI.GameMessage`) and on the WP tab (assumption for the timeout) |
| 34 | Pings at the screen edge | The game's own off-screen target arrow (`CombatHUD.targetArrow`: sprite, size, pivot, text at its tail), placed by the game's `HUDFunctions.PinToScreenEdge`; the mod's colours stay; the mod's chevron only as a fallback (Gerry, 2026-12-20, 0.3.1) |
| 35 | Clear button on the Route page | With own done waypoints one click removes them ("Clear done (2)", the deselect sound); without done ones it removes all own waypoints after a second click within 3 s ("Clear all (3)", then "Click again to clear all", the deselect-all sound); without own waypoints it is greyed and does nothing. Only own waypoints; the follow waypoint and the wingmen's stay; each removal goes out as a single delete does (Gerry, 2026-12-20, 0.3.2; keeping the follow waypoint is the choice made here) |
| 36 | Cockpit labels | Modelled on the game's objective label (`ObjectiveOverlay.objectiveInfo`, "Capture Airstrip 9.1nm"): its font (Brass Mono Regular), `fontStyle` (Normal: it is not bold) and `fontWeight`, its size (`PlayerSettings.overlayTextSize` in the HUD layer's scale, read live), one line ("You 7.3nm") centred under the icon, full brightness in the player's colour. Its material ("Thicker Additive", shader "Distance Field Additive") only adds light and vanished over bright ground, so since 0.3.8 the label is drawn with an alpha-blended distance-field material (the font's own, else the game's on that shader), the preset's face dilate, a black outline and a soft dark underlay; 0.3.9 recomputes TMP's shader ratios on the copy (`UpdateShaderRatios`, ratios on), since the additive preset's ratios made the glyphs dark with a coloured rim, and logs the final material. 0.3.10: Brass Mono is thin, so a full face (dilate 0.3, the preset's `_WeightNormal`/`_WeightBold`), a fine black outline (0.09) and a soft dark shadow (black 0.5, dilate 0.3, softness 0.6, small offset) instead of a thick outline; the log adds the weights, gradient scale, padding, point size and an estimate of the stroke in pixels. Without the objective label: the target text or the climb-rate readout, shown bold (Gerry, 2026-12-20, 0.3.3, 0.3.6, 0.3.8) |
| 37 | Route lines | A "Route lines" switch on the WP tab's Route page, on by default; off hides the lines between waypoints on the map, the markers stay (Seb, 2026-12-20, 0.3.4) |
| 38 | Which contacts fade | Only units that can move: aircraft (helicopters on the ground too), ground vehicles, ships, missiles, dismounted pilots, containers. Buildings (depots, airbase structures), scenery and observers keep the game's red, and so do ground vehicles whose prefab has the game's own `GroundVehicle.mobile = false` (emplacements the game never drives). By the game's `Unit` subclasses and that flag; a unit class the mod does not know fades (Gerry, 2026-12-20, 0.3.5) |
| 39 | Player colours | Every friendly ping and waypoint takes its player's colour everywhere (map, minimap, cockpit labels, off-screen arrow, the HUD's objective markers for waypoints, the PNG list); the kind is the shape: ring ground, diamond target, the game's waypoint marker for waypoints. Replaces the colours by kind (ground blue, target yellow) and the random wingman hue. A palette of eight: white, cyan `#40FFFF`, magenta `#FF40FF`, spring green `#40FF9F`, violet `#A98BFF`, pink `#FF8FD0`, lime `#A0FF50`, lavender `#E6C8FF`; checked in CIE Lab to keep at least ΔE 30 from the hostile red, the friendly blue, both yellows, the HUD green and the neutral grey, 50 from the stale fade, 30 from each other, L* 60 or more. Default from the Steam ID (same on every client); a click on the swatch on the WP tab's Wingmen page picks the next one, kept per Steam ID (`Colours.Players`, local to the viewer); the page lists you, the wingmen and the other teammates with NO-Pings (with an ASK button for a request); old wingman colours carry over if they are palette colours (Gerry, 2026-12-20, 0.3.6) |
| 40 | Minimap | Pings, waypoints and route lines also show on the cockpit minimap: in the same icon layer, upright on the heading-up map, scaled like the game's icons (pings relative to the maximized size, measured once the map was open, 0.6 until then; waypoints by the game's own geometry), without labels (Gerry, 2026-12-20, 0.3.6) |
| 41 | Wingman info | Each online wingman's map info shows all the time on the open map: a copy of the game's own hover tooltip (`MapToolTip`) per wingman, shown with its `ShowTooltip`, so it follows the MAP tab's mode (None, Info: speed, altitude, heading and the line to the locked target; Ammo: weapons; Order) and keeps itself current through `DynamicMap.onMapChanged`. Aircraft only: their tooltip sends nothing to the server (a ground unit's order mode would ask the server). Hidden while the game's hover shows the same aircraft, and on the minimap. Switch on the game's MAP tab, since 0.3.11 its own row "WINGMEN: INFO" below TOOLTIP (a copy of the TOOLTIP row, one button live, the others as invisible placeholders so the button keeps its size; 0.3.7 squeezed it into the MARKERS row); on the WP tab's Wingmen page only if that fails; on by default (Seb, 2026-12-20, 0.3.7) |
| 42 | Direct waypoint key | A "Place waypoint" action in the controls' NO-Pings section, unbound, without modifier: on the map at the cursor, in the cockpit at the cockpit ping's point (an enemy at his known position), at the WP tab's height; for HOTAS and extra mouse buttons (Seb, 2026-12-20, 0.3.7) |
| 43 | Map ping labels | On the maximized map a ping's label is a copy of the waypoint labels' text (the objective marker's `objName`) at their size on screen, in the owner's colour with a dark outline; the lifetime fade dims the ring and dot only (0.3.0-0.3.7 faded the whole marker, so "You" read dark grey) (Gerry, 2026-12-20, 0.3.8) |
| 44 | When the cockpit overlay shows | Only in the cockpit view while flying: `CameraStateManager.cameraMode` cockpit (the game's own test for its minimap and HUD), the own aircraft alive and shown by the combat HUD, flight controls on; not in the aircraft selection, pause and other menus, external or spectator views (Gerry, 2026-12-20, 0.3.9) |
| 45 | Server path | One Mirage string message registered without the weaver; the server says hello first (0, 2, 5, 15, 45 s), a client sends only after it; vanilla clients only log the hello (Gerry, 2026-12-20, 0.4.0) |
| 46 | What clients send the server | Copies of their own pings, waypoints (with the follow waypoint until 0.7.0; since then their radius lines, decision 72), wingman list, Team switch and route state; the server checks the sender against the connection's player and takes his team from the game; per-connection rate limit (0.4.0) |
| 47 | Server pings on clients | Under the toggle of their source, in the HUD's objective green `#00FF00`, labelled; full resync after the hello's answer, a side change or a new mission (0.4.0; colour: assumption) |
| 48 | Relay and dedup | The server relays team pings of team-sharing players to the team's NO-Pings clients; one ping per (sender, id), removals remembered 60 s (0.4.0) |
| 49 | Dedicated server | NO-Pings loads in any process; headless, only the server half runs (0.4.0) |
| 50 | Seb's open points | No early tick for player pings, no "/ffe pinged", no pings in round logs or AARs until Seb decides (Gerry, 2026-12-20) |
| 51 | Outdated contacts, as the game says | A contact is marked only when the game itself calls its position inaccurate: not observed and its last known position more than 20 m from the unit (`FactionHQ.IsTargetPositionAccurate(unit, 20)`, the test behind the HUD's outdated markers and the map tooltip's speed/heading), never by time since it was spotted (Seb's bug 4). It then takes one light red between grey and red, no fade (Gerry: "ein Rot zwischen Grau und Rot, light, nicht faden"; Seb's bug 3: the yellow looked like a selected contact); the duration setting is gone (2026-12-20; 0.4.4) |
| 52 | Cockpit ping snap | A cockpit ping marks a unit only within 2 % of the screen height of the aim point (29 px at 1440p, at least 12 px), not the game's Target Select radius of 100 px; farther away it marks the ground (Seb's bug 2, 2026-12-20; 0.4.4) |
| 53 | Scrolling lists | The PNG ping list and the WP tab's route and wingman lists scroll (mouse wheel, a thin bar on the right) instead of cutting off with "+n more"; a new current waypoint scrolls into view (Gerry and Seb's bug 1, 2026-12-20; 0.4.4); 0.5.1: the bar is a copy of the game's own from the TGT list (the mod's thin bar only as a fallback), and dragging it scrolls the list (it was not hooked up: `ScrollRect.verticalScrollbar` connects only while `vertical` is on) |
| 54 | Team pings off by default | "Pings to the whole team" is off by default; a config from before 0.5.0 is set to off once (`Wingmen.TeamDefault` = 2); the PNG page says where pings go (Seb, 2026-12-20, 0.5.0) |
| 55 | Wingman info by the game's tooltip mode | No switch of the mod's: HIDE nothing extra, INFO and AMMO the game's tooltip all the time, ORDERS the name only (the copy never runs the game's Refresh, so it never asks the server) (Seb, 2026-12-20, 0.5.0) |
| 56 | Wingman colour | Since 0.9.0 the "NO-Pings Map Icon Wingman" colour (decision 91). `#00FFFF` for every wingman on the server, ticked or not, on the map, the legacy HUD and the physical HUD; selected icons keep the game's colour; `Display.WingmanColour` until phase 5 (Gerry, 2026-12-20, 0.5.0) |
| 57 | Wingman colour and palette cyan | Both stay: the wingman colour `#00FFFF` and player palette colour 2 `#40FFFF`, despite their closeness; no palette change (Gerry, 2026-12-20) |
| 58 | Wingman names on the HUD | A switch on the WP tab's Wingmen page (on WING since 0.8.0), off by default: names under the wingmen's aircraft in the cockpit view while in view (Seb, 2026-12-20, 0.5.0) |
| 59 | "?" rows in the TGT tab | A hostile row showing "?" (the game's 100 m test) takes the outdated colour on name and text; the game's colours come back with a grid (Seb, 2026-12-20, 0.5.0) |
| 60 | One ping lifetime | `Pings.Lifetime` (15, 30, 60, 300 s; 30 s) for ground pings and target designations; `GroundLifetime` and `TargetLifetime` go. Migration: both still at the old defaults (90/300 s) gives 30 s, else the value the player changed (the ground ping's first), snapped (Seb, 2026-12-20; 0.6.0) |
| 61 | Pings per player | 1, 3, 5, 10, default 5; other values snap to the nearest at every start, on a tie to the smaller (Seb, 2026-12-20; 0.6.0) |
| 62 | Arrival radius | Superseded by decision 87 (0.8.0: 1, 3, 5, 8 nm, default 3 nm). Was 0.5, 1, 2, 3 nm (926, 1852, 3704, 5556 m), default 2 nm; labels in km with one decimal under metric units; the old default 1.5 km becomes 2 nm, other values snap (Seb, 2026-12-20; 0.6.0) |
| 63 | Server lifetimes | Seb, 2026-12-21: aligned with the players' default. The server's `PingLimits` defaults are the one 30 s lifetime (`PanelChoices.DefaultLifetime`) for its copies and the remaining time it reports to NO-Commander's web map (was 90 s ground, 300 s target); a client with another lifetime still shows its pings for its own time (0.6.1) |
| 64 | Deleting waypoints | Since 0.8.0 unticking a row deletes (decision 82) and DELETE is NEXT (decision 83). Before: no delete per row; DELETE in the clear button's style removed the current waypoint, own ones only (grey otherwise). Clear: red, the armed "clear all" in the warning yellow (`ColorTheme.Warning`, the RESET FILTER colour), grey without own waypoints (Seb, 2026-12-20; 0.6.0) |
| 65 | Current waypoint | The TGT list highlights no row; the current waypoint gets a faint green tint, a bold name and its icon in `MapIconFriendlySelected` (0.6.0) |
| 66 | Button template | The TGT tab's LASER button rather than `HUDOptions.buttonPrefab`: `SetTextIcon` swaps that prefab's image for a unit icon, so the stored prefab may be an icon layout; the HUD buttons and both prefabs are fallbacks (0.6.0) |
| 67 | Panel dump | `Debug.PanelDump` on by default while the look is tuned (once per game start, a text file); off before a public release (0.6.0) |
| 68 | Theme appliers on copies | Kept, the MfdTabs frame's too, so the panels follow every theme; the state colours come back on the next tick after a theme change (0.6.0) |
| 69 | Selecting a waypoint | A row click selects (and centres the map), a second click clears; deleting or clearing it, leaving the WP tab and placing a waypoint clear it too; selected and current are separate and can both apply (Seb, 2026-12-21; 0.7.0) |
| 70 | Editing a waypoint | HEIGHT and REACHED WITHIN show and change the selected waypoint, else the values for new waypoints; only own waypoints change, a wingman's shows read only and greyed; a new height is the waypoint again with the same id (replaced everywhere); SET CURRENT makes the selected one current (a wingman's too, routes are local); DELETE removed the selected own one, else the current own one, and nothing for a selected wingman's (Seb, 2026-12-21; 0.7.0; DELETE became NEXT in 0.8.0, decision 83) |
| 71 | Radius per waypoint | Each waypoint keeps its arrival radius (set from "radius for new waypoints" at placing); auto-complete reads the current waypoint's own; one without completes at the receiver's radius for new waypoints (Seb, 2026-12-21; 0.7.0) |
| 72 | Radius line | `NOP1\|D\|sender\|id\|metres` (whole metres 200-20000), after the waypoint line, to the same receivers and the server; `R` was taken (remove). 0.4-0.6 receivers drop it as an unknown type with a debug line and nothing else (checked in the 0.4.0 and 0.6.1 sources); the server keeps it with the copy and does not relay it (0.7.0) |
| 73 | Edits keep their place | The book keeps a replacement with the same creation time (within 0.5 s) where it was, so an edited waypoint is not the newest for the cap; a newer copy of an id moves to the end (0.7.0) |
| 74 | Selected row look | The buttons' outline sprite around the row in the theme green (a brighter row without the sprite); the current row keeps its tint, bold name and selected-colour icon (0.7.0) |
| 75 | Follow me retired | A ping on the own aircraft is a ground ping at its position, on the map and in the cockpit; no follow rows, HUD markers, tracking or messages; `L` lines are decoded and dropped (clients and server), never sent; PingApi v1 `WaypointInfo.Follow` stays, always false (Seb, 2026-12-21; 0.7.0) |
| 76 | One tab per page | Left: faction, MAP, HUD, empty, PNG (4), WING (5); right: faction, TGT, MIS, empty, WP (4), empty (5, a later DIST tool). Each tab takes its button or the next free one (`PanelButtons.Plan`); the page bars are gone (Seb, 2026-12-21; 0.8.0) |
| 77 | WING tab | "GROUP MANAGEMENT AND SETTINGS" (auto-sized to 80 % at least, else "GROUP AND SETTINGS"): WHOLE TEAM, WINGMAN NAMES, the players with REMOVE and ASK, the requests, then all former PNG settings (Seb, 2026-12-21; 0.8.0) |
| 78 | Unit pings | Any unit gives a unit ping, friendly ones and players included; no wingman request by ping (ASK on WING; requests from older clients still arrive). The wire is unchanged (`T` with the unit id); each viewer decides friend or foe by the unit's side; an unknown unit keeps the diamond (Seb, 2026-12-21; 0.8.0) |
| 79 | Ping labels | Name (ground) or the unit's code (`UnitDefinition.code`, else its name) above, the range below, on the HUD and the map; the label in the sender's colour (`PingStyle.LabelInSenderColour`, to check on screenshots); unit pings show the unit's own icon half again as big with a thick frame (Seb, 2026-12-21; 0.8.0) |
| 80 | Frame colours | The defaults of the "NO-Pings Enemy/Friendly Unit Ping" colours since 0.9.0. Enemy `#FF7A00`, friendly `#2F5BFF`: at least ΔE 30 (CIE Lab) from the hostile reds, the selected and designation yellows, the outdated red, the map's friendly blue, the wingman cyan, the HUD green, Primeva's orange and the palette; only Boscali's spectator violet is nearer to the blue (25). Future phase 5 colour slots (0.8.0) |
| 81 | PNG list | Like the TGT tab: the title, a green box with CLEAR PINGS and the hint, the list box filling the rest; rows with the checkmark: unticking an own ping removes it for everyone, someone else's hides it here until it expires, ticking shows it (Seb, 2026-12-21; 0.8.0) |
| 82 | WP checkmark | Unticking deletes an own waypoint for everyone and hides a wingman's here only (ticking shows it); the shown/hidden box for own waypoints is gone (Seb, 2026-12-21; 0.8.0) |
| 83 | NEXT | Replaces DELETE: the current waypoint done, the next open one in order current; greyed without a current one or at the last; on a selected wingman's waypoint it steps my view of his route (Seb, 2026-12-21; 0.8.0) |
| 84 | WP layout | One green box under the title with the values caption, HEIGHT, REACHED WITHIN, SET CURRENT, NEXT, CLEAR and ROUTE LINES, the hint under it, the list box filling the rest; the PNG tab the same way (Seb, 2026-12-21; 0.8.0) |
| 85 | List margins | Rows inside a copied list box keep a measured margin: the box's widest sliced outline less the viewport's inset plus 4 px, on the right also the scrollbar where it lies over the viewport; never less than the game's padding; logged ("Panels: lists") and in the panel dump (Seb's clipping, 2026-12-21; 0.8.0) |
| 86 | Waypoint heights | Every row in one style: the preset label, else thousands with one decimal ("3k m", "9.1k m", "10k ft"), tens below a thousand (Seb, 2026-12-21; 0.8.0) |
| 87 | Reached within | 1, 3, 5, 8 nm (1852, 5556, 9260, 14816 m), default 3 nm, km labels with one decimal under metric units; a config at an old default (1.5 km, 2 nm) gets 3 nm, other values snap to the nearest, on a tie the smaller (ConfigVersion 6) (Seb, 2026-12-21; 0.8.0) |
| 88 | Colour slots | 15 slots in a NO-PINGS section at the bottom of Settings > Accessibility: Player 1-8 (the palette), Map Icon Wingman, Map Icon Outdated, Enemy and Friendly Unit Ping, Commander Mission Target, Accepted Request, Objective; names "NO-Pings …", tooltips "Color of …" in the game's style; shown in basic and advanced mode; defaults today's colours, the commander's `#00FF00` (Seb, 2026-12-20/21; 0.9.0) |
| 89 | Colour files | `NOPINGS.json` in the theme's folder (`persistentDataPath/themes/<theme name>/`, as the game's files); Rename and Delete move or remove it with the folder; New carries the colours of the theme copied from; built-in themes cannot be saved, as in the game, and give the defaults (0.9.0) |
| 90 | Stored colours | Only values that differ from the default are stored; Map Icon Outdated follows the theme's Map Icon Hostile (mixed half with light grey) until set; broken or unknown entries fall back (0.9.0) |
| 91 | Old wingman colour | `Display.WingmanColour` goes; a colour set there moves once to `BepInEx/config/NO-Pings-colours.json`, the wingman default under every theme without its own (0.9.0) |
| 92 | Commander colours | The client paints the commander's markers with the slot of their kind; the server keeps sending its colour hint (`ServerViews.ServerColour`, PingApi) (Seb, 2026-12-20; 0.9.0) |
| 93 | Applying colours | On Save, as the game's own colours (no live preview); one place hands the colours out, markers rebuild, map icons and HUD markers repaint (0.9.0) |
| 94 | Colour menu dump | `BepInEx/NO-Pings-colours.txt`, the first time the menu builds its rows in a game start, behind `Debug.PanelDump` (0.9.0) |
| 95 | Legacy HUD lock look | A pinged, known unit's marker in `SelectMarker`'s look without selecting it: the friendly lock sprite or the hostile's own icon (`targetUnitSpriteOld` while outdated), full size, the marker's own colour (the side's or the wingman colour); given back by the game's own `UpdateVisibility`/`UpdateColor` (Seb, 2026-12-21; 0.10.0) |
| 96 | Physical HUD lock look | The selected branch's sprite, size and flags on the pinged unit's `MarkerInput` (setting `isSelected` alone only stops flashing), in the HUD side colour (0.10.0) |
| 97 | HUD ping label | Like `CombatHUD.targetInfo` (player name, code, three line breaks, range), centred on the marker, in the HUD side colour by default (`PingLock.HudLabelInSenderColour`); off screen one line at the arrow (Seb: keep red/blue; 0.10.0) |
| 98 | HUD sizes | The game's rules: on the legacy HUD text `hmdTextSize` and icons `hmdIconSize`, on the physical HUD `hudTextSize` and `unitIconScaling` (the IL shows the HMD settings drive the legacy canvas HUD; the brief had them the other way round); `overlayTextSize` no longer used (0.10.0) |
| 99 | Lock wins | A unit the player has locked or selected gets nothing from NO-Pings on either HUD; the ping look returns when the lock ends while the ping lives (Seb, 2026-12-21; 0.10.0) |
| 100 | Frames | No frame on the HUD or in the PNG rows (it drew a black box); the map keeps it; the slots' tooltips say "on the map" (Seb, 2026-12-21; 0.10.0) |
| 101 | TGT-exact layout | PNG, WP and WING place title, top box and list box at the TGT tab's places, measured live from its screen (insets, title height, gaps, the filter box's height and outline, the clear button's size and inset, the background), with no layout spacing of their own; logged and in the panel dump; without the TGT screen the old layout (Seb, 2026-12-21; 0.10.0) |
| 102 | Clear buttons | CLEAR / PINGS and CLEAR / WAYPOINTS two-line at the TGT clear button's size and place; the WP clear button's changing labels break at the middle space (Seb, 2026-12-21; 0.10.0) |
| 103 | PNG text | Only "Pings: whole team" / "Pings: wingmen (2)" / "Pings: wingmen (none yet)" beside CLEAR PINGS, and "No active pings." in the list; the other grey lines are gone (Seb, 2026-12-21; 0.10.0) |
| 104 | Map pick | The ping pick takes the nearest active unit icon with an image and a living unit within 100 px, without the game's raycast condition, so a selected (locked) icon and the highlighted own aircraft count (`MapPickRules`; Seb's bug, 0.10.0) |
| 105 | PNG row info | Main label: the unit's code, none for a ground ping or an unknown unit; at the end "sender \| grid \| range \| time", "You" for one's own; the grid is the game's `GridLabels.GetGridPosition` for the ping's map position, no "?" (Seb, 2026-12-21; 0.10.1) |
| 106 | Row columns | Laid out from the row's right edge inward with fixed widths per list (the longest sample of the unit system, digits made the widest, or a longer value shown); the sender at most 40 % and cut first, then the main label; the scrollbar taken off while it shows; the same for WP and WING rows (`RowColumns`, `RowLine`; Seb, 2026-12-21; 0.10.1) |
| 107 | Titles | A copy of the TGT title's text settings and rect, never shrunk (with auto-sizing on in the TGT title, not above its shown size); WING's short title when the long one does not fit at that size (Seb, 2026-12-21; 0.10.1) |
| 108 | Top boxes | Hug their content with the TGT filter box's inner inset, no least height; the list below takes the rest (Seb, 2026-12-21; 0.10.1) |
| 109 | HUD colour order | One colour per HUD marker: missile warning (game) > lock (game green) > ping (with its fresh flash) > wingman > outdated > side; the game's alpha kept; outdated contacts on both HUDs in the map's outdated colour (`HudColours`; Seb, 2026-12-21; 0.11.0) |
| 110 | Ping look | A ping recolours the unit's own icon at the lock's size; no sprite swap, never the friendly lock's X, no frame on the HUD; enemy orange `#FF7A00`, friendly teal `#00AE9A` on the HUD, the map (frame, labels) and the PNG list (Seb, 2026-12-21; 0.11.0) |
| 111 | Teal | `#00AE9A`, CIEDE2000 at least 20 from the cyans and greens, 36 from the map's friendly blue; the "Friendly unit ping" default; an old file with `#2F5BFF` moves to it (colour file version 2) (Seb, 2026-12-21; 0.11.0) |
| 112 | Fresh-ping flash (superseded by 127) | Twice in 0.25 s steps between the unit's normal colour and the ping colour, then steady; every ping, one's own too; HUD and map; from first sight here, none for a ping first seen older than 2 s; never the warning colour (`PingFlash`, `FlashClock`; Seb, 2026-12-21; 0.11.0) |
| 113 | HUD labels | Copies of the game's lock text on its HUD (legacy `CombatHUD.targetInfo`, physical `PhysicalHMDCenter.targetInfo`), size and font from it every frame, text as `ShowTargetInfo` writes it; ground pings, edge arrows and overlay waypoints the same (`HudLabels`; Seb, 2026-12-21; 0.11.0) |
| 114 | No stacked labels | Within 4 x 5 label sizes of a shown label only the newest ping's label shows, HUD and map; the markers keep their colour (`LabelSpread`; Seb, 2026-12-21; 0.11.0) |
| 115 | Row text size | The TGT rows' shown size: a drawn TGT row's (largest), else the template laid out once at the row's size with a sample, else the stored one; capped to the row height; column widths at that size (Seb, 2026-12-21; 0.11.1) |
| 116 | PNG cut order | The unit code is never cut; the sender gives way to "…", then to nothing; the right group ends at the TGT row's own right inset (Seb, 2026-12-21; 0.11.1) |
| 117 | Box insets | The TGT filter box's inner insets: top to its topmost control, bottom from its lowest; PNG, WP and WING take them (Seb, 2026-12-21; 0.11.1) |
| 118 | Neon ping colours | Enemy `#FFA726`, friendly `#00F5C4`; colour file version 3 moves untouched `#FF7A00` / `#00AE9A`; the teal's closeness to the cyans accepted (Seb, 2026-12-21; 0.11.1) |
| 119 | "?" icon | An unlocked, full-size outdated enemy air contact on both HUDs shows `GameAssets.targetUnitSpriteOld` in its order colour; locked, minimized, ground and sea unchanged; the map unchanged (Seb, 2026-12-21; 0.11.1) |
| 120 | Game distances | Every range `DistanceReading(FastMath.Distance(own aircraft, P))`, P the known position, a waypoint at its height, a ground ping on the ground; none without an own aircraft; the reach test stays horizontal (Seb, 2026-12-21; 0.11.1) |
| 121 | Map ping colours (the map icon part superseded by 129) | The map takes the HUD's ping colours, flash and order; the unit's own map icon too (`GetColor` postfix: selected > ping > wingman > outdated > side) (Seb, 2026-12-21; 0.12.0) |
| 122 | Ping box | A copy of the game's lock box (`DynamicMap.targetMarker`) in `infoLayer`, placed and scaled like `TargetMarker.Update` (1 maximized, 0.5 minimap, over the map image's scale); the square `targetUnitSprite` for both sides, never the friendly X; replaces the frame (Seb, 2026-12-21; 0.12.0) |
| 123 | Box texts | The copy's `infoName` (the code) and `infoRange` ("RNG " + the game's 3D range); no player, SPD, ALT, HDG; only with "show target info" on the maximized map (Seb, 2026-12-21; 0.12.0) |
| 124 | Lock wins on the map | While the unit has the game's lock box our box and texts hide (Seb, 2026-12-21; 0.12.0) |
| 125 | Map masking | A ping's mark within 80 units of a newer ping's mark or any game lock box is masked: half strength, the name dimmed, no RNG (a ground ping: no range); replaces the map's 2e rule; the HUD keeps it (Seb, 2026-12-21; 0.12.0) |
| 126 | Outdated pings without a range (the PNG "-" superseded by 138) | The viewer side's `IsTargetPositionAccurate(unit, 20)` at every label update: map "RNG -", HUD no range (the lines in place), PNG "-"; back once accurate (Seb, 2026-12-21; 0.13.0) |
| 127 | No flash | The fresh-ping flash is removed; the ping colour from the first frame; supersedes 112 (Seb, 2026-12-21; 0.13.0) |
| 128 | Top line (the "none while locked" part superseded by 133) | "TGT" over an enemy unit ping's code, "PNG" over a friendly's, none on ground pings; the game's lock text layout kept on the HUD (a balancing line below), a copy of `infoName` one line up on the map; masked and dimmed with the code; none while locked (Seb, 2026-12-21; 0.13.0) |
| 129 | Box-only map pings | The unit's map icon keeps the game's colours (selected > wingman > outdated > side); only the ping box and its texts take the ping colour (Seb, 2026-12-21; 0.13.0) |
| 130 | Settings moved | WHOLE TEAM, PING SOUNDS, Lifetime, Per player in the PNG top box; MARK OUTDATED in WING's top box; WING's three grey lines and WP's hint gone; the keys hint last in WING's settings box; ROUTE LINES under "Reached within" (Seb, 2026-12-21; 0.13.0) |
| 131 | Full-name buttons | WING: HIGHLIGHT OUTDATED CONTACTS, WINGMAN NAMES ON HUD; PNG: PING ENTIRE TEAM, PING SOUNDS; one per row across the box, no caption column (Seb, 2026-12-21; 0.14.0) |
| 132 | PNG box order | The two buttons, Lifetime, Per player, then CLEAR PINGS with its line at the bottom (Seb, 2026-12-21; 0.14.0) |
| 133 | Top line while locked | A try: the TGT / PNG line stays on a locked ping, alone above the game's lock text on the HUD and above the game's lock box name on the map (hidden with its texts, half strength while masked); everything else is the lock's (Seb, 2026-12-21; 0.14.0) |
| 134 | Waypoints 1 to 10 | At most 10 own waypoints; the first free number searching from the last placed one (WP5 unticked: the next is WP5); all taken: the oldest goes and its number is reused; none left: WP1; the server keeps 50 (Seb, 2026-12-21; 0.14.0) |
| 135 | Route by placement | The route (current, NEXT, SET CURRENT, reach, list, route lines) follows placement order; the number is only the label (Seb, 2026-12-21; 0.14.0) |
| 136 | NO-Commander scope | NO-Commander scope (Seb 2026-12-21): no waypoints; commander-to-player pings only; player pings stay between players; the integration is refined after the main UI. |
| 137 | Pinged units always visible | While a unit ping is shown, the unit's icon shows on both HUDs and the map despite the game's hiding (legacy `UpdateHidden` postfix, physical and map transpilers on the gear / landing-mode and pilot-icon tests); the game's rules again at once when it ends or is unticked; never our label without an icon (Seb, 2026-12-21; 0.14.1) |
| 138 | PNG "?" | A unit ping of another side whose position fails `IsTargetPositionAccurate(unit, 100)` (the TGT row's test) shows one "?" instead of grid and range; replaces 0.13.0's "-" (Seb, 2026-12-21; 0.14.1) |
| 139 | One map text style | Ground-ping and waypoint labels are copies of the lock box's `infoName` / `infoRange` (font, size, style, offsets), scaled like `TargetMarker.Update`; no outline of ours; the old labels without the prefab (Seb, 2026-12-21; 0.14.1) |
| 140 | Map waypoint labels | The title only ("WP1"), " (done)" kept for now; the HUD and the WP rows keep the height (Seb, 2026-12-21; 0.14.1) |
| 141 | Row right edge | The right group ends at the TGT row's inset counted from its distance text's right edge less that text's TMP right margin, and from the visible edge when the viewport cuts the row (`RowEdges.RightInset`; Seb's 0.14.2 test; 0.14.3) |
| 142 | Outdated PNG row | Exactly the TGT row: "?" in the grid's place (100 m, own side never), the range to the known position kept; supersedes the single "?" of phase 19 (Seb, 2026-12-21; 0.14.3) |
| 143 | Label after the icon | PNG and WP rows start their label right behind the icon (the row's checkbox-to-icon gap); the TGT row's lased / missile space is not used; WING unchanged (Seb, 2026-12-21; 0.14.3) |
| 144 | PNG order | sender \| timer \| grid \| range: our information first, grid and range last as in the TGT row (Seb, 2026-12-21; 0.14.3) |
| 145 | One ping per unit | A player's unit ping replaces any other active player ping on the same unit, the newest stays whatever the arrival order (`PingBook`, clients and server alike); server markers and ground pings are not merged (Seb, 2026-12-21; 0.14.4) |
| 146 | Re-ping | A press first takes the nearest unpinged unit within the game's 100 px (like the map lock); when all in range are pinged, it refreshes the nearest (own: same id, timer restarted, top of the list) or takes it over (Seb, 2026-12-21; 0.14.4) |
| 147 | Hold to clear | The Controls action "Unping last" also clears all own pings when held to the press delay; its short press acts on release, as the game's unlock key (Seb, 2026-12-21; 0.14.4) |
| 148 | Wingman map info | Only in our copies: the text in the wingman icon's colour, the player's name once (a second line the first holds goes), no range circles (`circle1`, `circle2`), the line to the locked target kept; the game's hover tooltip unchanged (Seb, 2026-12-21; 0.14.5) |
| 149 | Wingman name tags | "WINGMAN NAMES ON HUD" shows copies of the game's ally tag (`AllyInfo` / `PhysicalAllyInfo.hoveredAllyInfo`) for every wingman in view, all the time: the game's text, size and placement; hidden while locked, jammed, off screen and for the ally the game tags itself; the wingman colour (teal while pinged), the game's own hover tag on a wingman too (Seb, 2026-12-21; 0.14.5). 0.18.1: the name only, no aircraft type, on both (Seb) |
| 150 | Commander sources | Clients show only player pings and the commander's mission targets; objective and accepted-request markers never (the server half and PingApi v1 accept them unchanged); WING: PLAYER / COMMANDER (Seb, 2026-12-22; 0.15.0) |
| 151 | Commander on top | Commander marks rank above player marks in the map's 80-unit masking and the HUD's label spreading; within a rank the newest wins (Seb, 2026-12-22; 0.15.0) |
| 152 | One marker per unit | No player ping on a commander target (the pick counts it as taken, a press on it adds nothing, the book supersedes it); a commander target takes over a unit's player pings on every client (Seb, 2026-12-22; 0.15.0) |
| 153 | Commander look | Slot "Commander target" lemon `#F2FF00` (file version 4 moves the old `#00FF00`); unit targets as pings in lemon with "CMD PRIO TGT" (kept while locked); recon "RECON"; PNG sender "CMD Strike" / "CMD SEAD" / "CMD Hunt" / "CMD Recon", timer blank (Seb, 2026-12-22; 0.15.0) |
| 154 | Lock pings | A button on the PNG tab and an unbound key add all visible pinged enemy units to the current targets, the nearest on top; TGT filters respected, pings stay (Gerry, 2026-12-23; 0.16.0) |
| 155 | Permanent pings | Player pings have no timer: they stay until removed; 10 per player, fixed, the 11th drops the oldest; supersedes the lifetime and per-player choices (Seb, 2026-12-24; 0.17.0) |
| 156 | Waypoints on the map only | No waypoint from the cockpit view with any binding (Seb, 2026-12-24; 0.17.0) |
| 157 | Keys | Six rows; Set ground ping new; no key for Clear all pings (button, or hold Remove ping); P = Set ping and O = Set waypoint once, only when unbound and free; the map clicks fixed (Seb, 2026-12-24; 0.17.0) |
| 158 | One active waypoint | Across all routes; a row click selects it, a wingman's pauses the own route until it is finished; one DONE button (Seb, 2026-12-24; 0.17.0) |
| 159 | Values for new waypoints | HEIGHT and REACHED WITHIN change the active waypoint only; a new one copies the last placed (option B, a try; Seb, 2026-12-24; 0.17.0) |
| 160 | Server copies | The server half keeps player pings until removed and drops those on destroyed units itself (2026-12-24; 0.17.0) |
| 161 | Show switches | Gone: player and commander pings always show; supersedes the WING Show row (Seb, 2026-12-24; 0.17.1) |
| 162 | CLEAR PINGS | Removes the own pings, hides the other players' here (ticking shows them again); commander markers stay; the held keys do the same (Seb, 2026-12-24; 0.17.1) |
| 163 | Control hints | The empty lists name the keys the player has set, or that there are none; the PNG hint leaves out the map click (Seb, 2026-12-24; 0.17.1) |
| 164 | LOCK PINGS priority | Players' pings first, the commander's only while those give no target; supersedes "all visible pings" of phase 25 (Seb, 2026-12-25; 0.17.2). Since 0.18.3 a second press adds the commander's (169) |
| 165 | Player colours | Four, chosen by each player for himself and seen by everyone; green by default; only the number is synced, a recoloured row stays local; supersedes 39 and the Player 1-8 rows of 88 (Seb, 2026-12-26; 0.18.0) |
| 166 | Pinged units | Keep orange and teal, whatever the player's colour (Seb, 2026-12-26) |
| 167 | Wingman colour | Default `#00B400`, darker than the HUD green; supersedes the `#00FFFF` of 56 and 57 (Seb, 2026-12-26; 0.18.0). Reverted in 0.18.1: `#00FFFF` again (Seb) |
| 168 | Wingman info modes | INFO and AMMO without the target line; ORDERS the name, the target's code and the line, only for targets the side knows; supersedes that part of 55 (Seb, 2026-12-26; 0.18.0). 0.18.1: ORDERS without the target's code, only the name and the line (Seb) |
| 169 | Double lock | LOCK PINGS takes the players' pinged targets while one of them is not locked, else the commander's; decided by the target list, not by counting presses; supersedes the "second press adds nothing" of 164 (Gerry, 2026-12-30; 0.18.3) |
