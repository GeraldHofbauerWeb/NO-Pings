using System;
using System.Collections.Generic;
using System.Linq;
using NOPings.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Ping = NOPings.Core.Ping;

namespace NOPings.Game
{
    // The "WP" tab on the map's right side panel, button 4 (phase 10, Seb 2026-12-21), built like the target tab next to
    // it (a copy of MFD_SelectOptions' frame, see MfdTabs; the game's own pieces, GameLook). The route only; the wingmen
    // are on WING since 0.8.0. Laid out like the TGT tab (Seb, 2026-12-21): under the title one green box with everything
    // that acts (the values caption, the HEIGHT and REACHED WITHIN rows, SET CURRENT, NEXT, CLEAR, ROUTE LINES), then the
    // list box filling the rest.
    //  - HEIGHT (GRD | 10k ... 50k ft, or 3k ... 15k m) and REACHED WITHIN (1, 3, 5, 8 nm) show and set the values for
    //    new waypoints or, while one is selected, that waypoint's (phase 8: an own one changes, a wingman's shows read only).
    //  - The rows ("[x] <icon> WP1   30k ft | 12.4km"): a click selects and centres the map, a second click clears the
    //    selection; unticking deletes an own waypoint for everyone and hides a wingman's here (0.8.0, the PNG rule); the
    //    current one bold with a tinted icon, the selected one outlined, done ones grey.
    //  - SET CURRENT: the selected one becomes current. NEXT (was DELETE, Seb 2026-12-21): the current one is done and
    //    the next one in order current, on the selected waypoint's route or the own one. CLEAR: done ones, or all own.
    internal static class WaypointTab
    {
        private const string ShortName = "WP";
        private static readonly int[] Buttons = PanelButtons.Plan(PanelButtons.Wp);
        /// <summary>The list box's least height in rows; it takes the rest of the screen.</summary>
        private const int MinRows = 5;

        private static MFDScreen screen;
        private static VirtualMFD installedOn;
        private static bool failed;
        private static float nextRefresh;
        private static bool wasActive;
        private static bool themeChanged;
        private static readonly List<Action> refreshers = new List<Action>();
        private static GameLook.LookButton clearButton, setCurrentButton, nextButton;
        private static TextMeshProUGUI routeEmpty, editCaption;
        private static TabUi.ScrollList routeList;
        private static float rowHeight;
        /// <summary>The current waypoint the route list last scrolled into view.</summary>
        private static (ulong sender, uint id) revealed;
        /// <summary>What SET CURRENT sets, whose route NEXT steps and what it makes current.</summary>
        private static Ping setCurrentTarget, nextTarget;
        private static ulong nextOwner;
        /// <summary>What the height and radius rows show and change (phase 8): the selected waypoint or the new ones.</summary>
        private static WaypointEditView edit = new WaypointEditView { Editable = true, Caption = "New waypoints" };
        private static readonly List<WaypointRowUi> waypointRows = new List<WaypointRowUi>();
        private static readonly ClearButton clear = new ClearButton();

        private sealed class WaypointRowUi
        {
            public GameLook.LookRow Ui;
            public Ping Waypoint;
        }

        /// <summary>The WP screen, for the panel dump; null until installed.</summary>
        internal static MFDScreen Screen => screen;

        /// <summary>Not installed yet although it may be: the pings tab tries again.</summary>
        internal static bool Missing => screen == null && !failed;

