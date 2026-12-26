using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using NOPings.Core;
using Steamworks;

namespace NOPings.Game
{
    // Player pings between clients over Steam (decision 3: every server, vanilla ones included), never through the
    // game server: SteamNetworkingMessages (Steamworks.NET, interface 002) on a channel of our own. The game itself does
    // not use SteamNetworkingMessages (no caller in Assembly-CSharp or Mirage.SteamworksSocket, 0.35); its server link
    // is SteamNetworkingSockets.ConnectP2P.
    // - Discovery: every teammate (UnitRegistry.playerLookupSteamId, same HQ) gets a hello, with back-off
    //   (PeerRoster); whoever answers with a hello-ack, or says hello himself, runs the mod.
    // - Session requests are accepted only from players in the current match on our side.
    // - Every received message is checked again: current teammate, rate limit, strict decode, and for pings, removes
    //   and clears the sender in the payload must be the Steam sender.
    // - Global Steam networking config is left alone: changing it would also change the game's own server connection.
    internal static class SteamTransport
    {
        /// <summary>"NOP" in ASCII; any channel number is ours to pick, the game uses none.</summary>
        internal const int Channel = 0x4E4F50;
        private const int SendFlags = Constants.k_nSteamNetworkingSend_Reliable | Constants.k_nSteamNetworkingSend_AutoRestartBrokenSession;
        private const int MaxMessagesPerFrame = 64;

        private static readonly PeerRoster roster = new PeerRoster();
        private static readonly RateLimiter limiter = new RateLimiter(capacity: 80, perSecond: 5);
        private static readonly IntPtr[] inbox = new IntPtr[16];
        private static readonly List<ulong> scratch = new List<ulong>();
        private static readonly List<ulong> left = new List<ulong>();
        private static Callback<SteamNetworkingMessagesSessionRequest_t> sessionRequest;
        private static Callback<SteamNetworkingMessagesSessionFailed_t> sessionFailed;
        private static bool ready;
        private static double nextRoster;
        private static bool warnedUnavailable;
        /// <summary>When to log a peer's route again: ICE may upgrade a relayed session to a direct one after a while.</summary>
        private static readonly List<(ulong id, double at)> routeChecks = new List<(ulong, double)>();

        internal static bool Ready => ready;

        /// <summary>The teammates known to run NO-Pings, for the settings tab.</summary>
        internal static int ModdedCount => roster.Modded.Count;

        /// <summary>The teammates known to run NO-Pings right now.</summary>
        internal static List<ulong> ModdedPeers => roster.Modded;

        internal static bool IsModded(ulong id) => roster.IsModded(id);

        internal static void Tick(double now)
        {
            if (!EnsureReady()) return;
            try
            {
                if (!GameContext.InMatch)
                {
                    // Nothing to talk about outside a match; drain the channel (everything is rejected) so nothing piles up.
                    Receive(now);
                    return;
                }
                if (now >= nextRoster)
                {
                    nextRoster = now + 1;
                    RefreshRoster(now);
                }
                scratch.Clear();
                roster.DueHellos(now, scratch);
                foreach (ulong id in scratch)
                {
                    Plugin.Debug("hello -> " + id + " (" + GameContext.NameOf(id) + ")");
                    Send(id, PingWire.Hello(MyPluginInfo.PLUGIN_VERSION));
                }
                Receive(now);
                if (Plugin.DebugOutput.Value) CheckRoutes(now);
            }
            catch (Exception e)
            {
                Plugin.Log.LogError("Steam transport: " + e);
            }
        }

        // Debug only: whether a session runs through Valve's relays (no IP exchange) or directly (ICE, the two players
        // see each other's address). The mod does not choose; Steam's defaults and the players' Steam settings do.
        private static void CheckRoutes(double now)
        {
            for (int i = routeChecks.Count - 1; i >= 0; i--)
            {
                (ulong id, double at) = routeChecks[i];
                if (now < at) continue;
                routeChecks.RemoveAt(i);
                if (!roster.IsModded(id)) continue;
                var identity = new SteamNetworkingIdentity();
                identity.SetSteamID64(id);
                ESteamNetworkingConnectionState state = SteamNetworkingMessages.GetSessionConnectionInfo(ref identity, out SteamNetConnectionInfo_t info, out _);
                bool relayed = (info.m_nFlags & Constants.k_nSteamNetworkConnectionInfoFlags_Relayed) != 0;
                Plugin.Debug("route to " + id + " (" + GameContext.NameOf(id) + "): " + state +
                             (state == ESteamNetworkingConnectionState.k_ESteamNetworkingConnectionState_Connected
                                 ? relayed ? ", relayed (no IP exchange)" : ", direct (ICE: both see each other's IP address)"
                                 : ""));
            }
        }

