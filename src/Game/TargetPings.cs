using System;
using System.Collections.Generic;
using HarmonyLib;
using NOPings.Core;
using Ping = NOPings.Core.Ping;

namespace NOPings.Game
{
    // LOCK PINGS (phase 25, Gerry 2026-12-23): the units of the pings drawn here become the player's targets, on top of
    // the ones already locked: the players' (own and teammates') first, the commander's once all of those are locked
    // (phases 28 and 30). The steps are CombatHUD.SelectUnit's (0.35 IL): the HUD
    // marker's SelectMarker (which also selects the map icon), without a marker DynamicMap.SelectIcon, then
    // WeaponManager.AddTargetList; done here one by one so the select sound plays once, not once per unit.
    // AddTargetList does not look for duplicates, so units already locked are left out. Client only, nothing is sent
    // by the mod.
    internal static class TargetPings
    {
        private static readonly AccessTools.FieldRef<CombatHUD, Dictionary<Unit, HUDUnitMarker>> markerLookup =
            AccessTools.FieldRefAccess<CombatHUD, Dictionary<Unit, HUDUnitMarker>>("markerLookup");
        private static readonly AccessTools.FieldRef<DynamicMap, Dictionary<Unit, UnitMapIcon>> iconLookup =
            AccessTools.FieldRefAccess<DynamicMap, Dictionary<Unit, UnitMapIcon>>("iconLookup");

        /// <summary>How many pinged units a press would lock now.</summary>
        internal static int Count() => Collect(out _, out _).Count;

        /// <summary>Locks the pinged units; returns how many were added.</summary>
        internal static int LockAll()
        {
            List<uint> order = Collect(out Dictionary<uint, Unit> units, out CombatHUD hud);
            int added = 0;
            foreach (uint id in order)
            {
                Unit unit = units[id];
                try
                {
                    if (markerLookup(hud).TryGetValue(unit, out HUDUnitMarker marker) && marker != null) marker.SelectMarker();
                    else DynamicMap.i.SelectIcon(unit);
                    hud.aircraft.weaponManager.AddTargetList(unit);
                    added++;
                }
                catch (Exception e)
                {
                    Plugin.Log.LogWarning("Lock pings: could not lock " + unit.unitName + ": " + e.Message);
                }
            }
            Plugin.Debug("lock pings: " + added + " locked");
            return added;
        }

        private static List<uint> Collect(out Dictionary<uint, Unit> units, out CombatHUD hud)
        {
            units = new Dictionary<uint, Unit>();
            hud = CombatHUD.i;
            FactionHQ local = GameContext.LocalHQ;
            Aircraft own = hud != null ? hud.aircraft : null;
            // The player's own aircraft, as the game's HUD shows it (the test PingInput.Flying makes).
            if (local == null || own == null || own.disabled || own.weaponManager == null || !GameManager.GetLocalAircraft(out Aircraft mine) ||
                mine != own) return new List<uint>();
            DynamicMap map = DynamicMap.i;
            TargetListSelector tgt = GameLook.Tgt();
            Dictionary<Unit, HUDUnitMarker> markers = markerLookup(hud);
            Dictionary<Unit, UnitMapIcon> icons = map != null ? iconLookup(map) : null;
            var candidates = new List<LockCandidate>();
            foreach (Ping p in PingService.Book.Snapshot(PingService.Now, PingCategory.Ping))
            {
                if (p.Kind != PingKind.Target || !PingService.Drawn(p)) continue;
                Unit unit = PingPositions.UnitOf(p);
                if (unit == null) continue;
                units[p.UnitId] = unit;
                candidates.Add(new LockCandidate
                {
                    UnitId = p.UnitId,
                    Commander = p.Source != PingSource.Player,
                    Enemy = unit.NetworkHQ != null && unit.NetworkHQ != local,
                    Alive = !unit.disabled,
                    Known = (markers != null && markers.TryGetValue(unit, out HUDUnitMarker m) && m != null) ||
                            (icons != null && icons.TryGetValue(unit, out UnitMapIcon i) && i != null),
                    Filtered = tgt != null && tgt.CheckExclusions(unit),
                    Locked = own.weaponManager.CheckIsTarget(unit),
                    Distance = GameRange.Metres(p) ?? double.MaxValue,
                });
            }
            return LockPings.Order(candidates, own.weaponManager.GetTargetList()?.Count ?? 0);
        }
    }
}
