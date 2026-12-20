using System;
using System.Linq;
using System.Collections.Generic;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace NOPings.Game
{
    // The "PNG" tab on the map's left side panel (first free button, index 3-5; a copy of the HUD tab, see MfdTabs). The
    // bottom-right and 4th right buttons stay free for the game; the WP pane takes the 4th right one (WaypointTab).
    // Two pages (Gerry, 2026-12-20): "Pings", shown whenever the screen opens, lists the active pings (kind, sender,
    // distance, time left; a click centres the map on it with DynamicMap.SetMapTarget, as the game's own objective and
    // unit group lists do; own pings have a remove button); "Settings" holds what shows, the fade of unseen enemies and
    // its time, the lifetimes, the pings per player and the sounds. The keys are in the game's controls settings (RewiredActions).
    internal static class SettingsTab
    {
        private const string ShortName = "PNG";
        // Phase 6 (Seb): the lowest free button.
        private static readonly int[] FreeButtons = Core.PanelButtons.Order;
        /// <summary>Rows in view; a longer list scrolls (Gerry and Seb, 2026-12-20: no "+n more").</summary>
        private const int VisibleRows = 8;

        private static MFDScreen screen;
        private static VirtualMFD installedOn;
        private static bool failed;
        private static float nextCheck;
        private static readonly List<Action> refreshers = new List<Action>();
        private static TextMeshProUGUI statusText, emptyText;
        private static TabUi.ScrollList pingList;
        private static GameObject pingsPage, settingsPage;
        private static (Image bg, TextMeshProUGUI text) pingsTab, settingsTab;
        private static bool showingPings = true;
        private static bool wasActive;
        private static int listedRevision = -1;
        private static float nextListRefresh;
        private static readonly List<PingListRow> rows = new List<PingListRow>();

        private sealed class PingListRow
        {
            public GameObject Go;
            public Image Shape;
            public TextMeshProUGUI Who, Distance, Left;
            public GameObject Remove;
            public NOPings.Core.Ping Ping;
        }

        [HarmonyPatch(typeof(VirtualMFD), "Start")]
        internal static class StartPatch
        {
            private static void Postfix(VirtualMFD __instance)
            {
                TryInstall(__instance);
                WaypointTab.TryInstall(__instance);
            }
        }

        /// <summary>Installs the tab if the panel came up without it (mod loaded late), and keeps its content current.</summary>
        internal static void Tick()
        {
            bool active = screen != null && screen.isActive;
            if (active && !wasActive)
            {
                // The Pings page whenever the screen opens.
                ShowPage(pings: true);
                listedRevision = -1;
            }
            wasActive = active;
            if (active && showingPings && (listedRevision != PingService.Book.Revision || Time.unscaledTime >= nextListRefresh))
            {
                nextListRefresh = Time.unscaledTime + 0.5f;
                listedRevision = PingService.Book.Revision;
                RefreshList();
            }
            if (Time.unscaledTime < nextCheck) return;
            nextCheck = Time.unscaledTime + 1f;
            if (screen == null && !failed && DynamicMap.mapMaximized)
            {
                VirtualMFD mfd = Object.FindObjectOfType<VirtualMFD>();
                if (mfd != null) TryInstall(mfd);
            }
            if (active) Refresh();
        }

        internal static void Refresh()
        {
            foreach (Action a in refreshers) a();
            if (statusText != null)
            {
                // Only pings: the waypoints have their own pane on the right (Gerry, 2026-12-20).
                double now = PingService.Now;
                int own = PingService.Self != 0
                    ? PingService.Book.Of(PingService.Self).Count(p => p.Category == Core.PingCategory.Ping && !PingService.Book.IsExpired(p, now))
                    : 0;
                // Phase 6 (Seb): pings go to the wingmen unless "Pings to the whole team" is on; say where they go.
                int wingmen = Wingmen.Online().Count(e => e.Selected);
                string to = Plugin.ShareWithTeam.Value ? "Pings go to the whole team."
                    : wingmen > 0 ? "Pings go to your wingmen (" + wingmen + ")."
                    : "Pings go to your wingmen; no wingman yet.";
                statusText.text = "Your pings: " + own + "   Teammates with NO-Pings: " +
                                  (SteamTransport.Ready ? SteamTransport.ModdedCount.ToString() : "Steam off") + "\n" + to;
            }
        }

        private static void ShowPage(bool pings)
        {
            showingPings = pings;
            if (pingsPage != null) pingsPage.SetActive(pings);
            if (settingsPage != null) settingsPage.SetActive(!pings);
            TabUi.Highlight(pingsTab, pings);
            TabUi.Highlight(settingsTab, !pings);
            listedRevision = -1;
            Refresh();
        }

        /// <summary>Fills the row pool from the ping book: newest first, own and teammates', as the display toggles allow.</summary>
        private static void RefreshList()
        {
            if (pingsPage == null) return;
            bool haveViewer = GameContext.TryViewerPosition(out GlobalPosition viewer);
            List<NOPings.Core.PingRow> list = NOPings.Core.PingList.Rows(PingService.Book, PingService.Now, PingService.Self,
                p => { GlobalPosition at = PingPositions.Map(p); return (at.x, at.z); }, GameContext.NameOf,
                haveViewer ? ((double)viewer.x, (double)viewer.z) : ((double, double)?)null, PingService.Shows, TabUi.DistanceText);
            while (rows.Count < list.Count) rows.Add(PingRowUi(pingList.Content, rows.Count));
            for (int i = 0; i < rows.Count; i++)
            {
                PingListRow r = rows[i];
                bool used = i < list.Count;
                if (r.Go.activeSelf != used) r.Go.SetActive(used);
                if (!used)
                {
                    r.Ping = null;
                    continue;
                }
                NOPings.Core.PingRow row = list[i];
                r.Ping = row.Ping;
                r.Shape.sprite = Ui.ShapeFor(row.Ping.Kind);
                r.Shape.color = Wingmen.ColourOf(row.Ping.Sender);
                r.Who.text = row.KindLabel + "  " + row.Sender;
                r.Distance.text = row.DistanceLabel;
                r.Left.text = row.RemainingLabel;
                if (r.Remove.activeSelf != row.Own) r.Remove.SetActive(row.Own);
            }
            emptyText.gameObject.SetActive(list.Count == 0);
            pingList.Fit(list.Count);
        }

        private static void TryInstall(VirtualMFD mfd)
        {
            if (mfd == null || (installedOn == mfd && screen != null)) return;
            try
            {
                screen = MfdTabs.Install(mfd, right: false, FreeButtons, ShortName, s => MfdTabs.Find(s, "MFD_HUDOptions", "HUD"), BuildContent, "Settings tab");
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
                Plugin.Log.LogError("Settings tab not installed: " + e);
            }
        }

        private static void Changed()
        {
            PingService.ApplyConfig();
            StaleColours.RepaintAll();
            Refresh();
        }

        private static void BuildContent(Transform content)
        {
            refreshers.Clear();
            rows.Clear();
            GameObject root = TabUi.Root(content, "NO-Pings screen");

            TabUi.Label(root.transform, "NO-PINGS", 22, 30);
            GameObject bar = TabUi.ButtonBar(root.transform, "Tabs", 32);
            pingsTab = TabUi.BarButton(bar.transform, "PINGS", 32, 15, () => ShowPage(pings: true));
            settingsTab = TabUi.BarButton(bar.transform, "SETTINGS", 32, 15, () => ShowPage(pings: false));

            // Pings page
            pingsPage = TabUi.Column(root.transform, "Pings page");
            pingList = TabUi.ScrollingList(pingsPage.transform, "Ping list", VisibleRows, 28, 5);
            emptyText = TabUi.Label(pingsPage.transform, "No active pings.", 15, 24);
            emptyText.color = TabUi.OffColor;
            TabUi.Spacer(pingsPage.transform, 4);
            TabUi.Row(pingsPage.transform, "Clear my pings", out _, () => { if (PingService.ClearOwn() > 0) Sounds.Play(PingSound.ClearAll); });
            statusText = TabUi.Label(pingsPage.transform, "", 13, 34);
            statusText.color = TabUi.OffColor;

            // Settings page
            settingsPage = TabUi.Column(root.transform, "Settings page", 4);
            TabUi.Label(settingsPage.transform, "Show", 15, 20).color = TabUi.OffColor;
            TabUi.Toggle(settingsPage.transform, "Player pings", Plugin.ShowPlayerPings, refreshers, Changed);
            TabUi.Toggle(settingsPage.transform, "Mission targets*", Plugin.ShowMissionTargets, refreshers, Changed);
            TabUi.Toggle(settingsPage.transform, "Accepted requests*", Plugin.ShowAcceptedRequests, refreshers, Changed);
            TabUi.Toggle(settingsPage.transform, "Objectives*", Plugin.ShowObjectives, refreshers, Changed);
            TabUi.Label(settingsPage.transform, "* needs a server with NO-Pings (later)", 13, 18).color = TabUi.OffColor;
            // 0.3.11: the footnote belongs under the starred rows; the fade of unseen enemies follows it.
            TabUi.Toggle(settingsPage.transform, "Mark outdated enemies", Plugin.StaleContacts, refreshers, Changed);
            TabUi.Label(settingsPage.transform, "Lifetime (all pings, yours too)", 15, 20).color = TabUi.OffColor;
            TabUi.Stepper(settingsPage.transform, "Ground ping", NOPings.Core.Stepper.Lifetimes, () => Plugin.GroundLifetime.Value,
                v => Plugin.GroundLifetime.Value = (float)v, NOPings.Core.Stepper.Duration, refreshers, Changed);
            TabUi.Stepper(settingsPage.transform, "Target designation", NOPings.Core.Stepper.Lifetimes, () => Plugin.TargetLifetime.Value,
                v => Plugin.TargetLifetime.Value = (float)v, NOPings.Core.Stepper.Duration, refreshers, Changed);
            TabUi.Stepper(settingsPage.transform, "Pings per player", NOPings.Core.Stepper.PingsPerPlayer, () => Plugin.MaxPerPlayer.Value,
                v => Plugin.MaxPerPlayer.Value = (int)v, v => ((int)v).ToString(), refreshers, Changed);
            TabUi.Toggle(settingsPage.transform, "Ping sounds", Plugin.PingSounds, refreshers, Changed);
            TabUi.Label(settingsPage.transform, "Keys: Controls > Edit bindings > NO-Pings. Hold the Ping modifier (Alt) with Select or a " +
                                                "left click to ping, with Cancel to unping (hold: clear all), with a right click on the map for a waypoint.",
                13, 50).color = TabUi.OffColor;

            showingPings = true;
            settingsPage.SetActive(false);
            TabUi.Highlight(pingsTab, true);
            TabUi.Highlight(settingsTab, false);
        }

        private static PingListRow PingRowUi(Transform parent, int index)
        {
            GameObject go = TabUi.Bar(parent, "Ping row " + index, 28);
            var r = new PingListRow { Go = go };
            go.AddComponent<TabUi.ClickRow>().OnClick = () => CentreMapOn(r.Ping);
            r.Shape = Ui.Image(go.transform, "Shape", Ui.Ring, new Vector2(16, 16));
            r.Shape.preserveAspect = true;
            TabUi.Place(r.Shape.rectTransform, 0, 0, 6, 22);
            r.Who = Ui.Text(go.transform, "Who", 14, TextAlignmentOptions.MidlineLeft, outline: false);
            TabUi.Place(r.Who.rectTransform, 0, 0.5f, 28, 0);
            r.Who.overflowMode = TextOverflowModes.Ellipsis;
            r.Distance = Ui.Text(go.transform, "Distance", 14, TextAlignmentOptions.MidlineRight, outline: false);
            TabUi.Place(r.Distance.rectTransform, 0.5f, 0.78f, 0, 0);
            r.Left = Ui.Text(go.transform, "Left", 14, TextAlignmentOptions.MidlineRight, outline: false);
            TabUi.Place(r.Left.rectTransform, 0.78f, 1, 0, -30);
            Image remove = TabUi.IconButton(go.transform, "Remove", Ui.Cross, 0, () =>
            {
                if (r.Ping != null && PingService.RemoveOwn(r.Ping.Id)) Sounds.Play(PingSound.UnpingLast);
            });
            TabUi.Place(remove.rectTransform, 1, 1, -26, -4);
            r.Remove = remove.gameObject;
            go.SetActive(false);
            return r;
        }

        /// <summary>Centres the map on a ping, the way the game's objective list does (DynamicMap.SetMapTarget).</summary>
        internal static void CentreMapOn(NOPings.Core.Ping ping)
        {
            DynamicMap map = DynamicMap.i;
            if (ping == null || map == null) return;
            map.SetMapTarget(PingPositions.Map(ping));
        }
    }
}