        /// <summary>Logs the route a few seconds after a peer turned out to be modded, and again after ICE had time.</summary>
        private static void ScheduleRouteChecks(ulong id, double now)
        {
            if (!Plugin.DebugOutput.Value) return;
            routeChecks.Add((id, now + 3));
            routeChecks.Add((id, now + 30));
        }

        /// <summary>Sends to every teammate known to run the mod.</summary>
        internal static void Broadcast(string line)
        {
            if (!ready) return;
            foreach (ulong id in roster.Modded) Send(id, line);
        }

        /// <summary>Sends to one modded teammate (wingman messages, waypoints to one wingman).</summary>
        internal static void SendTo(ulong id, string line)
        {
            if (!ready || !roster.IsModded(id)) return;
            Send(id, line);
        }

        /// <summary>Sends to the given teammates, as far as they run the mod.</summary>
        internal static void SendTo(IEnumerable<ulong> ids, string line)
        {
            if (!ready) return;
            foreach (ulong id in ids) if (roster.IsModded(id)) Send(id, line);
        }

        /// <summary>Mission or side change: closes our channel with every peer and forgets them.</summary>
        internal static void Reset()
        {
            if (ready)
            {
                foreach (ulong id in roster.All) Close(id);
            }
            roster.Clear();
            limiter.Clear();
            routeChecks.Clear();
            nextRoster = 0;
        }

        private static bool EnsureReady()
        {
            if (ready) return true;
            if (!SteamManager.ClientInitialized)
            {
                if (!warnedUnavailable && GameContext.InMatch)
                {
                    warnedUnavailable = true;
                    Plugin.Log.LogWarning("Steam is not initialised: player pings stay local.");
                }
                return false;
            }
            sessionRequest = Callback<SteamNetworkingMessagesSessionRequest_t>.Create(OnSessionRequest);
            sessionFailed = Callback<SteamNetworkingMessagesSessionFailed_t>.Create(OnSessionFailed);
            ready = true;
            Plugin.Log.LogInfo("Steam transport ready on channel " + Channel + ".");
            return true;
        }

        private static void RefreshRoster(double now)
        {
            GameContext.Teammates(scratch);
            left.Clear();
            roster.SetTeammates(scratch, now, left);
            foreach (ulong id in left)
            {
                Plugin.Debug("peer left the team: " + id);
                Close(id);
                limiter.Forget(id);
                PingService.DropSender(id);
                Wingmen.Colours.Forget(id);
            }
        }

        private static void Receive(double now)
        {
            int handled = 0;
            while (handled < MaxMessagesPerFrame)
            {
                int n = SteamNetworkingMessages.ReceiveMessagesOnChannel(Channel, inbox, inbox.Length);
                if (n <= 0) break;
                for (int i = 0; i < n; i++)
                {
                    try { Handle(inbox[i], now); }
                    catch (Exception e) { Plugin.Log.LogError("Steam receive: " + e); }
                    finally { SteamNetworkingMessage_t.Release(inbox[i]); }
                }
                handled += n;
            }
        }

