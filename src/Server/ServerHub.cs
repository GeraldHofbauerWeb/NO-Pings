using System.Collections.Generic;
using NOPings.Api;

namespace NOPings.Server
{
    // The server half of NO-Pings (phase 4): the Mirage transport to the clients, the clients' copies of their player
    // pings, waypoints and wingman pairs per team, and the commander's server pings. PingApi is its public face.
    internal static class ServerHub
    {
        internal static bool Active => false;

        internal static int PlaceServerPing(FactionHQ team, ServerPingKind kind, GlobalPosition at, Unit unit, string label, float ttlSeconds) => 0;

        internal static bool RemoveServerPing(int id) => false;

        internal static void ClearServerPings(FactionHQ team, ServerPingKind kind)
        {
        }

        internal static IReadOnlyList<PingInfo> Pings(FactionHQ team) => new List<PingInfo>();

        internal static IReadOnlyList<WaypointInfo> Waypoints(FactionHQ team) => new List<WaypointInfo>();

        internal static IReadOnlyList<WingmanLink> Wingmen(FactionHQ team) => new List<WingmanLink>();
    }
}