        internal static void TryInstall(VirtualMFD mfd)
        {
            if (mfd == null || (installedOn == mfd && screen != null)) return;
            try
            {
                screen = MfdTabs.Install(mfd, right: true, Buttons, ShortName, s => MfdTabs.Find(s, "MFD_SelectOptions", "TGT"), Build, "Waypoint tab");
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
        }

        /// <summary>Something changed by a click: show it now.</summary>
        private static void Changed()
        {
            nextRefresh = 0;
            Refresh();
        }

        private static void Refresh()
        {
            if (routeList == null) return;
            edit = EditView();
            foreach (Action a in refreshers) a();
            RefreshRoute();
        }

        /// <summary>The selected waypoint's values, or those for new waypoints (Core.WaypointEdit).</summary>
        private static WaypointEditView EditView()
        {
            Ping selected = Waypoints.Selection.Resolve(Waypoints.Listed());
            return WaypointEdit.View(selected, PingService.Self, GameContext.NameOf, TabUi.Imperial, Plugin.WaypointHeight.Value,
                Waypoints.NewRadius, Waypoints.Route);
        }

        private static void Build(Transform content, MFDScreen source)
        {
            refreshers.Clear();
            waypointRows.Clear();
            // 0.10.0: the boxes at the TGT tab's places (TgtLayout).
            GameObject root = TgtLayout.Root(content, "NO-Pings waypoint screen", out TgtLayout.Measures m);
            // Phase 13: the TGT title's settings, like PNG and WING.
            TargetListSelector tgt = GameLook.Tgt();
            GameLook.Title(root.transform, tgt != null && tgt.screen != null ? tgt.screen : source, "WAYPOINTS", m, "WP");
            TgtLayout.Gap(root.transform, m, m != null ? m.TitleToBox : 0);
            rowHeight = GameLook.RowHeight(26);

            // One green box with every control, as the TGT tab's filter box (Seb, 2026-12-21).
            GameObject box = TgtLayout.TopBox(root.transform, "Route box", m, refreshers);
            editCaption = TabUi.Label(box.transform, "", 14, 18);
            refreshers.Add(() =>
            {
                editCaption.text = edit.Caption.ToUpperInvariant();
                editCaption.color = edit.Editable ? GameLook.On : TabUi.OffColor;
            });
            // Phase 8 (Seb, 2026-12-21): the rows show and change the selected waypoint, else the values for new ones.
            GameLook.Choice(box.transform, "Height", WaypointHeights.Count, i => WaypointHeights.Label(i, TabUi.Imperial).ToUpperInvariant(),
                () => edit.HeightIndex, ChooseHeight, refreshers, Changed, editable: () => edit.Editable);
            GameLook.Choice(box.transform, "Reached within", PanelChoices.ArrivalRadii.Length, i => PanelChoices.ArrivalRadiusLabel(i, TabUi.Imperial),
                () => edit.RadiusIndex, ChooseRadius, refreshers, Changed, editable: () => edit.Editable);
            float buttonHeight = m != null && m.ClearSize.y > 10 ? m.ClearSize.y : 34;
            GameObject buttons = GameLook.HRow(box.transform, "Buttons", buttonHeight);
            // CLEAR in the TGT clear button's place and size, two lines (0.10.0), then SET CURRENT and NEXT.
            clearButton = GameLook.ClearStyle(buttons.transform, PingRows.TwoLines("CLEAR WAYPOINTS"), buttonHeight, ClearClicked,
                m != null ? m.ClearSize : (Vector2?)null);
            setCurrentButton = GameLook.Button(buttons.transform, "SET CURRENT", buttonHeight, SetCurrentClicked);
            // Seb (2026-12-21): DELETE became NEXT; deleting is unticking a row or CLEAR.
            nextButton = GameLook.Button(buttons.transform, "NEXT", buttonHeight, NextClicked);
            // Seb (2026-12-20): the lines between waypoints can be switched off; the markers stay.
            GameLook.Switches(box.transform, "Map", new[] { ("ROUTE LINES", Plugin.RouteLines) }, refreshers, Changed);
            // The hint inside the box (0.10.0), so the list box runs to the bottom like the TGT list.
            TextMeshProUGUI hint = TabUi.Label(box.transform, "", 12, 30);
            hint.color = TabUi.OffColor;
            refreshers.Add(() => hint.text = "Heights in " + (TabUi.Imperial ? "ft" : "m") + ", GRD = on the ground. Ping modifier + right click on " +
                                             "the map: a waypoint. Click a row to change it; untick it to delete it.");
            TgtLayout.Gap(root.transform, m, m != null ? m.BoxToList : 0);

            routeList = GameLook.List(root.transform, "Waypoint list", MinRows, rowHeight, 4, fill: true);
            revealed = default;
            routeEmpty = GameLook.ListNote(routeList, "No waypoints. Hold the Ping modifier and right-click the map.");
        }

        private static WaypointRowUi WaypointRowFor(Transform parent, int index)
        {
            var r = new WaypointRowUi();
            r.Ui = GameLook.Row(parent, "Waypoint row " + index, withBox: true, () =>
            {
                if (r.Waypoint == null) return;
                // Seb (2026-12-21): a click selects (and centres the map); a click on the selected row clears it.
                if (Waypoints.Selection.Click(r.Waypoint)) PingsTab.CentreMapOn(r.Waypoint);
                Changed();
            }, rowHeight);
            // The checkmark (0.8.0, the PNG rule): an own waypoint is deleted for everyone, a wingman's hidden here only.
            GameLook.ClickOn(r.Ui.Box, () =>
            {
                Ping p = r.Waypoint;
                if (p == null) return;
                switch (WaypointEdit.Check(p, PingService.Self, Waypoints.Route.IsHidden(p)))
                {
                    case PingCheck.RemoveOwn:
                        if (Waypoints.Delete(p)) Sounds.Play(PingSound.UnpingLast);
                        if (Waypoints.Selection.IsSelected(p)) Waypoints.Selection.Clear();
                        break;
                    case PingCheck.Hide:
                        Waypoints.Route.SetVisible(p, false);
                        break;
                    case PingCheck.Show:
                        Waypoints.Route.SetVisible(p, true);
                        break;
                }
                Changed();
            });
            r.Ui.Go.SetActive(false);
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

        /// <summary>Seb (2026-12-21): SET CURRENT makes the selected waypoint its route's current one.</summary>
        private static void SetCurrentClicked()
        {
            if (setCurrentTarget != null) Waypoints.MakeCurrent(setCurrentTarget);
            Changed();
        }

        /// <summary>Seb (2026-12-21): NEXT marks the current waypoint done and makes the next one in order current.</summary>
        private static void NextClicked()
        {
            if (nextTarget != null && Waypoints.Next(nextOwner) != null) Sounds.Play(PingSound.Ping);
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

        private static void RefreshButtons()
        {
            (int done, int total) = Waypoints.OwnCounts();
            float now = Time.unscaledTime;
            ClearButtonMode mode = clear.Mode(done, total, now);
            clearButton.Text = PingRows.TwoLines(clear.Label(done, total, now).ToUpperInvariant());
            // The game's clear button: red with something to clear, grey without; the armed "clear all" in the warning yellow.
            clearButton.Paint(mode == ClearButtonMode.Disabled ? GameLook.Idle : mode == ClearButtonMode.ConfirmAll ? GameLook.Warning : GameLook.Alert);
            setCurrentButton.Set(setCurrentTarget != null);
            nextButton.Set(nextTarget != null);
        }

        private static void RefreshRoute()
        {
            bool imperial = TabUi.Imperial;
            bool haveViewer = GameContext.TryViewerPosition(out GlobalPosition viewer);
            List<Ping> listed = Waypoints.Listed();
            List<WaypointRow> rows = WaypointList.Rows(listed, Waypoints.Route, PingService.Self, GameContext.NameOf,
                haveViewer ? ((double)viewer.x, (double)viewer.z) : ((double, double)?)null, TabUi.DistanceText,
                a => WaypointHeights.ShortText(a, imperial),
                p => { GlobalPosition at = PingPositions.Map(p); return (at.x, at.z); }, GameRange.Text);
            while (waypointRows.Count < rows.Count) waypointRows.Add(WaypointRowFor(routeList.Content, waypointRows.Count));
            var lines = new List<RowLine>();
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
                // Phase 13: height | range or "done" in fixed columns from the row's right edge.
                r.Ui.Line.Set(null, row.Height, WaypointRowText.RangeOrDone(row.Done, row.Range));
                r.Ui.Line.SetColour(text);
                lines.Add(r.Ui.Line);
                r.Ui.SetBox(!row.Hidden);
                r.Ui.SetCurrent(row.Current);
                r.Ui.SetSelected(Waypoints.Selection.IsSelected(row.Waypoint));
            }
            RowLine.Columns("WP", lines, ColumnSamples.Height(imperial), ColumnSamples.RangeOrDone(TabUi.DistanceText));
            Ping selected = edit.Target;
            setCurrentTarget = selected != null ? WaypointEdit.SetCurrentTarget(selected, Waypoints.Route.Current(listed, selected.Sender)) : null;
            nextOwner = WaypointEdit.NextOwner(selected, PingService.Self);
            nextTarget = nextOwner != 0 ? Waypoints.Route.NextOf(listed, nextOwner) : null;
            routeEmpty.gameObject.SetActive(rows.Count == 0);
            RefreshButtons();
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
    }
}
