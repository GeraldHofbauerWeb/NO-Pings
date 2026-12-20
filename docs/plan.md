# NO-Pings: plan

Status 2026-12-20: phase 1 is built (branch `feat/phase-1`, 0.2.0) and waits for the in-game test. Spec by Seb and
Gerry (Discord, 2026-12-19),
research against game 0.35 (build 7890779edb9c).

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
- **Waypoints:** only you and your wingmen see them, with the distance to the latest.
- **WP tab on the map:**
  - a waypoint list with select and deselect, like the target tab;
  - a button that cancels all your pings;
  - which key pings.
- **Measuring line:** click, draw, click; shows km and nm.
- **Stale contacts:** contacts that are no longer observed get the spectator (faction) colours on the map.
- **Bindings** (Gerry, 2026-12-19 and 2026-12-20), set in the game's own controls settings (Controls > Edit bindings >
  NO-Pings): a "Ping modifier" (default Left or Right Alt) held with the game's own actions, plus optional direct keys
  "Ping", "Unping last" and "Clear all pings" (unbound by default):
  - ping: modifier + `Select`, or modifier + left click on the map;
  - unping your last ping: modifier + `Cancel`, a short press;
  - clear all your pings: modifier + `Cancel`, held.

  The BepInEx config still holds the combinations (`Mod+Select, Mod+Mouse0`, `Mod+Cancel`, `Mod+Cancel:hold`, `Mod` being
  the modifier), for players who want fixed keys instead.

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
    lifetimes of ground pings and target designations, the pings per player, the sounds;
  - the friends list and friend requests;
  - each friend's colour: a default made from the Steam ID, adjustable.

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
  each player ping to the server, so the commander and the web map see them.
- **Friends** (wingmen) pair over Steam: mutual, several, kept as Steam IDs on each client, so they outlive rounds and
  servers. Both players must be online for a request to arrive; Steam keeps no messages.
- **Chat is not a carrier** (Gerry): every player would see the lines.
- **Fallback idea, waiting for Seb's approval:** a readable team-chat callout that players without the mod can read
  and the mod can parse. Example: `[Ping] Recon at A1`.
- **Never send a Mirage message to a vanilla server.** An unknown message costs the client an error, then a kick, then
  "Error Auto Ban".

## Game hooks (0.35, from the IL)

- **Map:**
  - `DynamicMap`: `iconLayer`, `mapDisplayFactor`, `TryGetCursorCoordinates`, `IsCursorInMapRectangle`. The hover pick
    copies the nearest-icon search of `SelectFromMap`.
  - The tabs are `VirtualMFD` and `MFDScreen`; the target tab is `TargetListSelector`.
  - Do not replace `MapControls`; it changed in 0.35.
- **Stale contacts:** postfix `UnitMapIcon.GetColor` (enemy and not `TrackingInfo.Observed()`, so use the faction
  colour) and `UpdateIcon`.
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
  - map icons: hostile `#FF4035`, friendly `#2AA3FF`, neutral `#808080`.
  - Seb's "red becomes orange" holds for stale Primeva contacts; stale Boscali contacts turn violet.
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
  - server pings from the commander: mission targets (markers for `assign_mission`, as in the GCR days), objectives
    with a position, accepted requests (CAP station, airlift drop point, `/req arty` grid). No free marker tool
    (Gerry);
  - players' pings reach the commander as comms entries; an enemy designation carries the exact unit.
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

## Phases

0. Runtime UI dump in the game: done 2026-12-19 (results above).
1. Player pings over Steam: map, cockpit, bindings, cancel, the settings on the map. These work on any server
   (decision 3). Built 2026-12-20, in-game test open.
2. Friends: requests, colours from the Steam ID, waypoints and the follow waypoint for friends.
3. Client-only tools: the measuring line and stale colours.
4. Server path and NO-Commander:
   - server pings from the commander;
   - player-ping copies to the server;
   - PingApi, web map layer, rules text.

## Decisions

| # | Topic | Decision |
|---|---|---|
| 1 | Name | NO-Pings (Gerry, 2026-12-19) |
| 2 | GCR code | Own code; GCR only as a reference (Gerry) |
| 3 | Vanilla servers | Player pings go over Steam on every server, from the start (Gerry) |
| 4 | Wingman | Friends: mutual, several, kept across rounds, independent of the server; colour from the Steam ID, adjustable (Gerry) |
| 5 | Web map | Pings, waypoints and friend links in the faction views and the global map (Gerry) |
| 6a | Commander markers | Mission targets, objectives, accepted requests; no free marker tool; each type switchable on the client (Gerry) |
| 6b | Player pings to the commander: early tick, `/ffe pinged` | Open, Seb decides |
| 7 | Pings in the round log and AARs | Open, Seb decides |
| 8 | Bindings | `Alt+Select` = ping, `Alt+Cancel` = unping last, `Alt+Cancel:hold` = clear all; game action, key or mouse button, all customizable (Gerry); several per action since decision 14 |
| 9 | Ping lifetimes and cap | Assumed defaults: ground 90 s, target 300 s, 5 per player; adjustable on the PNG tab's settings page (decision 16). Open, Gerry and Seb confirm the defaults |
| 10 | Own pings with player pings off | Assumed: own pings still show. Open, Gerry and Seb confirm |
| 11 | Designated target destroyed | Assumed: the designation goes on every client. Open, Gerry and Seb confirm |
| 12 | Relay-only for player pings | Open: Steam's default (direct only between Steam friends, as far as known); forcing relays needs a global Steam setting that also affects the game's server link |
| 13 | Sounds | Ping, unping last and clear all play the game's own target select, deselect and deselect-all sounds; switch `Sound.PingSounds` (Gerry, 2026-12-20) |
| 14 | Controls | Not map-only: Alt+Select also pings in the cockpit (the game's target-select pick, else the ground point in view); Alt+left click pings on the map; left/right mouse bindings act on the map only (Gerry, 2026-12-20) |
| 15 | Where the keys are set | In the game's own controls settings, category NO-Pings: a "Ping modifier" action (default Left/Right Alt) with the game's Select and Cancel, plus optional direct "Ping", "Unping last", "Clear all pings"; not on the PNG tab (Gerry, 2026-12-20) |
| 16 | PNG tab | Two pages: "Pings" (default; the active pings, centre the map, remove own) and "Settings" (what shows, lifetimes, pings per player, sounds) (Gerry, 2026-12-20) |
| 17 | Lifetime | One lifetime per kind for every ping on a client, own ones included; a change applies to the pings already there (Gerry, 2026-12-20) |
| 18 | Modifier defaults | Left Alt and Right Alt, as before, added once at run time; removing them on purpose sticks, "Restore defaults" brings them back; the other three keys stay unbound (Gerry, 2026-12-20) |
| 19 | WP pane position | The waypoint pane is the 4th button on the right side panel (`rightButtons[3]`, directly under MIS), built like the TGT pane, not the bottom-right one (Gerry, 2026-12-20) |
