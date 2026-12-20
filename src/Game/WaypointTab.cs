using System;
using System.Collections.Generic;
using System.Linq;
using NOPings.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using Ping = NOPings.Core.Ping;

namespace NOPings.Game
{
    // The "WP" tab on the map's right side panel, the 4th button directly under MIS (plan decision 19), built like the
    // target tab next to it (a copy of MFD_SelectOptions' frame, see MfdTabs; lists with a check box per row).
    // Two pages:
    //  - Route: the height for new waypoints (GRD | 10k ... 50k ft, or 3k ... 15k m under metric units; 30k ft
    //    default), the waypoints ("[x] WP1  30k ft  12.4km  [delete]": the check box shows or hides it on map and HUD,
    //    a click on the row makes it current and centres the map on it, delete on own rows; the current one
    //    highlighted, done ones grey), the clear button, the arrival radius and the route-line switch.
    //  - Wingmen: "Team" (pings to the whole team, or only to the selected wingmen), the wingmen on the server with
    //    their colour (click: next colour) and check box (whether waypoints and pings go to him, like the target tab's
    //    selection), remove, and open requests with accept and decline.
    internal static class WaypointTab
    {
        private const string ShortName = "WP";
        private static readonly int[] FreeButtons = { 3 };
        /// <summary>Rows in view; longer lists scroll (Gerry and Seb, 2026-12-20: no "+n more").</summary>
        private const int VisibleWaypointRows = 7;
        private const int VisibleWingmanRows = 7;
        private const int MaxRequestRows = 3;

        private static MFDScreen screen;
        private static VirtualMFD installedOn;
        private static bool failed;
        private static float nextCheck, nextRefresh;
        private static bool wasActive;
        private static bool showingRoute = true;
        private static readonly List<Action> refreshers = new List<Action>();
        private static GameObject routePage, wingmenPage;
        private static (Image bg, TextMeshProUGUI text) routeTab, wingmenTab;
        private static readonly List<(Image bg, TextMeshProUGUI text)> heightButtons = new List<(Image, TextMeshProUGUI)>();
        private static TextMeshProUGUI heightCaption, routeEmpty, wingmenEmpty, wingmenMore, requestsCaption;
        private static TabUi.ScrollList routeList, wingmenList;
        /// <summary>The current waypoint the route list last scrolled into view.</summary>
        private static (ulong sender, uint id) revealed;
        private static readonly List<WaypointRowUi> waypointRows = new List<WaypointRowUi>();
        private static readonly List<WingmanRowUi> wingmanRows = new List<WingmanRowUi>();
        private static readonly List<RequestRowUi> requestRows = new List<RequestRowUi>();
        private static readonly ClearButton clear = new ClearButton();
        private static (Image bg, TextMeshProUGUI text) clearButton;

        private sealed class WaypointRowUi
        {
            public GameObject Go;
            public Image Bg, Box, Remove;
            public TextMeshProUGUI Name, Height, Range;
            public Ping Waypoint;
        }

        /// <summary>A row of the Wingmen page: you (your own colour), a wingman, or a modded teammate who is not one yet.</summary>
        private enum PlayerRowKind
        {
            You,
            Wingman,
            Teammate,
        }

        private sealed class WingmanRowUi
        {
            public GameObject Go;
            public Image Box, Swatch, Remove;
            public TextMeshProUGUI Name;
            public GameObject Ask;
            public ulong Id;
            public PlayerRowKind Kind;
        }

        private sealed class RequestRowUi
        {
            public GameObject Go;
            public TextMeshProUGUI Text;
            public GameObject Accept, Decline;
            public ulong Id;
        }

        internal static void TryInstall(VirtualMFD mfd)
        {
            if (mfd == null || (installedOn == mfd && screen != null)) return;
            try
            {
                screen = MfdTabs.Install(mfd, right: true, FreeButtons, ShortName, s => MfdTabs.Find(s, "MFD_SelectOptions", "TGT"), Build, "Waypoint tab");
                if (screen == null) failed = true;
                else
                {
                    installedOn = mfd;
                    Refresh();
                }
            }
            catch (Exception e)
            {
                failed = true;
                Plugin.Log.LogError("Waypoint tab not installed: " + e);
            }
        }

