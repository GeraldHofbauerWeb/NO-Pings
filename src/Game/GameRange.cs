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

        /// <summary>
        /// Phase 17 (Seb): whether the ping's range can be shown. A unit ping on a contact the game calls outdated has none:
        /// the viewer side's FactionHQ.IsTargetPositionAccurate(unit, 20), the test of the outdated colour, the "?" icon
        /// and the map's lock box (TargetMarker.Update: "RNG -"); buildings, scenery and containers, own-side and
        /// sideless units always count as accurate. Asked at every label update, so the range is back with the contact.
        /// </summary>
        /// <param name="metres">The game's threshold: 20 m (the map's lock box, the HUD, the outdated colour), or 100 m for the
        /// PNG row (phase 19, the TGT row's own: TargetListSelector_UnitItem.ShouldShowGrid).</param>
        internal static bool Accurate(Ping p, float metres = StaleFade.OutdatedMetres)
        {
            if (p == null || p.Kind != PingKind.Target) return true;
            Unit unit = PingPositions.UnitOf(p);
            if (unit == null || unit is Building || unit is Scenery || unit is Container) return true;
            FactionHQ hq = GameContext.LocalHQ;
            if (hq == null || unit.NetworkHQ == null || unit.NetworkHQ == hq) return true;
            try { return hq.IsTargetPositionAccurate(unit, metres); }
            catch { return true; }
        }

        /// <summary>A unit ping on a unit of the viewer's own side (the TGT row always shows its grid).</summary>
        internal static bool OwnSide(Ping p)
        {
            Unit unit = p != null && p.Kind == PingKind.Target ? PingPositions.UnitOf(p) : null;
            FactionHQ hq = GameContext.LocalHQ;
            return unit != null && hq != null && unit.NetworkHQ == hq;
        }

        /// <summary>The game's reading of that distance ("4.7nm", "850m"), or "" without an own aircraft.</summary>
        internal static string Text(Ping p)
        {
            float? m = Metres(p);
            return m.HasValue ? TabUi.DistanceText(m.Value) : "";
        }
    }
}
