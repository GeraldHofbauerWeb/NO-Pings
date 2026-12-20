using System;
using System.Collections.Generic;
using HarmonyLib;
using Steamworks;
using UnityEngine;
using UnityEngine.UI;
using NuclearOption.Networking;
using Object = UnityEngine.Object;

namespace NOPings.Game
{
    // Seb (2026-12-20): the wingmen's map info all the time. On the maximized map the game shows one tooltip for the
    // hovered icon (DynamicMap.toolTip, a MapToolTip; DisplayTooltip/HideTooltip -> ShowTooltip). What it shows follows
    // the MAP tab's mode (MapOptions.tooltipType: None, Info, Ammo, Order): for an aircraft, RefreshAirUnitTooltip
    // writes speed, altitude and heading or the weapons, and draws the line to its locked target and the range circles
    // (0.35 IL). A MapToolTip keeps itself current: OnEnable subscribes to DynamicMap.onMapChanged (UpdateMap every
    // 0.1 s, zoom, pan) and Refresh places it at its icon.
    // So each wingman gets his own copy of the game's tooltip, shown with ShowTooltip(his icon), and the game does the
    // rest. Only aircraft: the order mode asks the server for a ground unit's command (UnitCommand.CmdTryGetCommand), the
    // air tooltip asks nothing, so the copies send no network messages. The copies take no clicks. While the game's own
    // tooltip shows the same aircraft (hover), the copy hides, so it is not drawn twice.
    // Phase 6 (Seb): no switch of the mod's; the game's own tooltip mode decides (Core.WingmanInfo.DisplayFor): HIDE shows
    // nothing extra, INFO and AMMO the copies as above, ORDERS the wingman's name only. For that the copy never runs
    // Refresh (its icon stays null, so the game's Refresh returns at once and never asks the server for an order); the mod
    // clears it with the game's ResetAll, writes the name into its infoText in the icon's colour, and places it at the
    // icon every frame the way Refresh does (position of the icon, scale 1 / mapImage.localScale).
    internal static class WingmanTips
    {
        private static readonly AccessTools.FieldRef<DynamicMap, MapToolTip> mapToolTip = AccessTools.FieldRefAccess<DynamicMap, MapToolTip>("toolTip");
        private static readonly AccessTools.FieldRef<MapToolTip, MapIcon> tipIcon = AccessTools.FieldRefAccess<MapToolTip, MapIcon>("icon");
        private static readonly AccessTools.FieldRef<DynamicMap, Dictionary<Unit, UnitMapIcon>> iconLookup =
            AccessTools.FieldRefAccess<DynamicMap, Dictionary<Unit, UnitMapIcon>>("iconLookup");
        private static readonly AccessTools.FieldRef<MapToolTip, Text> infoText = AccessTools.FieldRefAccess<MapToolTip, Text>("infoText");

        private sealed class Tip
        {
            public MapToolTip ToolTip;
            public MapIcon Shown;
            /// <summary>Shown as the name only (ORDERS), placed by the mod; else the game's tooltip.</summary>
            public bool NameOnly;
            public string Name;
        }

        private static readonly Dictionary<ulong, Tip> tips = new Dictionary<ulong, Tip>();
        private static DynamicMap boundMap;
        private static float nextCheck;
        private static bool warned;

        internal static void LateTick()
        {
            DynamicMap map = DynamicMap.i;
            if (map != boundMap)
            {
                DropAll();
                boundMap = map;
            }
            if (map == null) return;
            // The name-only labels follow their icons every frame, as the game's Refresh would.
            foreach (Tip tip in tips.Values) if (tip.NameOnly) Place(tip, map);
            if (Time.unscaledTime < nextCheck) return;
            nextCheck = Time.unscaledTime + 0.25f;
            try
            {
                Update(map);
            }
            catch (Exception e)
            {
                if (!warned)
                {
                    warned = true;
                    Plugin.Log.LogWarning("Wingman info: " + e.Message + "; the copies are hidden.");
                }
                DropAll();
            }
        }

        private static void Update(DynamicMap map)
        {
            MapToolTip game = mapToolTip(map);
            bool maximized = DynamicMap.mapMaximized;
            int mode = MapOptions.i != null ? (int)MapOptions.i.tooltipType : 0;
            Core.WingmanDisplay display = game != null && GameContext.InMatch ? Core.WingmanInfo.DisplayFor(mode) : Core.WingmanDisplay.Nothing;
            MapIcon hovered = game != null && game.gameObject.activeSelf ? tipIcon(game) : null;
            Dictionary<Unit, UnitMapIcon> icons = iconLookup(map);
            var keep = new HashSet<ulong>();
            if (display != Core.WingmanDisplay.Nothing)
            {
                foreach (Core.FriendEntry e in Wingmen.Online())
                {
                    UnitMapIcon icon = IconOf(e.SteamId, icons);
                    bool shows = Core.WingmanInfo.Shows(display, maximized, online: true, hasAircraftIcon: icon != null,
                        hoveredByGame: icon != null && hovered == icon);
                    if (!shows) continue;
                    keep.Add(e.SteamId);
                    if (display == Core.WingmanDisplay.NameOnly) ShowName(e.SteamId, icon, game, map);
                    else Show(e.SteamId, icon, game);
                }
            }
            foreach (KeyValuePair<ulong, Tip> kv in tips)
                if (!keep.Contains(kv.Key)) Hide(kv.Value);
        }