        internal static void Tick()
        {
            bool active = screen != null && screen.isActive;
            if (active && !wasActive) nextRefresh = 0;
            wasActive = active;
            if (active && Time.unscaledTime >= nextRefresh)
            {
                nextRefresh = Time.unscaledTime + 0.4f;
                Refresh();
            }
            if (Time.unscaledTime < nextCheck) return;
            nextCheck = Time.unscaledTime + 1f;
            if (screen == null && !failed && DynamicMap.mapMaximized)
            {
                VirtualMFD mfd = Object.FindObjectOfType<VirtualMFD>();
                if (mfd != null) TryInstall(mfd);
            }
        }

        /// <summary>Something changed by a click: show it now.</summary>
        private static void Changed()
        {
            nextRefresh = 0;
            Refresh();
        }

        private static void Refresh()
        {
            if (routePage == null) return;
            foreach (Action a in refreshers) a();
            TabUi.Highlight(routeTab, showingRoute);
            TabUi.Highlight(wingmenTab, !showingRoute);
            int incoming = Wingmen.Book.IncomingRequests.Count();
            wingmenTab.text.text = incoming > 0 ? "WINGMEN (" + incoming + ")" : "WINGMEN";
            if (showingRoute) RefreshRoute();
            else RefreshWingmen();
        }

        private static void ShowPage(bool route)
        {
            showingRoute = route;
            routePage.SetActive(route);
            wingmenPage.SetActive(!route);
            Changed();
        }

        private static void Build(Transform content)
        {
            refreshers.Clear();
            heightButtons.Clear();
            waypointRows.Clear();
            wingmanRows.Clear();
            requestRows.Clear();
            GameObject root = TabUi.Root(content, "NO-Pings waypoint screen");
            TabUi.Label(root.transform, "WAYPOINTS", 20, 26);
            GameObject bar = TabUi.ButtonBar(root.transform, "Pages", 30);
            routeTab = TabUi.BarButton(bar.transform, "ROUTE", 30, 15, () => ShowPage(route: true));
            wingmenTab = TabUi.BarButton(bar.transform, "WINGMEN", 30, 15, () => ShowPage(route: false));

            // Route page
            routePage = TabUi.Column(root.transform, "Route page", 4);
            heightCaption = TabUi.Label(routePage.transform, "", 14, 18);
            heightCaption.color = TabUi.OffColor;
            GameObject heights = TabUi.ButtonBar(routePage.transform, "Heights", 28);
            for (int i = 0; i < WaypointHeights.Count; i++)
            {
                int index = i;
                heightButtons.Add(TabUi.BarButton(heights.transform, WaypointHeights.Labels[i], 28, 14, () =>
                {
                    Plugin.WaypointHeight.Value = index;
                    Changed();
                }));
            }
            routeList = TabUi.ScrollingList(routePage.transform, "Waypoint list", VisibleWaypointRows, 26, 4);
            revealed = default;
            routeEmpty = TabUi.Label(routePage.transform, "No waypoints. Hold the Ping modifier and right-click the map.", 14, 34);
            routeEmpty.color = TabUi.OffColor;
            GameObject clearBar = TabUi.ButtonBar(routePage.transform, "Clear", 28);
            clearButton = TabUi.BarButton(clearBar.transform, "Clear waypoints", 28, 14, ClearClicked);
            TabUi.Stepper(routePage.transform, "Reached within", Stepper.ArrivalRadii, () => Plugin.ArrivalRadius.Value,
                v => Plugin.ArrivalRadius.Value = (float)v, v => TabUi.DistanceText(v), refreshers, Changed);
            // Seb (2026-12-20): the lines between waypoints can be switched off; the markers stay.
            TabUi.Toggle(routePage.transform, "Route lines", Plugin.RouteLines, refreshers, Changed);
            TabUi.Label(routePage.transform, "Ping modifier + right click on the map: a waypoint. On your aircraft: follow me.", 12, 18).color =
                TabUi.OffColor;

            // Wingmen page
            wingmenPage = TabUi.Column(root.transform, "Wingmen page", 4);
            TabUi.Toggle(wingmenPage.transform, "Pings to the whole team", Plugin.ShareWithTeam, refreshers, Changed);
            // The wingman info switch lives on the game's MAP tab; here only while it could not be put there.
            GameObject infoRow = null;
            TabUi.Toggle(wingmenPage.transform, "Display wingman info", Plugin.WingmanInfo, refreshers, () =>
            {
                WingmanTips.Refresh();
                Changed();
            });
            infoRow = wingmenPage.transform.GetChild(wingmenPage.transform.childCount - 1).gameObject;
            refreshers.Add(() =>
            {
                bool show = !MapOptionsToggle.Installed;
                if (infoRow.activeSelf != show) infoRow.SetActive(show);
            });
            TabUi.Label(wingmenPage.transform, "Colour swatch: click for the next colour. Box: the wingman gets your waypoints (and your " +
                                               "pings with Team off).", 13, 32).color = TabUi.OffColor;
            wingmenList = TabUi.ScrollingList(wingmenPage.transform, "Wingman list", VisibleWingmanRows, 26, 4);
            wingmenEmpty = TabUi.Label(wingmenPage.transform, "No other player with NO-Pings on your side.", 14, 20);
            wingmenEmpty.color = TabUi.OffColor;
            wingmenMore = TabUi.Label(wingmenPage.transform, "", 13, 18);
            wingmenMore.color = TabUi.OffColor;
            requestsCaption = TabUi.Label(wingmenPage.transform, "Requests", 14, 18);
            requestsCaption.color = TabUi.OffColor;
            for (int i = 0; i < MaxRequestRows; i++) requestRows.Add(RequestRowFor(wingmenPage.transform, i));
            TabUi.Label(wingmenPage.transform, "Ping modifier + Select (or left click) on a friendly player who runs NO-Pings asks him " +
                                               "to be your wingman.", 12, 32).color = TabUi.OffColor;

            showingRoute = true;
            wingmenPage.SetActive(false);
        }

