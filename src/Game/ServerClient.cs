using System;
using System.Collections.Generic;
using System.Linq;
using Mirage;
using NOPings.Core;
using NOPings.Server;
using NuclearOption.Networking;
using Ping = NOPings.Core.Ping;

namespace NOPings.Game
{
    // The client half of the server path (phase 4). It never speaks first: a vanilla server kicks, then auto-bans, a
    // client for an unknown message. Only after the server's hello (Core.ClientLink) does it answer and send copies of
    // its own player pings, waypoints, wingman list, Team switch, player colour and route state; from then on each change too. The
    // Steam path stays the carrier between clients.
    // From the server: the commander's server pings for this team (shown under their source's toggle, in the server
    // colour, with their label), and team pings of teammates relayed by the server. A relayed ping that also came over
    // Steam replaces itself in the book (same sender and id); Core.Tombstones keeps a late copy from bringing back one
    // that was removed or cleared meanwhile.
    internal static class ServerClient
    {
        private static readonly ClientLink link = new ClientLink();
        internal static readonly Tombstones Tombstones = new Tombstones();
        private static MessageHandler registeredOn;
        private static NetworkClient boundClient;
        private static double nextState;
        private static string sentWingmen, sentRoute, sentColour;
        private static bool? sentTeam;
        private static (int, int, int)? linkedMission;

        internal static bool Linked => link.Linked;

        private static NetworkClient ClientOrNull()
        {
            NetworkManagerNuclearOption manager = NetworkManagerNuclearOption.i;
            NetworkClient client = manager != null ? manager.Client : null;
            return client != null && client.IsConnected ? client : null;
        }

        internal static void Tick(double now)
        {
            NetworkClient client = ClientOrNull();
            if (client == null)
            {
                if (boundClient != null) Unlink("disconnected");
                return;
            }
            if (!MirageLine.EnsureRegistered()) return;
            if (client != boundClient || client.MessageHandler != registeredOn)
            {
                if (boundClient != null) Unlink("new connection");
                boundClient = client;
                // Receiving is safe on any server; sending waits for the hello.
                client.MessageHandler.RegisterHandler<NOPingsLine>(OnLine, true);
                registeredOn = client.MessageHandler;
            }
            if (!link.Linked) return;
            // A new mission or side on the same connection: the book was cleared, so ask for the team's state again.
            (int, int, int)? mission = GameContext.MissionKey();
            if (mission != null && !mission.Equals(linkedMission))
            {
                linkedMission = mission;
                SendFullCopy("new mission or side");
            }
            Tombstones.Sweep(now);
            if (now < nextState) return;
            nextState = now + 1;
            SendStateIfChanged();
        }

        private static void Unlink(string why)
        {
            if (link.Linked) Plugin.Debug("server path: unlinked (" + why + ")");
            link.Reset();
            registeredOn = null;
            boundClient = null;
            linkedMission = null;
            sentWingmen = sentRoute = sentColour = null;
            sentTeam = null;
            int n = PingService.Book.Clear(PingRules.ServerSender);
            if (n > 0) Plugin.Debug("server path: " + n + " server pings cleared");
        }

        /// <summary>A copy of an own line for the server, once linked. Called where the Steam path sends own pings.</summary>
        internal static void Copy(string line)
        {
            if (!link.Linked || boundClient == null) return;
            try
            {
                MirageLine.Send(boundClient, line);
            }
            catch (Exception e)
            {
                Plugin.Debug("server path: copy failed: " + e.Message);
            }
        }

        private static void OnLine(INetworkPlayer server, NOPingsLine message)
        {
            try
            {
                Handle(message.Line);
            }
            catch (Exception e)
            {
                Plugin.Log.LogError("Server path (client): " + e);
            }
        }

