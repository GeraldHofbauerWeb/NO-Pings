using System.Collections.Generic;
using System.Linq;
using NOPings.Core;
using UnityEngine;
using Ping = NOPings.Core.Ping;

namespace NOPings.Game
{
    // The player's wingmen ("friends"), Gerry 2026-12-19/20: mutual, several, kept by Steam ID across rounds, servers,
    // aircraft changes and respawns (Core.FriendBook, saved in Wingmen.List). Pairing goes over the Steam transport, only
    // between modded players on the same side; a request shows as one of the game's own on-screen messages
    // (GameplayUI.GameMessage, the line the game uses for "joined" and captured airbases) and as a row in the WP pane.
    // The visible list holds the wingmen who are on the server and run the mod right now; one who leaves drops out and
    // comes back with his sharing switch as it was, because the book keeps it.
    // Player colours (0.3.6, Gerry): every friendly ping and waypoint takes its player's colour from Core.PlayerColours.
    // Phase 29 (0.18.0, Seb): one of four, the player's own choice (WING tab, kept in Colours.MyColour), sent to every
    // modded teammate and through the server; green for whoever sent none.
    internal static class Wingmen
    {
        internal static readonly FriendBook Book = new FriendBook();
        internal static readonly PlayerColourBook Colours = new PlayerColourBook();
        private static double nextExpiry;
        private static int savedRevision = -1;
        private static int sentColour;
        private static double nextColourSend;

        internal static void Load()
        {
            int n = Book.Load(Plugin.FriendList.Value);
            Colours.SetOwn(PlayerColours.FromNumber(Plugin.MyColour.Value));
            sentColour = Colours.Own;
            // Before 0.3.6 a wingman's picked colour sat in his entry; it has no use any more.
            foreach (FriendEntry e in Book.Friends.ToList())
                if (e.Colour != null) Book.SetColour(e.SteamId, null);
            savedRevision = -1;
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
            // The first change goes out at once; a row of quick clicks ends with the last one, within the rate limits.
            if (sentColour != Colours.Own && now >= nextColourSend && PingService.Self != 0)
            {
                sentColour = Colours.Own;
                nextColourSend = now + 0.5;
                SteamTransport.Broadcast(PingWire.PlayerColour(PingService.Self, Colours.Own));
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

        /// <summary>A player's colour as this client shows it (own colour too), from the active theme's palette (phase 5).</summary>
        internal static Color ColourOf(ulong id)
        {
            // The server's markers (phase 4) without their source: the mission target slot.
            if (id == PingRules.ServerSender) return ColourStore.ToColor(PingColours.Current.Commander(PingSource.MissionTarget));
            return ColourStore.ToColor(Colours.Of(id, PingService.Self));
        }

        /// <summary>A ping's colour: its sender's, a commander marker's by its kind (phase 5, one slot per type, Seb).</summary>
        internal static Color ColourOf(Ping p)
        {
            if (p != null && p.IsServer) return ColourStore.ToColor(PingColours.Current.Commander(p.Source));
            return ColourOf(p != null ? p.Sender : 0);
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
                    PingService.SendOwnTo(id);
                    return true;
                default:
                    Message(name + " is already your wingman (WING tab on the map's left panel).");
                    return false;
            }
        }

        internal static void Accept(ulong id)
        {
            if (Book.Accept(id) != FriendOutcome.SendAccept) return;
            SteamTransport.SendTo(id, PingWire.FriendAnswer(PingService.Self, true));
            Message(GameContext.NameOf(id) + " is your wingman now.");
            PingService.SendOwnTo(id);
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

        /// <summary>The sharing switch: on sends him the own pings and waypoints, off takes the waypoints back from him.</summary>
        internal static void SetSelected(ulong id, bool selected)
        {
            if (Book.Get(id) == null) return;
            Book.SetSelected(id, selected);
            if (!SteamTransport.IsModded(id)) return;
            if (selected) PingService.SendOwnTo(id);
            else SteamTransport.SendTo(id, PingWire.ClearWaypoints(PingService.Self));
        }

        /// <summary>MY COLOR on the WING tab: saved here, sent by <see cref="Tick"/> and the server path.</summary>
        internal static void ChooseColour(int index)
        {
            if (Colours.SetOwn(index)) Plugin.MyColour.Value = index + 1;
        }

        /// <summary>A teammate's colour, from him or relayed by the server.</summary>
        internal static void OnColour(WireMessage m)
        {
            if (m.Sender == PingService.Self) return;
            if (Colours.SetOther(m.Sender, m.ColourIndex)) Plugin.Debug("player colour of " + m.Sender + ": " + (m.ColourIndex + 1));
        }

        /// <summary>Modded teammates on our side who are not wingmen, by name.</summary>
        internal static List<ulong> OtherModdedTeammates() =>
            SteamTransport.ModdedPeers.Where(id => !Book.IsFriend(id)).OrderBy(GameContext.NameOf).ToList();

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
                        Message(name + " asks to be your wingman: accept or decline in the WING tab (map, left side panel).");
                        Sounds.Play(PingSound.Ping);
                    }
                    else if (outcome == FriendOutcome.SendAccept)
                    {
                        SteamTransport.SendTo(from, PingWire.FriendAnswer(PingService.Self, true));
                        Message(name + " is your wingman now.");
                        PingService.SendOwnTo(from);
                    }
                    break;
                case WireType.FriendAnswer:
                    outcome = Book.OnAnswer(from, m.Accept);
                    if (outcome == FriendOutcome.BecameFriends)
                    {
                        Message(name + " accepted: your wingman now.");
                        PingService.SendOwnTo(from);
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