        private static WaypointRowUi WaypointRowFor(Transform parent, int index)
        {
            GameObject go = TabUi.Bar(parent, "Waypoint row " + index, 26);
            var r = new WaypointRowUi { Go = go, Bg = go.GetComponent<Image>() };
            go.AddComponent<TabUi.ClickRow>().OnClick = () =>
            {
                if (r.Waypoint == null) return;
                if (r.Waypoint.Kind == PingKind.Waypoint) Waypoints.Route.MakeCurrent(r.Waypoint);
                SettingsTab.CentreMapOn(r.Waypoint);
                Changed();
            };
            r.Box = TabUi.IconButton(go.transform, "Box", Ui.BoxChecked, 0, () =>
            {
                if (r.Waypoint == null) return;
                Waypoints.Route.SetVisible(r.Waypoint, Waypoints.Route.IsHidden(r.Waypoint));
                Changed();
            });
            TabUi.Place(r.Box.rectTransform, 0, 0, 4, 24);
            r.Name = Ui.Text(go.transform, "Name", 14, TextAlignmentOptions.MidlineLeft, outline: false);
            r.Name.overflowMode = TextOverflowModes.Ellipsis;
            TabUi.Place(r.Name.rectTransform, 0, 0.45f, 28, 0);
            r.Height = Ui.Text(go.transform, "Height", 14, TextAlignmentOptions.MidlineRight, outline: false);
            TabUi.Place(r.Height.rectTransform, 0.45f, 0.66f, 0, 0);
            r.Range = Ui.Text(go.transform, "Range", 14, TextAlignmentOptions.MidlineRight, outline: false);
            TabUi.Place(r.Range.rectTransform, 0.66f, 1, 0, -28);
            r.Remove = TabUi.IconButton(go.transform, "Delete", Ui.Cross, 0, () =>
            {
                if (r.Waypoint != null && Waypoints.Delete(r.Waypoint)) Sounds.Play(PingSound.UnpingLast);
                Changed();
            });
            TabUi.Place(r.Remove.rectTransform, 1, 1, -24, -4);
            go.SetActive(false);
            return r;
        }