        /// <summary>The map icon of a wingman's aircraft, if he flies one and the map shows it.</summary>
        private static UnitMapIcon IconOf(ulong steamId, Dictionary<Unit, UnitMapIcon> icons)
        {
            if (icons == null || !UnitRegistry.playerLookupSteamId.TryGetValue(new CSteamID(steamId), out Player p) || p == null) return null;
            Aircraft aircraft = p.Aircraft;
            if (aircraft == null || aircraft.disabled) return null;
            return icons.TryGetValue(aircraft, out UnitMapIcon icon) && icon != null && icon.gameObject.activeInHierarchy ? icon : null;
        }

        private static void Show(ulong id, UnitMapIcon icon, MapToolTip game)
        {
            if (!tips.TryGetValue(id, out Tip tip) || tip.ToolTip == null)
            {
                tip = new Tip { ToolTip = Copy(game) };
                tips[id] = tip;
            }
            if (tip.ToolTip == null) return;
            if (tip.Shown == icon && tip.ToolTip.gameObject.activeSelf && !tip.NameOnly) return;
            tip.Shown = icon;
            tip.NameOnly = false;
            // The game's own path: activates it, resets it and refreshes it for this icon; it keeps itself current.
            tip.ToolTip.ShowTooltip(icon);
        }

        /// <summary>ORDERS: the wingman's name only, in the tooltip's look; the copy never refreshes itself.</summary>
        private static void ShowName(ulong id, UnitMapIcon icon, MapToolTip game, DynamicMap map)
        {
            if (!tips.TryGetValue(id, out Tip tip) || tip.ToolTip == null)
            {
                tip = new Tip { ToolTip = Copy(game) };
                tips[id] = tip;
            }
            MapToolTip t = tip.ToolTip;
            if (t == null) return;
            string name = GameContext.NameOf(id);
            if (!tip.NameOnly || tip.Shown != icon || !t.gameObject.activeSelf || tip.Name != name)
            {
                // Its icon null: the game's Refresh (from onMapChanged) returns at once.
                tipIcon(t) = null;
                if (!t.gameObject.activeSelf) t.gameObject.SetActive(true);
                t.ResetAll();
                Text text = infoText(t);
                if (text != null)
                {
                    text.text = name;
                    text.enabled = true;
                }
                tip.Shown = icon;
                tip.NameOnly = true;
                tip.Name = name;
            }
            Place(tip, map);
        }

        /// <summary>Where the game's Refresh puts a tooltip: at its icon, scaled against the map's zoom.</summary>
        private static void Place(Tip tip, DynamicMap map)
        {
            MapToolTip t = tip.ToolTip;
            if (t == null || tip.Shown == null || !t.gameObject.activeSelf || map.mapImage == null) return;
            float inv = 1f / Mathf.Max(1e-6f, map.mapImage.transform.localScale.x);
            t.transform.localScale = Vector3.one * inv;
            t.transform.position = tip.Shown.transform.position;
            Text text = infoText(t);
            if (text != null && tip.Shown.iconImage != null) text.color = tip.Shown.iconImage.color;
        }

        private static void Hide(Tip tip)
        {
            if (tip.ToolTip == null || !tip.ToolTip.gameObject.activeSelf) return;
            tip.Shown = null;
            tip.NameOnly = false;
            tip.ToolTip.ShowTooltip(null);
        }

        /// <summary>A copy of the game's tooltip next to it, inactive until shown; it takes no clicks.</summary>
        private static MapToolTip Copy(MapToolTip game)
        {
            var holder = new GameObject("NO-Pings holder");
            holder.SetActive(false);
            try
            {
                GameObject copy = Object.Instantiate(game.gameObject, holder.transform, false);
                copy.name = "NO-Pings wingman info";
                foreach (Graphic g in copy.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false;
                CanvasGroup group = copy.GetComponent<CanvasGroup>();
                if (group == null) group = copy.AddComponent<CanvasGroup>();
                group.blocksRaycasts = false;
                group.interactable = false;
                copy.SetActive(false);
                copy.transform.SetParent(game.transform.parent, false);
                copy.transform.SetSiblingIndex(game.transform.GetSiblingIndex());
                return copy.GetComponent<MapToolTip>();
            }
            finally
            {
                Object.Destroy(holder);
            }
        }

        private static void DropAll()
        {
            foreach (Tip tip in tips.Values)
                if (tip.ToolTip != null) Object.Destroy(tip.ToolTip.gameObject);
            tips.Clear();
        }
    }
}
