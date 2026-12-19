# NO-Pings: plan

Status 2026-12-19: planning; the repo holds a scaffold that builds. Spec by Seb and Gerry (Discord, 2026-12-19),
research against game 0.35 (build 7890779edb9c).

## What the mod does

All input happens on the in-game map. Pings and waypoints show on the map and in the cockpit.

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
- **Bindings:** a key or mouse button with modifiers, in the BepInEx config.

## Transport

The mod is optional. It adds no version tag, so the server list does not split. Players without the mod see nothing and
are not affected.

| Server | Carrier | Notes |
|---|---|---|
| Runs NO-Pings | Mirage, one string message type. The server says hello first; clients send only after that. The server keeps each team's list and sends it to that team's modded clients. | Authoritative. NO-Commander and its web map see everything. |
| Vanilla | Steam directly between clients: `SteamNetworkingMessages` from Steamworks.NET, through Valve's relay network. | The game already sets up the relay. Teammates come from `UnitRegistry.playerLookupSteamId`, and the receiver checks the sender's team. The game server never sees this traffic. |

- **Wingman pairing** runs over Steam directly in both cases, because the pairing outlives rounds and servers.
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
- **Still open (runtime UI dump):**
  - where "bottom right" sits on the map;
  - spare `VirtualMFD` buttons;
  - the faction colour values;
  - which mouse buttons the game leaves free.

## NO-Commander

- **API:** NO-Pings ships `public static class PingApi`, server side:
  - `Place`, `Remove`, `Snapshot`, `Waypoints`, `Wingmen`;
  - events, plus an `ApiVersion`.
- **NO-Commander side:**
  - a soft dependency with one adapter class `MapPings`, and a bridge route `GET /v1/pings`;
  - the sidecar adds `pings` and `waypoints` to `/api/map/view`, and `map.js` gets a layer: the global map shows all
    sides, a faction view shows that side;
  - commander markers: a marker tool, markers for `assign_mission` (as in the GCR days), and the position of the
    objective;
  - players' pings reach the commander as comms entries; an enemy designation carries the exact unit.
- **Rules text** goes through the Playbook for Seb's review.

## Phases

0. Runtime UI dump in the game (needs Gerry's go).
1. Team pings through a server that runs the mod: map, cockpit, bindings, cancel.
2. Wingmen and waypoints, with pairing over Steam directly.
3. Client-only tools: the measuring line and stale colours, which work on any server.
4. NO-Commander integration.
5. Pings on vanilla servers over Steam directly.

## Decisions

| # | Topic | Decision |
|---|---|---|
| 1 | Name | NO-Pings (Gerry, 2026-12-19) |
| 2 | GCR code | Own code; GCR only as a reference (Gerry) |
| 3 | Vanilla servers | Open (Gerry asked how the Valve relay works) |
| 4 | Wingman | Mutual, several, kept across rounds, independent of the server (Gerry) |
| 5 | Web map: waypoints and wingmen in the faction views | Open |
| 6 | Commander markers; early tick for player pings; pinged target for `/ffe` | Open |
| 7 | Pings in the round log and AARs | Open |