        private static WingmanRowUi WingmanRowFor(Transform parent, int index)
        {
            GameObject go = TabUi.Bar(parent, "Wingman row " + index, 26);
            var r = new WingmanRowUi { Go = go };
            Action toggle = () =>
            {
                if (r.Id == 0 || r.Kind != PlayerRowKind.Wingman) return;
                FriendEntry e = Wingmen.Book.Get(r.Id);
                if (e != null) Wingmen.SetSelected(r.Id, !e.Selected);
                Changed();
            };
            go.AddComponent<TabUi.ClickRow>().OnClick = toggle;
            r.Box = TabUi.IconButton(go.transform, "Box", Ui.BoxChecked, 0, toggle);
            TabUi.Place(r.Box.rectTransform, 0, 0, 4, 24);
            r.Swatch = TabUi.IconButton(go.transform, "Colour", Ui.Swatch, 0, () =>
            {
                if (r.Id == 0) return;
                Wingmen.NextColour(r.Id);
                Changed();
            });
            TabUi.Place(r.Swatch.rectTransform, 0, 0, 28, 48);
            r.Name = Ui.Text(go.transform, "Name", 14, TextAlignmentOptions.MidlineLeft, outline: false);
            r.Name.overflowMode = TextOverflowModes.Ellipsis;
            TabUi.Place(r.Name.rectTransform, 0, 1, 54, -30);
            Image remove = TabUi.IconButton(go.transform, "Remove", Ui.Cross, 0, () =>
            {
                if (r.Id == 0 || r.Kind != PlayerRowKind.Wingman) return;
                string name = GameContext.NameOf(r.Id);
                Wingmen.Remove(r.Id);
                Wingmen.Message(name + " is no longer your wingman.");
                Changed();
            });
            TabUi.Place(remove.rectTransform, 1, 1, -24, -4);
            r.Remove = remove;
            // A teammate with the mod who is not a wingman yet: ask him from here, as Mod+Select on him does.
            GameObject askBar = TabUi.ButtonBar(go.transform, "Ask", 20);
            Destroy<LayoutElement>(askBar);
            TabUi.Place((RectTransform)askBar.transform, 1, 1, -54, -4);
            (Image bg, TextMeshProUGUI text) ask = TabUi.BarButton(askBar.transform, "ASK", 20, 12, () =>
            {
                if (r.Id != 0 && r.Kind == PlayerRowKind.Teammate) Wingmen.Ask(r.Id);
                Changed();
            });
            TabUi.Highlight(ask, false);
            r.Ask = askBar;
            go.SetActive(false);
            return r;
        }

        private static RequestRowUi RequestRowFor(Transform parent, int index)
        {
            GameObject go = TabUi.Bar(parent, "Request row " + index, 26);
            var r = new RequestRowUi { Go = go };
            r.Text = Ui.Text(go.transform, "Text", 14, TextAlignmentOptions.MidlineLeft, outline: false);
            r.Text.overflowMode = TextOverflowModes.Ellipsis;
            TabUi.Place(r.Text.rectTransform, 0, 0.56f, 8, 0);
            GameObject buttons = TabUi.ButtonBar(go.transform, "Answer", 22);
            Destroy<LayoutElement>(buttons);
            TabUi.Place((RectTransform)buttons.transform, 0.56f, 1, 2, -2);
            (Image bg, TextMeshProUGUI text) accept = TabUi.BarButton(buttons.transform, "ACCEPT", 20, 12, () =>
            {
                if (r.Id != 0) Wingmen.Accept(r.Id);
                Changed();
            });
            (Image bg, TextMeshProUGUI text) decline = TabUi.BarButton(buttons.transform, "DECLINE", 20, 12, () =>
            {
                if (r.Id != 0) Wingmen.Decline(r.Id);
                Changed();
            });
            TabUi.Highlight(accept, true);
            TabUi.Highlight(decline, false);
            r.Accept = accept.bg.gameObject;
            r.Decline = decline.bg.gameObject;
            go.SetActive(false);
            return r;
        }