        private static void Handle(IntPtr pointer, double now)
        {
            SteamNetworkingMessage_t message = SteamNetworkingMessage_t.FromIntPtr(pointer);
            ulong from = message.m_identityPeer.GetSteamID64();
            int size = message.m_cbSize;
            if (size <= 0 || size > PingWire.MaxBytes)
            {
                Reject(from, "size " + size);
                return;
            }
            if (!GameContext.IsTeammate(from))
            {
                Reject(from, "not a teammate in this match");
                return;
            }
            if (!limiter.Allow(from, now))
            {
                Reject(from, "rate limit");
                return;
            }
            var data = new byte[size];
            Marshal.Copy(message.m_pData, data, 0, size);
            if (!PingWire.TryDecode(data, size, out WireMessage m, out string error))
            {
                Reject(from, error);
                return;
            }
            switch (m.Type)
            {
                case WireType.Hello:
                    Plugin.Debug("hello <- " + from + " (" + GameContext.NameOf(from) + ", NO-Pings " + m.Version + ")");
                    if (!roster.IsTeammate(from)) RefreshRoster(now);
                    if (!roster.IsModded(from)) ScheduleRouteChecks(from, now);
                    roster.OnHello(from);
                    Send(from, PingWire.HelloAck(MyPluginInfo.PLUGIN_VERSION));
                    // He may have restarted his game and lost our pings: send them again.
                    SendOwnPings(from);
                    break;
                case WireType.HelloAck:
                    Plugin.Debug("hello-ack <- " + from + " (" + GameContext.NameOf(from) + ", NO-Pings " + m.Version + ")");
                    if (!roster.IsTeammate(from)) RefreshRoster(now);
                    bool wasModded = roster.IsModded(from);
                    roster.OnAck(from);
                    if (!wasModded)
                    {
                        ScheduleRouteChecks(from, now);
                        SendOwnPings(from);
                    }
                    break;
                default:
                    if (m.Sender != from)
                    {
                        Reject(from, "sender " + m.Sender + " in a message from " + from);
                        return;
                    }
                    if (!roster.IsModded(from))
                    {
                        // A message without a hello first: he runs the mod, so take him on.
                        if (!roster.IsTeammate(from)) RefreshRoster(now);
                        roster.OnHello(from);
                        SendOwnColour(from);
                    }
                    if (m.Type == WireType.PlayerColour) Wingmen.OnColour(m);
                    else if (m.Type == WireType.FriendRequest || m.Type == WireType.FriendAnswer || m.Type == WireType.Unfriend) Wingmen.OnRemote(m);
                    else PingService.OnRemote(m);
                    break;
            }
        }

        private static void SendOwnPings(ulong to)
        {
            SendOwnColour(to);
            foreach (string line in PingService.OwnPingsFor(to)) Send(to, line);
        }

        /// <summary>Phase 29: a teammate who just turned out to run the mod learns the own player colour first.</summary>
        private static void SendOwnColour(ulong to)
        {
            if (PingService.Self != 0) Send(to, PingWire.PlayerColour(PingService.Self, Wingmen.Colours.Own));
        }

        private static void Send(ulong to, string line)
        {
            byte[] data = Encoding.ASCII.GetBytes(line);
            if (data.Length > PingWire.MaxBytes)
            {
                Plugin.Log.LogWarning("not sent, too long: " + line);
                return;
            }
            var identity = new SteamNetworkingIdentity();
            identity.SetSteamID64(to);
            GCHandle pin = GCHandle.Alloc(data, GCHandleType.Pinned);
            try
            {
                EResult result = SteamNetworkingMessages.SendMessageToUser(ref identity, pin.AddrOfPinnedObject(), (uint)data.Length, SendFlags, Channel);
                Plugin.Debug("send -> " + to + ": " + line + (result == EResult.k_EResultOK ? "" : " (" + result + ")"));
            }
            finally
            {
                pin.Free();
            }
        }

        private static void Close(ulong id)
        {
            var identity = new SteamNetworkingIdentity();
            identity.SetSteamID64(id);
            // Only our channel: another mod may talk to the same player over its own channel.
            SteamNetworkingMessages.CloseChannelWithUser(ref identity, Channel);
        }

        private static void Reject(ulong from, string why) => Plugin.Debug("rejected from " + from + ": " + why);

        private static void OnSessionRequest(SteamNetworkingMessagesSessionRequest_t request)
        {
            SteamNetworkingIdentity identity = request.m_identityRemote;
            ulong from = identity.GetSteamID64();
            // Checked live: a player who just joined may say hello before the next roster refresh.
            if (!GameContext.IsTeammate(from))
            {
                Plugin.Debug("session request ignored: " + from + " is not a teammate in this match");
                return;
            }
            bool ok = SteamNetworkingMessages.AcceptSessionWithUser(ref identity);
            Plugin.Debug("session accepted: " + from + " (" + GameContext.NameOf(from) + ")" + (ok ? "" : " (failed)"));
        }

        private static void OnSessionFailed(SteamNetworkingMessagesSessionFailed_t failed)
        {
            SteamNetConnectionInfo_t info = failed.m_info;
            Plugin.Debug("session failed with " + info.m_identityRemote.GetSteamID64() + ": " + info.m_eEndReason + " " + info.m_szEndDebug);
        }
    }
}