        private static void Handle(string line)
        {
            if (!PingWire.TryDecode(line, out WireMessage m, out string error))
            {
                Plugin.Debug("server path: rejected from the server: " + error);
                return;
            }
            double now = PingService.Now;
            switch (m.Type)
            {
                case WireType.Hello:
                    if (link.OnHello())
                    {
                        Plugin.Log.LogInfo("Server path: the server runs NO-Pings " + m.Version + "; linked.");
                        linkedMission = GameContext.MissionKey();
                        SendFullCopy("linked");
                    }
                    else
                    {
                        // The server repeats its hello only while it has not taken an answer, e.g. when the first one
                        // came before the player object existed on the connection. Answer again, with the full copy.
                        SendFullCopy("hello again");
                    }
                    break;
                case WireType.ServerPing:
                {
                    Ping p = m.ToPing(now);
                    AddResult r = PingService.Book.Add(p, now);
                    Plugin.Debug("server ping " + p + " \"" + p.Label + "\": " + r);
                    break;
                }
                case WireType.ServerRemove:
                    PingService.Book.Remove(PingRules.ServerSender, m.Id);
                    break;
                case WireType.ServerClear:
                    foreach (Ping p in PingService.Book.Of(PingRules.ServerSender).Where(p => p.Source == m.Source).ToList())
                        PingService.Book.Remove(p.Sender, p.Id);
                    break;
                case WireType.PlayerColour:
                    // Sent once per link and change, so taken even before the game lists him on our side.
                    if (link.Linked) Wingmen.OnColour(m);
                    break;
                case WireType.Ping:
                case WireType.Remove:
                case WireType.Clear:
                    // A teammate's team ping, relayed by the server.
                    if (!link.Linked || m.Sender == PingService.Self || !GameContext.IsTeammate(m.Sender)) return;
                    if (m.Type == WireType.Ping)
                    {
                        Ping p = m.ToPing(now);
                        if (Tombstones.IsStale(p, now)) return;
                        PingService.Book.Add(p, now);
                    }
                    else if (m.Type == WireType.Remove)
                    {
                        Tombstones.Removed(m.Sender, m.Id, now);
                        PingService.Book.Remove(m.Sender, m.Id);
                    }
                    else
                    {
                        Tombstones.Cleared(m.Sender, now);
                        PingService.Book.Clear(m.Sender, PingCategory.Ping);
                    }
                    break;
            }
        }

        /// <summary>The answer and everything of the player's own, after the hello or a new mission.</summary>
        private static void SendFullCopy(string why)
        {
            NetworkClient client = boundClient;
            ulong self = PingService.Self;
            if (client == null) return;
            MirageLine.Send(client, PingWire.HelloAck(MyPluginInfo.PLUGIN_VERSION));
            if (self == 0) return;
            double now = PingService.Now;
            foreach (Ping p in PingService.Book.Of(self))
            {
                if (PingService.Book.IsExpired(p, now) || !PingRules.Carried(p.Kind)) continue;
                MirageLine.Send(client, PingWire.Encode(p, now));
                // Phase 8: a waypoint's radius after it (a 0.4-0.6 server drops the line as an unknown type).
                string radius = Waypoints.RadiusLine(p);
                if (radius != null) MirageLine.Send(client, radius);
            }
            sentWingmen = sentRoute = sentColour = null;
            sentTeam = null;
            SendStateIfChanged();
            Plugin.Debug("server path: full copy sent (" + why + ")");
        }

        /// <summary>The wingman list, the Team switch, the player colour and the route state, each when it changed.</summary>
        private static void SendStateIfChanged()
        {
            ulong self = PingService.Self;
            if (self == 0 || boundClient == null) return;
            string wingmen = PingWire.WingmanList(self, Wingmen.Book.Friends.Select(e => e.SteamId));
            if (wingmen != sentWingmen)
            {
                sentWingmen = wingmen;
                MirageLine.Send(boundClient, wingmen);
            }
            bool team = Plugin.ShareWithTeam.Value;
            if (sentTeam != team)
            {
                sentTeam = team;
                MirageLine.Send(boundClient, PingWire.TeamShare(self, team));
            }
            string colour = PingWire.PlayerColour(self, Wingmen.Colours.Own);
            if (colour != sentColour)
            {
                sentColour = colour;
                MirageLine.Send(boundClient, colour);
            }
            List<Ping> own = PingService.Book.Of(self).Where(p => p.Kind == PingKind.Waypoint).ToList();
            Ping current = Waypoints.Route.Current(own, self);
            string route = PingWire.RouteState(self, current != null ? current.Id : 0, own.Where(Waypoints.Route.IsDone).Select(p => p.Id));
            if (route != sentRoute)
            {
                sentRoute = route;
                MirageLine.Send(boundClient, route);
            }
        }
    }
}
