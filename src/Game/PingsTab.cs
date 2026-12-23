using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using NOPings.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using Ping = NOPings.Core.Ping;

namespace NOPings.Game
{
    // The "PNG" tab on the map's left side panel, button 4 (phase 10, Seb 2026-12-21; a copy of the HUD tab, see
    // MfdTabs), laid out like the TGT tab (phase 11): the title, a green box with CLEAR PINGS (a copy of CLEAR TARGETS)
    // and the hint beside it, and the list box filling the rest. A row: the checkmark, the icon (a ground ping's ring; a
    // unit ping's NATO icon, friend or foe from this viewer's side), the unit's short code (none for a ground ping), and
    // at the end "sender | time | grid | range" (phase 20, like the TGT row: grid and range last) (phase 13, RowLine). Unticking an own ping
    // removes it for everyone, someone else's hides it here until it expires (Core.PingVisibility); a row click centres
    // the map on it (DynamicMap.SetMapTarget). Phase 17/18 (Seb): the top box holds PING ENTIRE TEAM and PING SOUNDS
    // (full-name buttons, no captions), Lifetime and Per player, and CLEAR PINGS with its line at the bottom; the other
    // settings stay on WING. A unit ping whose position the side does not know to 100 m shows "?" instead of grid and
    // range, like the TGT row (phase 19).
    internal static class PingsTab
    {
        private const string ShortName = "PNG";
        private static readonly int[] Buttons = PanelButtons.Plan(PanelButtons.Png);
        /// <summary>The list box's least height in rows; it takes the rest of the screen.</summary>
        private const int MinRows = 6;

        private static MFDScreen screen;
        private static VirtualMFD installedOn;
        private static bool failed;
        private static float nextCheck;
        private static readonly List<Action> refreshers = new List<Action>();
        private static TextMeshProUGUI statusText, emptyText;
        private static TabUi.ScrollList pingList;
        private static GameLook.LookButton clearButton;
        private static GameLook.LookButton lockButton;
        private static bool wasActive;
        private static bool themeChanged;
        private static int listedRevision = -1, listedHidden = -1;
        private static float nextListRefresh;
        private static float rowHeight;
        private static readonly List<PingListRow> rows = new List<PingListRow>();

        private sealed class PingListRow
        {
            public GameLook.LookRow Ui;
            public Ping Ping;
        }

        /// <summary>The PNG screen, for the panel dump; null until installed.</summary>
        internal static MFDScreen Screen => screen;

        [HarmonyPatch(typeof(VirtualMFD), "Start")]
        internal static class StartPatch
        {
            private static void Postfix(VirtualMFD __instance) => InstallAll(__instance);
        }

        /// <summary>The three tabs, left PNG and WING, right WP (phase 10), then the panel dump.</summary>
        private static void InstallAll(VirtualMFD mfd)
        {
            TryInstall(mfd);
            WingTab.TryInstall(mfd);
            WaypointTab.TryInstall(mfd);
            RuntimeDump.PanelsBuilt();
        }

        /// <summary>Installs the tabs if the panel came up without them (mod loaded late), and keeps the list current.</summary>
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
            if (active && !wasActive) listedRevision = -1;
            wasActive = active;
            if (active && (listedRevision != PingService.Book.Revision || listedHidden != PingService.Hidden.Revision ||
                           Time.unscaledTime >= nextListRefresh))
            {
                nextListRefresh = Time.unscaledTime + 0.5f;
                listedRevision = PingService.Book.Revision;
                listedHidden = PingService.Hidden.Revision;
                RefreshList();
            }
            if (Time.unscaledTime < nextCheck) return;
            nextCheck = Time.unscaledTime + 1f;
            if ((screen == null && !failed || WingTab.Missing || WaypointTab.Missing) && DynamicMap.mapMaximized)
            {
                VirtualMFD mfd = Object.FindObjectOfType<VirtualMFD>();
                if (mfd != null) InstallAll(mfd);
            }
            if (active) Refresh();
        }

        internal static void Refresh()
        {
            foreach (Action a in refreshers) a();
            if (statusText == null) return;
            double now = PingService.Now;
            int own = PingService.Self != 0
                ? PingService.Book.Of(PingService.Self).Count(p => p.Category == PingCategory.Ping && !PingService.Book.IsExpired(p, now))
                : 0;
            // Seb (2026-12-21): only where the pings go, one short line ("Pings: wingmen (2)").
            statusText.text = PingRows.ShareLine(Plugin.ShareWithTeam.Value, Wingmen.Online().Count(e => e.Selected));
            // The game's clear button: red while there is something to clear, grey without.
            clearButton.Paint(own > 0 ? GameLook.Alert : GameLook.Idle);
            // Phase 25: green while there is a pinged unit to lock.
            lockButton.Paint(TargetPings.Count() > 0 ? GameLook.On : GameLook.Idle);
        }

