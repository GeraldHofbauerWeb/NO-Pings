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
    // air tooltip asks nothing, so the copies send no network messages. The copies take no clicks. Since 0.18.2
    // (Seb: a clean map) the game's own tooltip does not open on an aircraft whose copy shows (HoverShow), so hovering changes nothing.
    // Phase 6 (Seb): no switch of the mod's; the game's own tooltip mode decides (Core.WingmanInfo.DisplayFor): HIDE shows
    // nothing extra, INFO and AMMO the copies as above, ORDERS the wingman's name and the line to his locked target. For that the copy never runs
    // Refresh (its icon stays null, so the game's Refresh returns at once and never asks the server for an order); the mod
    // clears it with the game's ResetAll, writes the name into its infoText in the icon's colour, and places it at the
    // icon every frame the way Refresh does (position of the icon, scale 1 / mapImage.localScale).
    // Phase 23 (Seb's first MP test, 2026-12-21), our copies only, never the game's own hover tooltip: the text in the
    // wingman icon's current colour, his name once (MapIcon.GetInfoText gives unitName + "\n" + the display name; the
    // repeat goes, Core.WingmanInfo.OneName), no weapon range circles (circle1, circle2). Applied by a postfix on MapToolTip.Refresh for our copies and every frame while they show.
    // Phase 29 (Seb, 2026-12-26): the line to his locked target (line1) went from INFO and AMMO to ORDERS. The
    // text there is the player's name only (0.18.1, Seb: the target's name under it was confusing). The mod draws it there itself, as RefreshAirUnitTooltip does (length and direction between the two icons,
    // the colour by the selected weapon), because the game's own keeps the last line after the target is dropped and draws
    // one to a target the side has no position for (it ignores TryGetKnownPosition's result, 0.35 IL).
    internal static class WingmanTips
    {
        private static readonly AccessTools.FieldRef<DynamicMap, MapToolTip> mapToolTip = AccessTools.FieldRefAccess<DynamicMap, MapToolTip>("toolTip");
        private static readonly AccessTools.FieldRef<MapToolTip, MapIcon> tipIcon = AccessTools.FieldRefAccess<MapToolTip, MapIcon>("icon");
        private static readonly AccessTools.FieldRef<DynamicMap, Dictionary<Unit, UnitMapIcon>> iconLookup =
            AccessTools.FieldRefAccess<DynamicMap, Dictionary<Unit, UnitMapIcon>>("iconLookup");
        private static readonly AccessTools.FieldRef<MapToolTip, Text> infoText = AccessTools.FieldRefAccess<MapToolTip, Text>("infoText");
        private static readonly AccessTools.FieldRef<MapToolTip, Image> circle1 = AccessTools.FieldRefAccess<MapToolTip, Image>("circle1");
        private static readonly AccessTools.FieldRef<MapToolTip, Image> circle2 = AccessTools.FieldRefAccess<MapToolTip, Image>("circle2");
        private static readonly AccessTools.FieldRef<MapToolTip, Image> line1 = AccessTools.FieldRefAccess<MapToolTip, Image>("line1");
        /// <summary>Phase 23: our copies, the only tooltips the Refresh postfix touches (the game's own stays vanilla).</summary>
        private static readonly HashSet<MapToolTip> ours = new HashSet<MapToolTip>();

        private sealed class Tip
        {
            public MapToolTip ToolTip;
            public MapIcon Shown;
            /// <summary>Name and target line (ORDERS), written and placed by the mod; else the game's tooltip.</summary>
            public bool Orders;
            /// <summary>ORDERS: the aircraft and the target the line goes to (null: no line).</summary>
            public Aircraft Aircraft;
            public Unit Target;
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
            // The ORDERS labels follow their icons every frame, as the game's Refresh would; the full copies keep the
            // phase 23 look (the theme's text applier may paint over the colour after a refresh).
            foreach (Tip tip in tips.Values)
            {
                if (tip.Orders) Place(tip, map);
                else if (tip.ToolTip != null && tip.Shown != null && tip.ToolTip.gameObject.activeSelf) Tidy(tip.ToolTip, tip.Shown);
            }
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
            Dictionary<Unit, UnitMapIcon> icons = iconLookup(map);
            var keep = new HashSet<ulong>();
            if (display != Core.WingmanDisplay.Nothing)
            {
                foreach (Core.FriendEntry e in Wingmen.Online())
                {
                    UnitMapIcon icon = IconOf(e.SteamId, icons);
                    bool shows = Core.WingmanInfo.Shows(display, maximized, online: true, hasAircraftIcon: icon != null);
                    if (!shows) continue;
                    keep.Add(e.SteamId);
                    if (display == Core.WingmanDisplay.NameAndLine) ShowOrders(e.SteamId, icon, game, map);
                    else Show(e.SteamId, icon, game);
                }
            }
            foreach (KeyValuePair<ulong, Tip> kv in tips)
                if (!keep.Contains(kv.Key)) Hide(kv.Value);
            // The copy came up while the cursor was already on him (the mode left HIDE): the game's tooltip closes.
            if (game != null && game.gameObject.activeSelf && HasCopy(tipIcon(game))) game.ShowTooltip(null);
        }

        /// <summary>Whether one of our copies shows for this icon right now.</summary>
        private static bool HasCopy(MapIcon icon)
        {
            if (icon == null) return false;
            foreach (Tip tip in tips.Values)
                if (tip.Shown == icon && tip.ToolTip != null && tip.ToolTip.gameObject.activeSelf) return true;
            return false;
        }

        [HarmonyPatch(typeof(MapToolTip), nameof(MapToolTip.ShowTooltip))]
        internal static class HoverShow
        {
            /// <summary>The game's own tooltip on an icon with a copy of ours: nothing, as if no icon were hovered.</summary>
            private static void Prefix(MapToolTip __instance, ref MapIcon mapIcon)
            {
                if (mapIcon != null && !ours.Contains(__instance) && HasCopy(mapIcon)) mapIcon = null;
            }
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
            if (tip.Shown == icon && tip.ToolTip.gameObject.activeSelf && !tip.Orders) return;
            tip.Shown = icon;
            tip.Orders = false;
            // The game's own path: activates it, resets it and refreshes it for this icon; it keeps itself current.
            tip.ToolTip.ShowTooltip(icon);
        }

        /// <summary>ORDERS: the wingman's name and the line to his locked target, in the tooltip's look; the copy never refreshes itself.</summary>
        private static void ShowOrders(ulong id, UnitMapIcon icon, MapToolTip game, DynamicMap map)
        {
            if (!tips.TryGetValue(id, out Tip tip) || tip.ToolTip == null)
            {
                tip = new Tip { ToolTip = Copy(game) };
                tips[id] = tip;
            }
            MapToolTip t = tip.ToolTip;
            if (t == null) return;
            Text text = infoText(t);
            if (!tip.Orders || tip.Shown != icon || !t.gameObject.activeSelf)
            {
                // Its icon null: the game's Refresh (from onMapChanged) returns at once.
                tipIcon(t) = null;
                if (!t.gameObject.activeSelf) t.gameObject.SetActive(true);
                t.ResetAll();
                if (text != null) text.enabled = true;
                tip.Shown = icon;
                tip.Orders = true;
            }
            tip.Aircraft = icon.unit as Aircraft;
            FactionHQ hq = tip.Aircraft != null ? tip.Aircraft.NetworkHQ : null;
            // Only a target the side knows a position for, so nothing unknown is given away.
            Unit target = TargetOf(tip.Aircraft);
            tip.Target = target != null && hq != null && hq.TryGetKnownPosition(target, out _) ? target : null;
            string name = GameContext.NameOf(id) ?? "";
            if (text != null && text.text != name) text.text = name;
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
            DrawLine(tip, map);
        }

        /// <summary>The line from the wingman's icon to his target's, as long as both are on the map.</summary>
        private static void DrawLine(Tip tip, DynamicMap map)
        {
            Image line = line1(tip.ToolTip);
            if (line == null) return;
            Dictionary<Unit, UnitMapIcon> icons = iconLookup(map);
            UnitMapIcon target = null;
            bool on = tip.Target != null && icons != null && icons.TryGetValue(tip.Target, out target) && target != null;
            if (line.enabled != on) line.enabled = on;
            if (!on) return;
            Vector2 to = target.transform.localPosition - tip.Shown.transform.localPosition;
            // The copy is scaled against the zoom, so the length in icon space is scaled back up (width 1, as the game's).
            line.rectTransform.sizeDelta = new Vector2(1f, to.magnitude * map.mapImage.transform.localScale.x);
            line.rectTransform.localEulerAngles = new Vector3(0, 0, Vector2.SignedAngle(Vector2.up, to));
            line.color = LineColour(tip.Aircraft);
        }

        /// <summary>The game's colours: yellow for a jammer, red for a weapon against the surface, cyan against air, else grey.</summary>
        private static Color LineColour(Aircraft aircraft)
        {
            WeaponStation station = aircraft != null && aircraft.weaponManager != null ? aircraft.weaponManager.currentWeaponStation : null;
            WeaponInfo weapon = station != null ? station.WeaponInfo : null;
            Color c = weapon == null ? Color.grey
                : weapon.jammer ? Color.yellow
                : weapon.effectiveness.antiSurface > 0 ? Color.red
                : weapon.effectiveness.antiAir > 0 ? Color.cyan : Color.grey;
            c.a = 0.6f;
            return c;
        }

        /// <summary>The wingman's locked target, the first one alive (the one the game's line goes to), or null.</summary>
        private static Unit TargetOf(Aircraft aircraft)
        {
            List<Unit> targets = aircraft != null && aircraft.weaponManager != null ? aircraft.weaponManager.GetTargetList() : null;
            if (targets == null) return null;
            foreach (Unit u in targets) if (u != null && !u.disabled) return u;
            return null;
        }

        /// <summary>
        /// Phase 23 (Seb's first MP test), our copies only: the text in the wingman icon's current colour (the game's Refresh
        /// takes it too, the theme's text applier can paint it over), the player's name once (Core.WingmanInfo.OneName),
        /// no weapon range circles (circle1, circle2) and, since phase 29, no line to his locked target (line1).
        /// </summary>
        private static void Tidy(MapToolTip t, MapIcon icon)
        {
            Text text = infoText(t);
            if (text != null)
            {
                string one = Core.WingmanInfo.OneName(text.text);
                if (one != text.text) text.text = one;
                if (icon != null && icon.iconImage != null && text.color != icon.iconImage.color) text.color = icon.iconImage.color;
            }
            Image c1 = circle1(t), c2 = circle2(t), line = line1(t);
            if (c1 != null && c1.enabled) c1.enabled = false;
            if (c2 != null && c2.enabled) c2.enabled = false;
            if (line != null && line.enabled) line.enabled = false;
        }

        [HarmonyPatch(typeof(MapToolTip), nameof(MapToolTip.Refresh))]
        internal static class OwnCopyRefresh
        {
            /// <summary>After the game refreshed one of our copies (never the game's own tooltip): the phase 23 look.</summary>
            private static void Postfix(MapToolTip __instance, MapIcon icon)
            {
                try
                {
                    if (icon != null && ours.Contains(__instance)) Tidy(__instance, icon);
                }
                catch (Exception e)
                {
                    if (warned) return;
                    warned = true;
                    Plugin.Log.LogWarning("Wingman info: " + e.Message + "; the copies keep the game's look.");
                }
            }
        }

        private static void Hide(Tip tip)
        {
            if (tip.ToolTip == null || !tip.ToolTip.gameObject.activeSelf) return;
            tip.Shown = null;
            tip.Orders = false;
            tip.Target = null;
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
                MapToolTip tip = copy.GetComponent<MapToolTip>();
                if (tip != null) ours.Add(tip);
                return tip;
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
            ours.Clear();
        }
    }
}
