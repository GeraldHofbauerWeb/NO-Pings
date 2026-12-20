using System.Collections.Generic;
using NuclearOption.Networking;
using Steamworks;
using UnityEngine;

namespace NOPings.Game
{
    // What the mod needs to know about the running match: the local player and his side, the teammates by Steam ID,
    // their names, and a key that changes with every mission or side change. All of it is read from the game's own
    // tables on demand: UnitRegistry.playerLookupSteamId is filled on every client (UnitRegistry.AddPlayer, 0.35 IL).
    internal static class GameContext
    {
        private static readonly Dictionary<ulong, string> nameCache = new Dictionary<ulong, string>();

        internal static bool TryLocalPlayer(out Player player) => GameManager.GetLocalPlayer(out player) && player != null;

        internal static FactionHQ LocalHQ => TryLocalPlayer(out Player p) ? p.HQ : null;

        /// <summary>The local player's Steam ID; outside multiplayer the player object may carry none, then Steam's own.</summary>
        internal static ulong LocalSteamId
        {
            get
            {
                if (!TryLocalPlayer(out Player p)) return 0;
                if (p.SteamID != 0) return p.SteamID;
                return SteamManager.ClientInitialized ? SteamUser.GetSteamID().m_SteamID : 1;
            }
        }

        /// <summary>True while the local player is in a mission on a side: only then pings make sense.</summary>
        internal static bool InMatch => LocalHQ != null && LocalSteamId != 0;

        /// <summary>Changes when the mission, the local player or his side changes; null outside a match.</summary>
        internal static (int mission, int player, int hq)? MissionKey()
        {
            if (!TryLocalPlayer(out Player p) || p.HQ == null) return null;
            object mission = MissionManager.CurrentMission;
            return (mission != null ? mission.GetHashCode() : 0, p.GetInstanceID(), p.HQ.GetInstanceID());
        }

        /// <summary>The other players on the local player's side, by Steam ID.</summary>
        internal static void Teammates(List<ulong> into)
        {
            into.Clear();
            FactionHQ hq = LocalHQ;
            ulong self = LocalSteamId;
            if (hq == null) return;
            foreach (KeyValuePair<CSteamID, Player> kv in UnitRegistry.playerLookupSteamId)
            {
                Player p = kv.Value;
                ulong id = kv.Key.m_SteamID;
                if (p == null || id == 0 || id == self || p.HQ != hq) continue;
                into.Add(id);
            }
        }

        /// <summary>True for a player who is in the current match and on the local player's side (not the local player).</summary>
        internal static bool IsTeammate(ulong steamId)
        {
            FactionHQ hq = LocalHQ;
            if (hq == null || steamId == 0 || steamId == LocalSteamId) return false;
            return UnitRegistry.playerLookupSteamId.TryGetValue(new CSteamID(steamId), out Player p) && p != null && p.HQ == hq;
        }

        internal static string NameOf(ulong steamId)
        {
            if (steamId == Core.PingRules.ServerSender) return "Commander";
            if (UnitRegistry.playerLookupSteamId.TryGetValue(new CSteamID(steamId), out Player p) && p != null)
            {
                try
                {
                    string name = p.GetDisplayName(PlayerNameContext.ChatOrLeaderboard);
                    if (!Core.PlayerNames.IsReal(name))
                    {
                        // A dedicated server cannot look Steam names up: its display name is the placeholder "Player".
                        PlayerName n = p.GetPlayerName();
                        name = n == null ? null : Core.PlayerNames.Pick(n.SanitizedName, n.ClientReportedSteamName, n.RawSteamName);
                    }
                    if (!string.IsNullOrEmpty(name))
                    {
                        nameCache[steamId] = name;
                        return name;
                    }
                }
                catch (System.Exception e)
                {
                    Plugin.Debug("name lookup failed for " + steamId + ": " + e.Message);
                }
            }
            return nameCache.TryGetValue(steamId, out string cached) ? cached : "Player";
        }

        /// <summary>
        /// The local player sits in his aircraft's cockpit view and flies: the camera mode the game shows its minimap and HUD
        /// in (CameraStateManager.cameraMode == cockpit, as DynamicMap.Minimize checks), his aircraft alive and the one the
        /// combat HUD shows, and the flight controls on (off in the pause and other menus). Not in the aircraft selection
        /// (camera mode "selection"), external or spectator views.
        /// </summary>
        internal static bool InCockpitView
        {
            get
            {
                if (CameraStateManager.cameraMode != CameraMode.cockpit || !GameManager.flightControlsEnabled) return false;
                if (!GameManager.GetLocalAircraft(out Aircraft aircraft) || aircraft == null || aircraft.disabled) return false;
                return CombatHUD.i != null && CombatHUD.i.aircraft == aircraft;
            }
        }

        /// <summary>The local player's aircraft, if he flies one.</summary>
        internal static Aircraft LocalAircraft => CombatHUD.i != null ? CombatHUD.i.aircraft : null;

        /// <summary>Where distances are measured from in the cockpit view: the own aircraft, else the camera.</summary>
        internal static bool TryViewerPosition(out GlobalPosition position)
        {
            Aircraft aircraft = LocalAircraft;
            if (aircraft != null && !aircraft.disabled)
            {
                position = aircraft.GlobalPosition();
                return true;
            }
            Camera cam = CameraStateManager.i != null ? CameraStateManager.i.mainCamera : null;
            if (cam != null)
            {
                position = cam.transform.position.ToGlobalPosition();
                return true;
            }
            position = default;
            return false;
        }
    }
}
