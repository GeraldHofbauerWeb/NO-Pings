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
    // unit group lists do; own pings have a delete button); "Settings" holds what shows, the fade of unseen enemies, the
    // lifetime, the pings per player and the sounds. The keys are in the game's controls settings (RewiredActions).
    // Phase 7 (Seb, 2026-12-20): built from the game's pieces (GameLook): the HUD screen's title, outlined buttons, MAP
    // OPTIONS rows, the TGT list and rows (no selection box here), the CLEAR TARGETS button.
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
        private static GameLook.LookButton pingsTab, settingsTab, clearButton;
        private static bool showingPings = true;
        private static bool wasActive;
        private static bool themeChanged;
        private static int listedRevision = -1;
        private static float nextListRefresh;
        private static float rowHeight;
        private static readonly List<PingListRow> rows = new List<PingListRow>();

        private sealed class PingListRow
        {
            public GameLook.LookRow Ui;
            public GameLook.LookButton Remove;
            public NOPings.Core.Ping Ping;
        }

        /// <summary>The PNG screen, for the panel dump; null until installed.</summary>
        internal static MFDScreen Screen => screen;

        [HarmonyPatch(typeof(VirtualMFD), "Start")]
        internal static class StartPatch
        {
            private static void Postfix(VirtualMFD __instance)
            {
                TryInstall(__instance);
                WaypointTab.TryInstall(__instance);
                RuntimeDump.PanelsBuilt();
            }
        }

        /// <summary>Installs the tab if the panel came up without it (mod loaded late), and keeps its content current.</summary>
        internal static void Tick()
        {
            bool active = screen != null && screen.isActive;
            if (themeChanged && screen != null)
            {
                // A theme change: the copies' appliers have painted in the game's colours; put the states back.
                themeChanged = false;
                TabUi.HarvestColors();
                listedRevision = -1;
                Refresh();
            }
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
                if (mfd != null)
                {
                    TryInstall(mfd);
                    RuntimeDump.PanelsBuilt();
                }
            }
            if (active) Refresh();
        }

        internal static void Refresh()
        {
            foreach (Action a in refreshers) a();
            if (pingsTab != null)
            {
                pingsTab.Set(showingPings);
                settingsTab.Set(!showingPings);
            }
            if (statusText != null)
            {
                // Only pings: the waypoints have their own pane on the right (Gerry, 2026-12-20).
                double now = PingService.Now;
                int own = OwnPings(now);
                // Phase 6 (Seb): pings go to the wingmen unless "Pings to the whole team" is on; say where they go.
                int wingmen = Wingmen.Online().Count(e => e.Selected);
                string to = Plugin.ShareWithTeam.Value ? "Pings go to the whole team."
                    : wingmen > 0 ? "Pings go to your wingmen (" + wingmen + ")."
                    : "Pings go to your wingmen; no wingman yet.";
                statusText.text = "Your pings: " + own + "   Teammates with NO-Pings: " +
                                  (SteamTransport.Ready ? SteamTransport.ModdedCount.ToString() : "Steam off") + "\n" + to;
                // The game's clear button: red while there is something to clear, grey without.
                clearButton.Paint(own > 0 ? GameLook.Alert : GameLook.Idle);
            }
        }

        private static int OwnPings(double now) =>
            PingService.Self != 0
                ? PingService.Book.Of(PingService.Self).Count(p => p.Category == Core.PingCategory.Ping && !PingService.Book.IsExpired(p, now))
                : 0;

        private static void ShowPage(bool pings)
        {
            showingPings = pings;
            if (pingsPage != null) pingsPage.SetActive(pings);
            if (settingsPage != null) settingsPage.SetActive(!pings);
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
                if (r.Ui.Go.activeSelf != used) r.Ui.Go.SetActive(used);
                if (!used)
                {
                    r.Ping = null;
                    continue;
                }
                NOPings.Core.PingRow row = list[i];
                r.Ping = row.Ping;
                Color colour = Wingmen.ColourOf(row.Ping.Sender);
                r.Ui.Icon.sprite = Ui.ShapeFor(row.Ping.Kind);
                r.Ui.Icon.preserveAspect = true;
                r.Ui.Icon.color = colour;
                // Seb (2026-12-20): shape, kind and sender, distance and time on the right, like a TGT row.
                r.Ui.Name.text = row.KindLabel + " · " + row.Sender;
                r.Ui.Name.color = colour;
                r.Ui.Right.text = row.DistanceLabel + " | " + row.RemainingLabel;
                r.Ui.Right.color = colour;
                if (r.Remove.Go.activeSelf != row.Own) r.Remove.Go.SetActive(row.Own);
                if (row.Own) r.Remove.Paint(GameLook.Alert);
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
                    GameLook.WatchTheme(screen.gameObject, () => themeChanged = true);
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

        private static void BuildContent(Transform content, MFDScreen source)
        {
            refreshers.Clear();
            rows.Clear();
            GameObject root = TabUi.Root(content, "NO-Pings screen");

            GameLook.Title(root.transform, source, "NO-PINGS");
            GameObject bar = GameLook.HRow(root.transform, "Pages", 28);
            pingsTab = GameLook.Button(bar.transform, "PINGS", 28, () => ShowPage(pings: true));
            settingsTab = GameLook.Button(bar.transform, "SETTINGS", 28, () => ShowPage(pings: false));

            // Pings page
            pingsPage = TabUi.Column(root.transform, "Pings page");
            rowHeight = GameLook.RowHeight(28);
            pingList = GameLook.List(pingsPage.transform, "Ping list", VisibleRows, rowHeight, 5);
            emptyText = TabUi.Label(pingsPage.transform, "No active pings.", 15, 24);
            emptyText.color = TabUi.OffColor;
            GameObject clearRow = GameLook.HRow(pingsPage.transform, "Clear", 34);
            clearButton = GameLook.ClearStyle(clearRow.transform, "CLEAR MY PINGS", 34, () =>
            {
                if (PingService.ClearOwn() > 0) Sounds.Play(PingSound.ClearAll);
                Refresh();
            });
            GameLook.Filler(clearRow.transform, 1);
            statusText = TabUi.Label(pingsPage.transform, "", 13, 34);
            statusText.color = TabUi.OffColor;

            // Settings page: MAP OPTIONS rows in an outlined group (Seb, 2026-12-20).
            settingsPage = TabUi.Column(root.transform, "Settings page", 4);
            GameObject group = GameLook.Group(settingsPage.transform, "Settings group", refreshers);
            GameLook.Switches(group.transform, "Show", new[] { ("PLAYER", Plugin.ShowPlayerPings), ("TARGETS*", Plugin.ShowMissionTargets) },
                refreshers, Changed);
            GameLook.Switches(group.transform, "", new[] { ("REQUESTS*", Plugin.ShowAcceptedRequests), ("OBJECTIVES*", Plugin.ShowObjectives) },
                refreshers, Changed);
            // 0.3.11: the footnote belongs under the starred rows; the fade of unseen enemies follows it.
            TabUi.Label(group.transform, "* needs a server with NO-Pings (later)", 12, 16).color = TabUi.OffColor;
            GameLook.Switches(group.transform, "Enemies", new[] { ("MARK OUTDATED", Plugin.StaleContacts) }, refreshers, Changed);
            // One lifetime for ground pings and target designations (Seb, 2026-12-20).
            GameLook.Choice(group.transform, "Lifetime", Core.PanelChoices.Lifetimes.Length, i => Core.PanelChoices.LifetimeLabels[i],
                () => Core.PanelChoices.NearestIndex(Core.PanelChoices.Lifetimes, Plugin.Lifetime.Value),
                i => Plugin.Lifetime.Value = (float)Core.PanelChoices.Lifetimes[i], refreshers, Changed);
            GameLook.Choice(group.transform, "Per player", Core.PanelChoices.PingsPerPlayer.Length, i => Core.PanelChoices.PingsPerPlayerLabels[i],
                () => Core.PanelChoices.NearestIndex(Core.PanelChoices.PingsPerPlayer, Plugin.MaxPerPlayer.Value),
                i => Plugin.MaxPerPlayer.Value = (int)Core.PanelChoices.PingsPerPlayer[i], refreshers, Changed);
            GameLook.Switches(group.transform, "Sound", new[] { ("PING SOUNDS", Plugin.PingSounds) }, refreshers, Changed);
            TabUi.Label(settingsPage.transform, "Lifetime and pings per player apply to every ping you see, yours too.", 12, 18).color =
                TabUi.OffColor;
            TabUi.Label(settingsPage.transform, "Keys: Controls > Edit bindings > NO-Pings. Hold the Ping modifier (Alt) with Select or a " +
                                                "left click to ping, with Cancel to unping (hold: clear all), with a right click on the map for a waypoint.",
                12, 48).color = TabUi.OffColor;

            showingPings = true;
            settingsPage.SetActive(false);
            pingsTab.Set(true);
            settingsTab.Set(false);
        }

        private static PingListRow PingRowUi(Transform parent, int index)
        {
            var r = new PingListRow();
            // Seb (2026-12-20): no selection box in the ping list.
            r.Ui = GameLook.Row(parent, "Ping row " + index, withBox: false, () => CentreMapOn(r.Ping), rowHeight);
            r.Ui.Name.overflowMode = TextOverflowModes.Ellipsis;
            r.Remove = r.Ui.AddButton("DEL", 36, () =>
            {
                if (r.Ping != null && PingService.RemoveOwn(r.Ping.Id)) Sounds.Play(PingSound.UnpingLast);
            });
            r.Ui.Go.SetActive(false);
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