        /// <summary>
        /// Gerry (2026-12-20): with done waypoints one click removes the own done ones (the game's deselect sound); without,
        /// a second click within 3 s removes all own waypoints (deselect-all); without own waypoints it does nothing.
        /// </summary>
        private static void ClearClicked()
        {
            (int done, int total) = Waypoints.OwnCounts();
            switch (clear.Click(done, total, Time.unscaledTime))
            {
                case ClearClick.RemoveDone:
                    if (Waypoints.RemoveDone() > 0) Sounds.Play(PingSound.UnpingLast);
                    break;
                case ClearClick.RemoveAll:
                    if (Waypoints.RemoveAllOwn() > 0) Sounds.Play(PingSound.ClearAll);
                    break;
            }
            Changed();
        }

        private static void RefreshClear()
        {
            (int done, int total) = Waypoints.OwnCounts();
            float now = Time.unscaledTime;
            ClearButtonMode mode = clear.Mode(done, total, now);
            clearButton.text.text = clear.Label(done, total, now);
            TabUi.Highlight(clearButton, mode == ClearButtonMode.ConfirmAll);
            if (mode == ClearButtonMode.Disabled)
            {
                clearButton.bg.color = new Color(0, 0, 0, 0.25f);
                clearButton.text.color = new Color(TabUi.OffColor.r, TabUi.OffColor.g, TabUi.OffColor.b, 0.6f);
            }
            else if (mode != ClearButtonMode.ConfirmAll) clearButton.text.color = Color.white;
        }

        private static void Destroy<T>(GameObject go) where T : Component
        {
            T c = go.GetComponent<T>();
            if (c != null) Object.DestroyImmediate(c);
        }

        private static void RefreshRoute()
        {
            bool imperial = TabUi.Imperial;
            heightCaption.text = "Height of new waypoints (" + (imperial ? "ft" : "m") + ", GRD = ground)";
            int chosen = WaypointHeights.Clamp(Plugin.WaypointHeight.Value);
            for (int i = 0; i < heightButtons.Count; i++)
            {
                heightButtons[i].text.text = WaypointHeights.Label(i, imperial);
                TabUi.Highlight(heightButtons[i], i == chosen);
            }

            bool haveViewer = GameContext.TryViewerPosition(out GlobalPosition viewer);
            List<WaypointRow> rows = WaypointList.Rows(Waypoints.Listed(), Waypoints.Route, PingService.Self, GameContext.NameOf,
                haveViewer ? ((double)viewer.x, (double)viewer.z) : ((double, double)?)null, TabUi.DistanceText,
                a => WaypointHeights.ShortLabel(a, imperial) ?? TabUi.AltitudeText(a ?? 0),
                p => { GlobalPosition at = PingPositions.Map(p); return (at.x, at.z); });
            while (waypointRows.Count < rows.Count) waypointRows.Add(WaypointRowFor(routeList.Content, waypointRows.Count));
            for (int i = 0; i < waypointRows.Count; i++)
            {
                WaypointRowUi r = waypointRows[i];
                bool used = i < rows.Count;
                if (r.Go.activeSelf != used) r.Go.SetActive(used);
                if (!used)
                {
                    r.Waypoint = null;
                    continue;
                }
                WaypointRow row = rows[i];
                r.Waypoint = row.Waypoint;
                Color owner = Wingmen.ColourOf(row.Waypoint.Sender);
                Color text = row.Done || row.Hidden ? TabUi.OffColor : owner;
                r.Name.text = row.Title;
                r.Name.color = text;
                r.Name.fontStyle = row.Current ? FontStyles.Bold : FontStyles.Normal;
                r.Height.text = row.Height;
                r.Height.color = text;
                r.Range.text = row.Done ? "done" : row.Range;
                r.Range.color = text;
                r.Box.sprite = row.Hidden ? Ui.Box : Ui.BoxChecked;
                r.Box.color = row.Hidden ? TabUi.OffColor : TabUi.OnColor;
                r.Bg.color = row.Current ? new Color(TabUi.OnColor.r, TabUi.OnColor.g, TabUi.OnColor.b, 0.22f) : TabUi.BarColor;
                if (r.Remove.gameObject.activeSelf != row.Own) r.Remove.gameObject.SetActive(row.Own);
            }
            routeEmpty.gameObject.SetActive(rows.Count == 0);
            RefreshClear();
            routeList.Fit(rows.Count);
            // A new current waypoint (reached, clicked, placed) scrolls into view; otherwise the list stays where it was.
            int current = rows.FindIndex(w => w.Current);
            var key = current >= 0 ? (rows[current].Waypoint.Sender, rows[current].Waypoint.Id) : default;
            if (key != revealed)
            {
                revealed = key;
                if (current >= 0) routeList.Reveal(current);
            }
        }