        /// <summary>A setting changed (phase 17: the ping settings live here now): applied at once, shown now.</summary>
        private static void Changed()
        {
            PingService.ApplyConfig();
            listedRevision = -1;
            Refresh();
        }

        /// <summary>Fills the row pool from the ping book: newest first, own and teammates', as the display switches allow.</summary>
        private static void RefreshList()
        {
            if (pingList == null) return;
            bool haveViewer = GameContext.TryViewerPosition(out GlobalPosition viewer);
            List<PingRow> list = PingList.Rows(PingService.Book, PingService.Now, PingService.Self,
                p => { GlobalPosition at = PingPositions.Map(p); return (at.x, at.z); }, GameContext.NameOf,
                haveViewer ? ((double)viewer.x, (double)viewer.z) : ((double, double)?)null, PingService.Shows, TabUi.DistanceText,
                GameRange.Text);
            while (rows.Count < list.Count) rows.Add(PingRowUi(pingList.Content, rows.Count));
            var lines = new List<RowLine>();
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
                PingRow row = list[i];
                r.Ping = row.Ping;
                // Phase 12 (Seb): no frame box in the rows; a unit's icon plain, in its HUD side colour as on the HUD.
                PingMark mark = PingMarks.Of(row.Ping, row.Sender, row.DistanceLabel, listStyle: true, hud: true);
                r.Ui.Icon.sprite = mark.Icon;
                r.Ui.Icon.preserveAspect = true;
                // Phase 14 (Seb): a unit ping's icon in the ping colour, orange or teal, as on the HUD and the map.
                r.Ui.Icon.color = mark.Frame ?? mark.IconColour;
                r.Ui.SetIconFrame(null);
                // Phase 13 (Seb): the unit's code (a ground ping has none), then "You | 0:41 | Hc76 | 4.7nm" at the end (phase 20).
                r.Ui.Name.text = PingRowText.MainLabel(mark.Layout);
                r.Ui.Name.color = mark.LabelColour;
                // Phase 20 (Seb): exactly the TGT row: "?" in the grid's place while the side does not know the unit's position
                // to 100 m (own-side units never), the range to the known position kept; our own information first, grid and
                // range last: sender | timer | grid | range.
                bool unknown = PingRowText.UnknownPosition(row.Ping.Kind == PingKind.Target, GameRange.OwnSide(row.Ping),
                    GameRange.Accurate(row.Ping, PingRowText.RowAccuracyMetres));
                (string grid, string range) = PingRowText.Columns(unknown, TabUi.GridText(PingPositions.Map(row.Ping)), row.DistanceLabel);
                r.Ui.Line.Set(row.Sender, row.RemainingLabel, grid, range);
                r.Ui.Line.SetColour(mark.LabelColour);
                r.Ui.SetBox(!PingService.Hidden.IsHidden(row.Ping));
                lines.Add(r.Ui.Line);
            }
            // The time, grid and range columns as wide as their longest value in the unit system, the same in every row.
            RowLine.Columns("PNG", lines, ColumnSamples.Time(), ColumnSamples.Grid(), ColumnSamples.Range(TabUi.DistanceText));
            emptyText.gameObject.SetActive(list.Count == 0);
            pingList.Fit(list.Count);
        }

        internal static void TryInstall(VirtualMFD mfd)
        {
            if (mfd == null || (installedOn == mfd && screen != null)) return;
            try
            {
                screen = MfdTabs.Install(mfd, right: false, Buttons, ShortName, s => MfdTabs.Find(s, "MFD_HUDOptions", "HUD"), BuildContent, "Pings tab");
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
                Plugin.Log.LogError("Pings tab not installed: " + e);
            }
        }

        private static void BuildContent(Transform content, MFDScreen source)
        {
            refreshers.Clear();
            rows.Clear();
            // 0.10.0: the boxes at the TGT tab's places (TgtLayout); the title in the TGT title's style and size.
            GameObject root = TgtLayout.Root(content, "NO-Pings screen", out TgtLayout.Measures m);
            TargetListSelector tgt = GameLook.Tgt();
            GameLook.Title(root.transform, tgt != null && tgt.screen != null ? tgt.screen : source, "NO-PINGS", m, ShortName);
            TgtLayout.Gap(root.transform, m, m != null ? m.TitleToBox : 0);

            // The TGT tab's filter box: CLEAR / PINGS like CLEAR / TARGETS, the sharing line beside it (Seb, 2026-12-21).
            GameObject top = TgtLayout.TopBox(root.transform, "Clear box", m, refreshers);
            // Phase 18 (Seb): full-name buttons across the box first, one per row, no caption; then Lifetime and Per player;
            // CLEAR PINGS with its line at the bottom.
            GameLook.Switches(top.transform, null, new[] { (PanelLabels.PingEntireTeam, Plugin.ShareWithTeam) }, refreshers, Changed);
            GameLook.Switches(top.transform, null, new[] { (PanelLabels.PingSounds, Plugin.PingSounds) }, refreshers, Changed);
            GameLook.Choice(top.transform, "Lifetime", PanelChoices.Lifetimes.Length, i => PanelChoices.LifetimeLabels[i],
                () => PanelChoices.NearestIndex(PanelChoices.Lifetimes, Plugin.Lifetime.Value),
                i => Plugin.Lifetime.Value = (float)PanelChoices.Lifetimes[i], refreshers, Changed);
            GameLook.Choice(top.transform, "Per player", PanelChoices.PingsPerPlayer.Length, i => PanelChoices.PingsPerPlayerLabels[i],
                () => PanelChoices.NearestIndex(PanelChoices.PingsPerPlayer, Plugin.MaxPerPlayer.Value),
                i => Plugin.MaxPerPlayer.Value = (int)PanelChoices.PingsPerPlayer[i], refreshers, Changed);
            float clearHeight = m != null && m.ClearSize.y > 10 ? m.ClearSize.y : 40;
            GameObject clearRow = GameLook.HRow(top.transform, "Clear", clearHeight);
            clearButton = GameLook.ClearStyle(clearRow.transform, PingRows.TwoLines("CLEAR PINGS"), clearHeight, () =>
            {
                if (PingService.ClearOwn() > 0) Sounds.Play(PingSound.ClearAll);
                listedRevision = -1;
                Refresh();
            }, m != null ? m.ClearSize : (Vector2?)null);
            // Phase 25 (Gerry, 2026-12-23): the pinged enemy units become targets, added to the current ones.
            lockButton = GameLook.ClearStyle(clearRow.transform, PingRows.TwoLines(PanelLabels.LockPings), clearHeight, () =>
            {
                if (TargetPings.LockAll() > 0) Sounds.PlayLock();
                Refresh();
            }, m != null ? m.ClearSize : (Vector2?)null);
            statusText = Ui.Text(clearRow.transform, "Sharing", 13, TextAlignmentOptions.MidlineLeft, outline: false);
            statusText.color = TabUi.OffColor;
            statusText.enableAutoSizing = true;
            statusText.fontSizeMax = 13;
            statusText.fontSizeMin = 8;
            LayoutElement hint = statusText.gameObject.AddComponent<LayoutElement>();
            hint.minWidth = hint.preferredWidth = 0;
            hint.flexibleWidth = 1;
            TgtLayout.Gap(root.transform, m, m != null ? m.BoxToList : 0);

            rowHeight = GameLook.RowHeight(28);
            pingList = GameLook.List(root.transform, "Ping list", MinRows, rowHeight, 5, fill: true);
            emptyText = GameLook.ListNote(pingList, "No active pings.");
        }

        private static PingListRow PingRowUi(Transform parent, int index)
        {
            var r = new PingListRow();
            r.Ui = GameLook.Row(parent, "Ping row " + index, withBox: true, () => CentreMapOn(r.Ping), rowHeight);
            // Phase 20 (Seb): the code right behind the icon (no room for the TGT row's lased / missile indicators).
            if (r.Ui.Line != null) r.Ui.Line.MainAfterIcon = true;
            // Phase 15 (Seb): the unit's code is never cut; the sender gives way first, to "…".
            r.Ui.Line.MainFixed = true;
            // Phase 11 (Seb, 2026-12-21): the checkmark, as in the TGT list.
            GameLook.ClickOn(r.Ui.Box, () =>
            {
                Ping p = r.Ping;
                if (p == null) return;
                switch (PingVisibility.Click(p, PingService.Self, PingService.Hidden.IsHidden(p)))
                {
                    case PingCheck.RemoveOwn:
                        if (PingService.RemoveOwn(p.Id)) Sounds.Play(PingSound.UnpingLast);
                        break;
                    case PingCheck.Hide:
                        PingService.Hidden.Hide(p);
                        break;
                    case PingCheck.Show:
                        PingService.Hidden.Show(p);
                        break;
                }
                listedRevision = -1;
                Refresh();
            });
            r.Ui.Go.SetActive(false);
            return r;
        }

        /// <summary>Centres the map on a ping, the way the game's objective list does (DynamicMap.SetMapTarget).</summary>
        internal static void CentreMapOn(Ping ping)
        {
            DynamicMap map = DynamicMap.i;
            if (ping == null || map == null) return;
            map.SetMapTarget(PingPositions.Map(ping));
        }
    }
}
