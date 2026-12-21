using System;
using System.Runtime.CompilerServices;
using HarmonyLib;
using NuclearOption.UIStyleSystem;
using TMPro;
using UnityEngine;

namespace NOPings.Game
{
    // Phase 6, item 5 (Seb, 2026-12-20): a hostile unit in the TGT tab whose position the game does not know shows "?"
    // instead of a grid (TargetListSelector_UnitItem.Update: ShouldShowGrid = IsTargetPositionAccurate(unit, 100), then
    // " | distance" when a position is known; 0.35 IL) and keeps the theme's red name. Its name and that text take the
    // outdated colour (Core.StaleFade.Outdated of the theme's MapIconHostile) while the row shows "?", and the game's
    // colours come back when it shows a grid. The row's colours are the game's own from
    // TargetListSelector_UnitItem_OnThemeGroupChanged (on Start and a theme change, also when the row gets another
    // unit); what it set before tinting is kept, and a colour the game set meanwhile is not overwritten on the way back.
    internal static class TargetRowColours
    {
        private static readonly AccessTools.FieldRef<TargetListSelector_UnitItem, TextMeshProUGUI> unitName =
            AccessTools.FieldRefAccess<TargetListSelector_UnitItem, TextMeshProUGUI>("unitName");
        private static readonly AccessTools.FieldRef<TargetListSelector_UnitItem, TextMeshProUGUI> unitDist =
            AccessTools.FieldRefAccess<TargetListSelector_UnitItem, TextMeshProUGUI>("unitDist");

        private sealed class Row
        {
            public bool Tinted;
            public Color Tint, Name, Dist;
        }

        private static readonly ConditionalWeakTable<TargetListSelector_UnitItem, Row> rows = new ConditionalWeakTable<TargetListSelector_UnitItem, Row>();
        private static bool warned;

        [HarmonyPatch(typeof(TargetListSelector_UnitItem), "Update")]
        internal static class UpdatePatch
        {
            private static void Postfix(TargetListSelector_UnitItem __instance)
            {
                try
                {
                    Apply(__instance);
                }
                catch (Exception e)
                {
                    if (warned) return;
                    warned = true;
                    Plugin.Log.LogWarning("TGT rows: colouring failed, left as the game has them: " + e.Message);
                }
            }
        }

        private static void Apply(TargetListSelector_UnitItem item)
        {
            Unit unit = item.unit;
            TextMeshProUGUI name = unitName(item), dist = unitDist(item);
            if (unit == null || name == null || dist == null) return;
            FactionHQ viewer = DynamicMap.i != null ? DynamicMap.i.HQ : null;
            FactionHQ hq = unit.NetworkHQ;
            bool hostile = viewer != null && hq != null && hq != viewer;
            Row row = rows.GetOrCreateValue(item);
            if (Core.TargetRows.Tinted(hostile, dist.text))
            {
                Color hostileTheme = ThemeManager.Active != null && ThemeManager.Active.ColorTheme != null ? ThemeManager.Active.ColorTheme.MapIconHostile : name.color;
                (double r, double g, double b) = Core.StaleFade.Outdated((hostileTheme.r, hostileTheme.g, hostileTheme.b));
                // Phase 5: the "NO-Pings Map Icon Outdated" colour once set.
                string own = Core.PingColours.Current.OutdatedOverride;
                if (own != null)
                {
                    Color o = ColourStore.ToColor(own);
                    (r, g, b) = (o.r, o.g, o.b);
                }
                var tint = new Color((float)r, (float)g, (float)b, name.color.a);
                // The game's colours before tinting (or the ones it set again meanwhile: new unit, theme change).
                if (!row.Tinted || name.color != row.Tint) row.Name = name.color;
                if (!row.Tinted || dist.color != row.Tint) row.Dist = dist.color;
                if (name.color != tint) name.color = tint;
                if (dist.color != tint) dist.color = tint;
                row.Tint = tint;
                row.Tinted = true;
            }
            else if (row.Tinted)
            {
                // A grid again: the game's colours back, unless the game has set new ones meanwhile.
                if (name.color == row.Tint) name.color = row.Name;
                if (dist.color == row.Tint) dist.color = row.Dist;
                row.Tinted = false;
            }
        }
    }
}