        private static void RefreshWingmen()
        {
            List<FriendEntry> online = Wingmen.Online();
            // You first (your own colour), then the wingmen on the server, then the other teammates with the mod.
            var players = new List<(ulong id, PlayerRowKind kind)>();
            if (PingService.Self != 0) players.Add((PingService.Self, PlayerRowKind.You));
            players.AddRange(online.Select(e => (e.SteamId, PlayerRowKind.Wingman)));
            players.AddRange(Wingmen.OtherModdedTeammates().Select(id => (id, PlayerRowKind.Teammate)));
            while (wingmanRows.Count < players.Count) wingmanRows.Add(WingmanRowFor(wingmenList.Content, wingmanRows.Count));
            for (int i = 0; i < wingmanRows.Count; i++)
            {
                WingmanRowUi r = wingmanRows[i];
                bool used = i < players.Count;
                if (r.Go.activeSelf != used) r.Go.SetActive(used);
                if (!used)
                {
                    r.Id = 0;
                    continue;
                }
                (ulong id, PlayerRowKind kind) = players[i];
                r.Id = id;
                r.Kind = kind;
                FriendEntry e = kind == PlayerRowKind.Wingman ? Wingmen.Book.Get(id) : null;
                bool selected = e != null && e.Selected;
                r.Name.text = kind == PlayerRowKind.You ? "You" : GameContext.NameOf(id) + (kind == PlayerRowKind.Teammate ? "  (not a wingman)" : "");
                r.Name.color = kind == PlayerRowKind.Wingman && !selected || kind == PlayerRowKind.Teammate ? TabUi.OffColor : Color.white;
                r.Box.enabled = kind == PlayerRowKind.Wingman;
                r.Box.sprite = selected ? Ui.BoxChecked : Ui.Box;
                r.Box.color = selected ? TabUi.OnColor : TabUi.OffColor;
                r.Swatch.color = Wingmen.ColourOf(id);
                if (r.Remove.gameObject.activeSelf != (kind == PlayerRowKind.Wingman)) r.Remove.gameObject.SetActive(kind == PlayerRowKind.Wingman);
                if (r.Ask.activeSelf != (kind == PlayerRowKind.Teammate)) r.Ask.SetActive(kind == PlayerRowKind.Teammate);
            }
            int offline = Wingmen.Book.Friends.Count() - online.Count;
            wingmenEmpty.gameObject.SetActive(players.Count <= 1);
            wingmenList.Fit(players.Count);
            wingmenMore.gameObject.SetActive(offline > 0);
            if (offline > 0) wingmenMore.text = offline + " not on this server";

            var requests = Wingmen.Book.IncomingRequests.Select(e => (e.SteamId, incoming: true))
                .Concat(Wingmen.Book.OutgoingRequests.Select(e => (e.SteamId, incoming: false))).ToList();
            requestsCaption.gameObject.SetActive(requests.Count > 0);
            for (int i = 0; i < requestRows.Count; i++)
            {
                RequestRowUi r = requestRows[i];
                bool used = i < requests.Count;
                if (r.Go.activeSelf != used) r.Go.SetActive(used);
                if (!used)
                {
                    r.Id = 0;
                    continue;
                }
                (ulong id, bool incoming) = requests[i];
                r.Id = id;
                r.Text.text = incoming ? GameContext.NameOf(id) + " asks" : "Waiting for " + GameContext.NameOf(id);
                r.Text.color = incoming ? Color.white : TabUi.OffColor;
                if (r.Accept.activeSelf != incoming) r.Accept.SetActive(incoming);
                if (r.Decline.activeSelf != incoming) r.Decline.SetActive(incoming);
            }
        }
    }
}
