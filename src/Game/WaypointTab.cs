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
    // The "WP" tab on the map's right side panel (the lowest free button, phase 6), built like the target tab next to it
    // (a copy of MFD_SelectOptions' frame, see MfdTabs). Phase 7 (Seb, 2026-12-20): the game's own pieces (GameLook):
    // the TGT title, outlined buttons, MAP OPTIONS rows, the TGT list and rows with their selection box, and the CLEAR
    // TARGETS button for clear and DELETE.
    // Two pages:
    //  - Route: the height and arrival radius rows (GRD | 10k ... 50k ft, or 3k ... 15k m under metric units; 0.5 to
    //    3 nm), for new waypoints or, while one is selected, for that waypoint (phase 8: an own one changes, a
    //    wingman's shows read only); the waypoints ("[x] <icon> WP1   30k ft | 12.4km": the box shows or hides it on map
    //    and HUD, a click selects it and centres the map, a second click clears the selection; the current one bold
    //    with a tinted icon, the selected one outlined, done ones grey); CLEAR, SET CURRENT (the selected one) and
    //    DELETE (the selected own one, else the current own one); the route lines.
    //  - Wingmen: "Team" (pings to the whole team, or only to the selected wingmen), names on the HUD, the wingmen on
    //    the server with their colour (click the swatch: next colour) and box (whether waypoints and pings go to him,
    //    like the target tab's selection), remove, ask, and open requests with accept and decline.
    internal static class WaypointTab
    {
        private const string ShortName = "WP";
        // Phase 6 (Seb): the lowest free button.
        private static readonly int[] FreeButtons = Core.PanelButtons.Order;
        /// <summary>Rows in view; longer lists scroll (Gerry and Seb, 2026-12-20: no "+n more").</summary>
        private const int VisibleWaypointRows = 7;
        private const int VisibleWingmanRows = 7;
        private const int MaxRequestRows = 3;

        private static MFDScreen screen;
        private static VirtualMFD installedOn;
        private static bool failed;
        private static float nextCheck, nextRefresh;
        private static bool wasActive;
        private static bool themeChanged;
        private static bool showingRoute = true;
        private static readonly List<Action> refreshers = new List<Action>();
        private static GameObject routePage, wingmenPage;
        private static GameLook.LookButton routeTab, wingmenTab, clearButton, setCurrentButton, deleteButton;
        private static TextMeshProUGUI routeEmpty, wingmenEmpty, wingmenMore, requestsCaption, editCaption;
        private static TabUi.ScrollList routeList, wingmenList;
        private static float rowHeight;
        /// <summary>The current waypoint the route list last scrolled into view.</summary>
        private static (ulong sender, uint id) revealed;
        /// <summary>What DELETE removes (the selected own waypoint, else the current own one) and what SET CURRENT sets.</summary>
        private static Ping deleteTarget, setCurrentTarget;
        /// <summary>What the height and radius rows show and change (phase 8): the selected waypoint or the new ones.</summary>
        private static WaypointEditView edit = new WaypointEditView { Editable = true, Caption = "New waypoints" };
        private static readonly List<WaypointRowUi> waypointRows = new List<WaypointRowUi>();
        private static readonly List<WingmanRowUi> wingmanRows = new List<WingmanRowUi>();
        private static readonly List<RequestRowUi> requestRows = new List<RequestRowUi>();
        private static readonly ClearButton clear = new ClearButton();

        private sealed class WaypointRowUi
        {
            public GameLook.LookRow Ui;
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
            public GameLook.LookRow Ui;
            public GameLook.LookButton Remove, Ask;
            public ulong Id;
            public PlayerRowKind Kind;
        }

        private sealed class RequestRowUi
        {
            public GameObject Go;
            public TextMeshProUGUI Text;
            public GameLook.LookButton Accept, Decline;
            public ulong Id;
        }

        /// <summary>The WP screen, for the panel dump; null until installed.</summary>
        internal static MFDScreen Screen => screen;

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
                    GameLook.WatchTheme(screen.gameObject, () => themeChanged = true);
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
            if (themeChanged && screen != null)
            {
                // A theme change: the copies' appliers have painted in the game's colours; put the states back.
                themeChanged = false;
                TabUi.HarvestColors();
                nextRefresh = 0;
            }
            if (active && !wasActive) nextRefresh = 0;
            // Seb (2026-12-21): leaving the WP tab clears the selection.
            if (!active && wasActive) Waypoints.Selection.Clear();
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
                if (mfd != null)
                {
                    TryInstall(mfd);
                    RuntimeDump.PanelsBuilt();
                }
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
            edit = EditView();
            foreach (Action a in refreshers) a();
            routeTab.Set(showingRoute);
            wingmenTab.Set(!showingRoute);
            int incoming = Wingmen.Book.IncomingRequests.Count();
            wingmenTab.Text = incoming > 0 ? "WINGMEN (" + incoming + ")" : "WINGMEN";
            if (showingRoute) RefreshRoute();
            else RefreshWingmen();
        }

        /// <summary>The selected waypoint's values, or those for new waypoints (Core.WaypointEdit).</summary>
        private static WaypointEditView EditView()
        {
            Ping selected = Waypoints.Selection.Resolve(Waypoints.Listed());
            return WaypointEdit.View(selected, PingService.Self, GameContext.NameOf, TabUi.Imperial, Plugin.WaypointHeight.Value,
                Waypoints.NewRadius, Waypoints.Route);
        }

        private static void ShowPage(bool route)
        {
            showingRoute = route;
            routePage.SetActive(route);
            wingmenPage.SetActive(!route);
            Changed();
        }

        private static void Build(Transform content, MFDScreen source)
        {
            refreshers.Clear();
            waypointRows.Clear();
            wingmanRows.Clear();
            requestRows.Clear();
            GameObject root = TabUi.Root(content, "NO-Pings waypoint screen");
            GameLook.Title(root.transform, source, "WAYPOINTS");
            GameObject bar = GameLook.HRow(root.transform, "Pages", 28);
            routeTab = GameLook.Button(bar.transform, "ROUTE", 28, () => ShowPage(route: true));
            wingmenTab = GameLook.Button(bar.transform, "WINGMEN", 28, () => ShowPage(route: false));
            rowHeight = GameLook.RowHeight(26);

            // Route page
            routePage = TabUi.Column(root.transform, "Route page", 4);
            // Phase 8 (Seb, 2026-12-21): the rows show and change the selected waypoint, else the values for new ones.
            GameObject values = GameLook.Group(routePage.transform, "Waypoint values", refreshers);
            editCaption = TabUi.Label(values.transform, "", 14, 18);
            refreshers.Add(() =>
            {
                editCaption.text = edit.Caption.ToUpperInvariant();
                editCaption.color = edit.Editable ? GameLook.On : TabUi.OffColor;
            });
            // The height group, segmented like the MAP tab's ICONS row (Seb, 2026-12-20).
            GameLook.Choice(values.transform, "Height", WaypointHeights.Count, i => WaypointHeights.Label(i, TabUi.Imperial).ToUpperInvariant(),
                () => edit.HeightIndex, ChooseHeight, refreshers, Changed, editable: () => edit.Editable);
            GameLook.Choice(values.transform, "Reached within", PanelChoices.ArrivalRadii.Length, i => PanelChoices.ArrivalRadiusLabel(i, TabUi.Imperial),
                () => edit.RadiusIndex, ChooseRadius, refreshers, Changed, editable: () => edit.Editable);
            TextMeshProUGUI unitsNote = TabUi.Label(values.transform, "", 12, 16);
            unitsNote.color = TabUi.OffColor;
            refreshers.Add(() => unitsNote.text = "Heights in " + (TabUi.Imperial ? "ft" : "m") + ", GRD = on the ground. Click a row to change it.");
            routeList = GameLook.List(routePage.transform, "Waypoint list", VisibleWaypointRows, rowHeight, 4);
            revealed = default;
            routeEmpty = TabUi.Label(routePage.transform, "No waypoints. Hold the Ping modifier and right-click the map.", 14, 34);
            routeEmpty.color = TabUi.OffColor;
            // Seb (2026-12-20/21): no delete per row; SET CURRENT and DELETE act on the selection, next to the clear button.
            GameObject clearRow = GameLook.HRow(routePage.transform, "Clear", 34);
            clearButton = GameLook.ClearStyle(clearRow.transform, "CLEAR WAYPOINTS", 34, ClearClicked);
            LayoutElement clearSize = clearButton.Go.GetComponent<LayoutElement>();
            if (clearSize != null) clearSize.flexibleWidth = 1.4f;
            setCurrentButton = GameLook.Button(clearRow.transform, "SET CURRENT", 34, SetCurrentClicked);
            deleteButton = GameLook.ClearStyle(clearRow.transform, "DELETE", 34, DeleteClicked);
            GameObject routeGroup = GameLook.Group(routePage.transform, "Route group", refreshers);
            // Seb (2026-12-20): the lines between waypoints can be switched off; the markers stay.
            GameLook.Switches(routeGroup.transform, "Map", new[] { ("ROUTE LINES", Plugin.RouteLines) }, refreshers, Changed);
            TabUi.Label(routePage.transform, "Ping modifier + right click on the map: a waypoint. Box: shown on map and HUD.", 12, 18).color =
                TabUi.OffColor;

            // Wingmen page
            wingmenPage = TabUi.Column(root.transform, "Wingmen page", 4);
            GameObject team = GameLook.Group(wingmenPage.transform, "Wingmen group", refreshers);
            GameLook.Switches(team.transform, "Pings to", new[] { ("WHOLE TEAM", Plugin.ShareWithTeam) }, refreshers, Changed);
            // Phase 6 (Seb): the wingmen's names next to their aircraft on the HUD, all the time.
            GameLook.Switches(team.transform, "On the HUD", new[] { ("WINGMAN NAMES", Plugin.WingmanNames) }, refreshers, Changed);
            TabUi.Label(wingmenPage.transform, "Swatch: click for the next colour. Box: the wingman gets your waypoints (and your " +
                                               "pings with WHOLE TEAM off).", 12, 30).color = TabUi.OffColor;
            wingmenList = GameLook.List(wingmenPage.transform, "Wingman list", VisibleWingmanRows, rowHeight, 4);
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
            var r = new WaypointRowUi();
            r.Ui = GameLook.Row(parent, "Waypoint row " + index, withBox: true, () =>
            {
                if (r.Waypoint == null) return;
                // Seb (2026-12-21): a click selects (and centres the map); a click on the selected row clears it.
                if (Waypoints.Selection.Click(r.Waypoint)) SettingsTab.CentreMapOn(r.Waypoint);
                Changed();
            }, rowHeight);
            r.Ui.Name.overflowMode = TextOverflowModes.Ellipsis;
            // The selection box: shown on map and HUD (Seb, 2026-12-20: the TGT row's box and checkmark).
            GameLook.ClickOn(r.Ui.Box, () =>
            {
                if (r.Waypoint == null) return;
                Waypoints.Route.SetVisible(r.Waypoint, Waypoints.Route.IsHidden(r.Waypoint));
                Changed();
            });
            r.Ui.Go.SetActive(false);
            return r;
        }

        private static WingmanRowUi WingmanRowFor(Transform parent, int index)
        {
            var r = new WingmanRowUi();
            Action toggle = () =>
            {
                if (r.Id == 0 || r.Kind != PlayerRowKind.Wingman) return;
                FriendEntry e = Wingmen.Book.Get(r.Id);
                if (e != null) Wingmen.SetSelected(r.Id, !e.Selected);
                Changed();
            };
            r.Ui = GameLook.Row(parent, "Wingman row " + index, withBox: true, toggle, rowHeight);
            r.Ui.Name.overflowMode = TextOverflowModes.Ellipsis;
            GameLook.ClickOn(r.Ui.Box, toggle);
            // The colour swatch is the row's icon; a click on it picks the next colour.
            GameLook.ClickOn(r.Ui.Icon, () =>
            {
                if (r.Id == 0) return;
                Wingmen.NextColour(r.Id);
                Changed();
            });
            r.Remove = r.Ui.AddButton("REMOVE", 56, () =>
            {
                if (r.Id == 0 || r.Kind != PlayerRowKind.Wingman) return;
                string name = GameContext.NameOf(r.Id);
                Wingmen.Remove(r.Id);
                Wingmen.Message(name + " is no longer your wingman.");
                Changed();
            });
            // A teammate with the mod who is not a wingman yet: ask him from here, as Mod+Select on him does.
            r.Ask = r.Ui.AddButton("ASK", 56, () =>
            {
                if (r.Id != 0 && r.Kind == PlayerRowKind.Teammate) Wingmen.Ask(r.Id);
                Changed();
            });
            r.Ui.Go.SetActive(false);
            return r;
        }

        private static RequestRowUi RequestRowFor(Transform parent, int index)
        {
            GameObject go = GameLook.HRow(parent, "Request row " + index, 26);
            var r = new RequestRowUi { Go = go };
            r.Text = Ui.Text(go.transform, "Text", 14, TextAlignmentOptions.MidlineLeft, outline: false);
            r.Text.overflowMode = TextOverflowModes.Ellipsis;
            LayoutElement le = r.Text.gameObject.AddComponent<LayoutElement>();
            le.minWidth = le.preferredWidth = 0;
            le.flexibleWidth = 3;
            // Outlined buttons (Seb, 2026-12-20): accept green, decline red.
            r.Accept = GameLook.Button(go.transform, "ACCEPT", 24, () =>
            {
                if (r.Id != 0) Wingmen.Accept(r.Id);
                Changed();
            });
            r.Decline = GameLook.Button(go.transform, "DECLINE", 24, () =>
            {
                if (r.Id != 0) Wingmen.Decline(r.Id);
                Changed();
            });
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

        /// <summary>Seb (2026-12-21): DELETE removes the selected waypoint, else the current one; own waypoints only.</summary>
        private static void DeleteClicked()
        {
            Ping target = deleteTarget;
            if (target != null && Waypoints.Delete(target))
            {
                Sounds.Play(PingSound.UnpingLast);
                if (Waypoints.Selection.IsSelected(target)) Waypoints.Selection.Clear();
            }
            Changed();
        }

        /// <summary>Seb (2026-12-21): SET CURRENT makes the selected waypoint its route's current one.</summary>
        private static void SetCurrentClicked()
        {
            if (setCurrentTarget != null) Waypoints.MakeCurrent(setCurrentTarget);
            Changed();
        }

        /// <summary>A height button: the selected own waypoint's height (sent again), else the height for new waypoints.</summary>
        private static void ChooseHeight(int index)
        {
            if (edit.Target == null) Plugin.WaypointHeight.Value = index;
            else Waypoints.SetHeight(edit.Target, index);
        }

        /// <summary>A radius button: the selected own waypoint's radius (its own line), else the radius for new waypoints.</summary>
        private static void ChooseRadius(int index)
        {
            double metres = PanelChoices.ArrivalRadii[index];
            if (edit.Target == null) Plugin.ArrivalRadius.Value = (float)metres;
            else Waypoints.SetRadius(edit.Target, metres);
        }

        private static void RefreshClear()
        {
            (int done, int total) = Waypoints.OwnCounts();
            float now = Time.unscaledTime;
            ClearButtonMode mode = clear.Mode(done, total, now);
            clearButton.Text = clear.Label(done, total, now).ToUpperInvariant();
            // The game's clear button: red with something to clear, grey without; the armed "clear all" in the warning yellow.
            clearButton.Paint(mode == ClearButtonMode.Disabled ? GameLook.Idle : mode == ClearButtonMode.ConfirmAll ? GameLook.Warning : GameLook.Alert);
            deleteButton.Paint(deleteTarget != null ? GameLook.Alert : GameLook.Idle);
            setCurrentButton.Set(setCurrentTarget != null);
        }

        private static void RefreshRoute()
        {
            bool imperial = TabUi.Imperial;
            bool haveViewer = GameContext.TryViewerPosition(out GlobalPosition viewer);
            List<WaypointRow> rows = WaypointList.Rows(Waypoints.Listed(), Waypoints.Route, PingService.Self, GameContext.NameOf,
                haveViewer ? ((double)viewer.x, (double)viewer.z) : ((double, double)?)null, TabUi.DistanceText,
                a => WaypointHeights.ShortLabel(a, imperial) ?? TabUi.AltitudeText(a ?? 0),
                p => { GlobalPosition at = PingPositions.Map(p); return (at.x, at.z); });
            while (waypointRows.Count < rows.Count) waypointRows.Add(WaypointRowFor(routeList.Content, waypointRows.Count));
            Sprite waypointIcon = WaypointMap.WaypointSprite != null ? WaypointMap.WaypointSprite : Ui.Diamond;
            for (int i = 0; i < waypointRows.Count; i++)
            {
                WaypointRowUi r = waypointRows[i];
                bool used = i < rows.Count;
                if (r.Ui.Go.activeSelf != used) r.Ui.Go.SetActive(used);
                if (!used)
                {
                    r.Waypoint = null;
                    continue;
                }
                WaypointRow row = rows[i];
                r.Waypoint = row.Waypoint;
                Color owner = Wingmen.ColourOf(row.Waypoint.Sender);
                Color text = row.Done || row.Hidden ? TabUi.OffColor : owner;
                r.Ui.Icon.sprite = waypointIcon;
                r.Ui.Icon.preserveAspect = true;
                // The current one: its icon in the game's colour for a selected friendly icon, the row tinted.
                r.Ui.Icon.color = row.Current ? GameLook.Selected : text;
                r.Ui.Name.text = row.Title;
                r.Ui.Name.color = text;
                r.Ui.Right.text = row.Height + " | " + (row.Done ? "done" : row.Range);
                r.Ui.Right.color = text;
                r.Ui.SetBox(!row.Hidden);
                r.Ui.SetCurrent(row.Current);
                r.Ui.SetSelected(Waypoints.Selection.IsSelected(row.Waypoint));
            }
            WaypointRow currentOwnRow = rows.Find(w => w.Current && w.Own);
            Ping selected = edit.Target;
            deleteTarget = WaypointEdit.DeleteTarget(selected, currentOwnRow?.Waypoint, PingService.Self);
            setCurrentTarget = selected != null
                ? WaypointEdit.SetCurrentTarget(selected, Waypoints.Route.Current(Waypoints.Listed(), selected.Sender))
                : null;
            routeEmpty.gameObject.SetActive(rows.Count == 0);
            RefreshClear();
            routeList.Fit(rows.Count);
            // A new current waypoint (reached, clicked, placed) scrolls into view; otherwise the list stays where it was.
            int currentIndex = rows.FindIndex(w => w.Current);
            var key = currentIndex >= 0 ? (rows[currentIndex].Waypoint.Sender, rows[currentIndex].Waypoint.Id) : default;
            if (key != revealed)
            {
                revealed = key;
                if (currentIndex >= 0) routeList.Reveal(currentIndex);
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
                if (r.Ui.Go.activeSelf != used) r.Ui.Go.SetActive(used);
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
                r.Ui.Name.text = kind == PlayerRowKind.You ? "You" : GameContext.NameOf(id) + (kind == PlayerRowKind.Teammate ? "  (not a wingman)" : "");
                r.Ui.Name.color = kind == PlayerRowKind.Wingman && !selected || kind == PlayerRowKind.Teammate ? TabUi.OffColor : Color.white;
                r.Ui.Right.text = "";
                r.Ui.ShowBox(kind == PlayerRowKind.Wingman);
                r.Ui.SetBox(selected);
                r.Ui.Icon.sprite = Ui.Swatch;
                r.Ui.Icon.preserveAspect = true;
                r.Ui.Icon.color = Wingmen.ColourOf(id);
                if (r.Remove.Go.activeSelf != (kind == PlayerRowKind.Wingman)) r.Remove.Go.SetActive(kind == PlayerRowKind.Wingman);
                if (r.Ask.Go.activeSelf != (kind == PlayerRowKind.Teammate)) r.Ask.Go.SetActive(kind == PlayerRowKind.Teammate);
                r.Remove.Paint(GameLook.Alert);
                r.Ask.Set(true);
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
                if (r.Accept.Go.activeSelf != incoming) r.Accept.Go.SetActive(incoming);
                if (r.Decline.Go.activeSelf != incoming) r.Decline.Go.SetActive(incoming);
                r.Accept.Paint(GameLook.On);
                r.Decline.Paint(GameLook.Alert);
            }
        }
    }
}
