using NOPings.Core;
using Ping = NOPings.Core.Ping;

namespace NOPings.Game
{
    // Phase 15 (Seb, 2026-12-21: "fix it fully, use the same system as vanilla"): every range NO-Pings shows is the
    // game's own: UnitConverter.DistanceReading(FastMath.Distance(own aircraft, target)), the 3D distance from the
    // player's aircraft (CombatHUD.aircraft), as CombatHUD.ShowTargetInfo, PhysicalHMDCenter.UpdateTargetInfo, the TGT
    // rows, the map's lock box and the objective list do (0.35 IL). The target point: a unit ping's known position for
    // the viewer's side, a waypoint at its height, a ground ping on the ground (PingPositions.RangePoint). Without an own
    // aircraft there is no range, as in the game. The waypoints' "reached within" test stays horizontal (Core.RouteState).
    internal static class GameRange
    {
        /// <summary>The player's aircraft position, as the game's HUD takes it.</summary>
        internal static bool TryAircraft(out GlobalPosition at)
        {
            at = default;
            CombatHUD hud = CombatHUD.i;
            Aircraft a = hud != null ? hud.aircraft : null;
            if (a == null) return false;
            at = a.GlobalPosition();
            return true;
        }

        /// <summary>The 3D distance to the ping in metres, or null without an own aircraft.</summary>
        internal static float? Metres(Ping p)
        {
            if (p == null || !TryAircraft(out GlobalPosition from)) return null;
            return FastMath.Distance(from, PingPositions.RangePoint(p));
        }

        /// <summary>The game's reading of that distance ("4.7nm", "850m"), or "" without an own aircraft.</summary>
        internal static string Text(Ping p)
        {
            float? m = Metres(p);
            return m.HasValue ? TabUi.DistanceText(m.Value) : "";
        }
    }
}
