using System.Collections.Generic;
using System.Linq;
using NOPings.Core;
using UnityEngine;

namespace NOPings.Game
{
    // The player's wingmen ("friends"), Gerry 2026-12-19/20: mutual, several, kept by Steam ID across rounds, servers,
    // aircraft changes and respawns (Core.FriendBook, saved in Wingmen.List). Pairing goes over the Steam transport, only
    // between modded players on the same side; a request shows as one of the game's own on-screen messages
    // (GameplayUI.GameMessage, the line the game uses for "joined" and captured airbases) and as a row in the WP pane.
    // The visible list holds the wingmen who are on the server and run the mod right now; one who leaves drops out and
    // comes back with his sharing switch as it was, because the book keeps it.
    internal static class Wingmen
    {
        internal static readonly FriendBook Book = new FriendBook();
        private static double nextExpiry;
        private static int savedRevision = -1;

        internal static void Load()
        {
            int n = Book.Load(Plugin.FriendList.Value);
            savedRevision = Book.Revision;
            if (n > 0) Plugin.Log.LogInfo("Wingmen: " + n + " kept from before.");
        }

        /// <summary>Saves when something changed; expires old requests.</summary>
        internal static void Tick(double now)
        {
            if (now >= nextExpiry)
            {
                nextExpiry = now + 5;
                foreach (FriendEntry e in Book.Expire(now))
                    Plugin.Debug("wingman request " + (e.Status == FriendStatus.RequestSent ? "to " : "from ") + e.SteamId + " timed out");
            }
            if (savedRevision != Book.Revision)
            {
                savedRevision = Book.Revision;
                string line = Book.Serialize();
                if (Plugin.FriendList.Value != line) Plugin.FriendList.Value = line;
            }
        }

        /// <summary>The wingmen on the server and on our side who run the mod, by name.</summary>
        internal static List<FriendEntry> Online()
        {
            var modded = new HashSet<ulong>(SteamTransport.ModdedPeers);
            List<FriendEntry> list = Book.Friends.Where(e => modded.Contains(e.SteamId)).ToList();
            foreach (FriendEntry e in list) Book.SetName(e.SteamId, GameContext.NameOf(e.SteamId));
            return list.OrderBy(e => e.Name ?? "").ToList();
        }

        internal static bool IsSelectedOnline(ulong id) => Book.IsSelectedFriend(id) && SteamTransport.IsModded(id);

        internal static Color ColourOf(ulong id)
        {
            // The own colour and that of a non-wingman come from the Steam ID; a wingman may have a picked one.
            FriendEntry e = Book.Get(id);
            string hex = e != null ? FriendColours.Of(e) : FriendColours.FromSteamId(id);
            return FriendColours.TryParse(hex, out (byte r, byte g, byte b) c) ? new Color32(c.r, c.g, c.b, 255) : Color.white;
        }

        /// <summary>Mod+Select on a friendly player: ask him (or accept his open request).</summary>
        internal static bool Ask(ulong id)
        {
            string name = GameContext.NameOf(id);
            if (!SteamTransport.IsModded(id))
            {
                Message(name + " does not run NO-Pings: no wingman request sent.");
                return false;
            }
            FriendOutcome outcome = Book.Ask(id, PingService.Now, name);
            Plugin.Debug("wingman: ask " + id + " -> " + outcome);
            switch (outcome)
            {
                case FriendOutcome.SendRequest:
                    SteamTransport.SendTo(id, PingWire.FriendRequest(PingService.Self));
                    Message("Wingman request sent to " + name + ".");
                    return true;
                case FriendOutcome.SendAccept:
                    SteamTransport.SendTo(id, PingWire.FriendAnswer(PingService.Self, true));
                    Message(name + " is your wingman now.");
                    Waypoints.SendOwnTo(id);
                    return true;
                default:
                    Message(name + " is already your wingman (WP tab on the map's right panel).");
                    return false;
            }
        }

        internal static void Accept(ulong id)
        {
            if (Book.Accept(id) != FriendOutcome.SendAccept) return;
            SteamTransport.SendTo(id, PingWire.FriendAnswer(PingService.Self, true));
            Message(GameContext.NameOf(id) + " is your wingman now.");
            Waypoints.SendOwnTo(id);
        }

        internal static void Decline(ulong id)
        {
            if (Book.Decline(id) == FriendOutcome.SendDecline) SteamTransport.SendTo(id, PingWire.FriendAnswer(PingService.Self, false));
        }

        internal static void Remove(ulong id)
        {
            if (Book.Remove(id) != FriendOutcome.SendUnfriend) return;
            SteamTransport.SendTo(id, PingWire.Unfriend(PingService.Self));
            PingService.Book.Clear(id, PingCategory.Waypoint);
        }

        /// <summary>The sharing switch: on sends him the own waypoints, off takes them back from him.</summary>
        internal static void SetSelected(ulong id, bool selected)
        {
            if (Book.Get(id) == null) return;
            Book.SetSelected(id, selected);
            if (!SteamTransport.IsModded(id)) return;
            if (selected) Waypoints.SendOwnTo(id);
            else SteamTransport.SendTo(id, PingWire.ClearWaypoints(PingService.Self));
        }

        internal static void NextColour(ulong id)
        {
            FriendEntry e = Book.Get(id);
            if (e != null) Book.SetColour(id, FriendColours.Next(e.Colour));
        }

        /// <summary>A wingman message from a teammate (the transport checked he is one).</summary>
        internal static void OnRemote(WireMessage m)
        {
            ulong from = m.Sender;
            string name = GameContext.NameOf(from);
            FriendOutcome outcome;
            switch (m.Type)
            {
                case WireType.FriendRequest:
                    outcome = Book.OnRequest(from, PingService.Now, name);
                    if (outcome == FriendOutcome.ShowRequest)
                    {
                        Message(name + " asks to be your wingman: accept or decline in the WP tab (map, right side panel).");
                        Sounds.Play(PingSound.Ping);
                    }
                    else if (outcome == FriendOutcome.SendAccept)
                    {
                        SteamTransport.SendTo(from, PingWire.FriendAnswer(PingService.Self, true));
                        Message(name + " is your wingman now.");
                        Waypoints.SendOwnTo(from);
                    }
                    break;
                case WireType.FriendAnswer:
                    outcome = Book.OnAnswer(from, m.Accept);
                    if (outcome == FriendOutcome.BecameFriends)
                    {
                        Message(name + " accepted: your wingman now.");
                        Waypoints.SendOwnTo(from);
                    }
                    else if (outcome == FriendOutcome.Declined) Message(name + " declined to be your wingman.");
                    break;
                case WireType.Unfriend:
                    outcome = Book.OnUnfriend(from);
                    PingService.Book.Clear(from, PingCategory.Waypoint);
                    if (outcome == FriendOutcome.Removed) Message(name + " is no longer your wingman.");
                    break;
                default:
                    return;
            }
            Plugin.Debug("wingman: " + m.Type + " from " + from + " -> " + outcome);
        }

        /// <summary>One of the game's own on-screen messages; the log when there is none.</summary>
        internal static void Message(string text)
        {
            Plugin.Log.LogInfo("Wingmen: " + text);
            try
            {
                if (GameplayUI.i != null) GameplayUI.i.GameMessage(text);
            }
            catch (System.Exception e)
            {
                Plugin.Debug("game message failed: " + e.Message);
            }
        }
    }
}
