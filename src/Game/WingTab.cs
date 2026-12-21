using System;
using System.Collections.Generic;
using System.Linq;
using NOPings.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NOPings.Game
{
    // The "WING" tab on the map's left side panel, button 5 (phase 10, Seb 2026-12-21; a copy of the HUD tab like PNG),
    // titled "GROUP MANAGEMENT AND SETTINGS" ("GROUP AND SETTINGS" when the long one does not fit at the TGT title's
    // size; phase 13: titles never shrink). First the group: "Pings to WHOLE TEAM", "Wingman names on the HUD", the players (you, the wingmen on the
    // server with their colour swatch and box = gets my waypoints and pings, REMOVE; the other teammates with the mod,
    // ASK) and the requests (ACCEPT, DECLINE). Then every setting that was on the PNG tab: what shows, outdated enemies,
    // the ping lifetime, pings per player, sounds. A ping on a friendly player asks nothing since 0.8.0 (it is a
    // friendly unit ping): ASK here is the way to ask.
    internal static class WingTab
    {
        private const string ShortName = "WING";
        private const string LongTitle = "GROUP MANAGEMENT AND SETTINGS";
        private const string ShortTitle = "GROUP AND SETTINGS";
        private static readonly int[] Buttons = PanelButtons.Plan(PanelButtons.Wing);
        private const int VisibleWingmanRows = 4;
        private const int MaxRequestRows = 3;

        private static MFDScreen screen;
        private static VirtualMFD installedOn;
        private static bool failed;
        private static float nextRefresh;
        private static bool wasActive;
        private static bool themeChanged;
        private static readonly List<Action> refreshers = new List<Action>();
        private static TMP_Text title;
        private static bool titleChecked;
        private static TextMeshProUGUI wingmenEmpty, wingmenMore, requestsCaption;
        private static TabUi.ScrollList wingmenList;
        private static float rowHeight;
        private static readonly List<WingmanRowUi> wingmanRows = new List<WingmanRowUi>();
        private static readonly List<RequestRowUi> requestRows = new List<RequestRowUi>();

        /// <summary>A row of the group: you (your own colour), a wingman, or a modded teammate who is not one yet.</summary>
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

        /// <summary>The WING screen, for the panel dump; null until installed.</summary>
        internal static MFDScreen Screen => screen;

        /// <summary>Not installed yet although it may be: the pings tab tries again.</summary>
        internal static bool Missing => screen == null && !failed;

        internal static void TryInstall(VirtualMFD mfd)
        {
            if (mfd == null || (installedOn == mfd && screen != null)) return;
            try
            {
                screen = MfdTabs.Install(mfd, right: false, Buttons, ShortName, s => MfdTabs.Find(s, "MFD_HUDOptions", "HUD"), Build, "Wing tab");
                if (screen == null) failed = true;
                else
                {
                    installedOn = mfd;
                    titleChecked = false;
                    GameLook.WatchTheme(screen.gameObject, () => themeChanged = true);
                    Refresh();
                }
            }
            catch (Exception e)
            {
                failed = true;
                Plugin.Log.LogError("Wing tab not installed: " + e);
            }
        }

        internal static void Tick()
        {
            bool active = screen != null && screen.isActive;
            if (themeChanged && screen != null)
            {
                themeChanged = false;
                TabUi.HarvestColors();
                nextRefresh = 0;
            }
            if (active && !wasActive) nextRefresh = 0;
            wasActive = active;
            if (active && Time.unscaledTime >= nextRefresh)
            {
                nextRefresh = Time.unscaledTime + 0.4f;
                Refresh();
            }
        }

        /// <summary>Something changed (a click, a config value): show it now.</summary>
        private static void Changed()
        {
            PingService.ApplyConfig();
            StaleColours.RepaintAll();
            nextRefresh = 0;
            Refresh();
            PingsTab.Refresh();
        }

        internal static void Refresh()
        {
            if (wingmenList == null) return;
            foreach (Action a in refreshers) a();
            CheckTitle();
            RefreshWingmen();
        }

        /// <summary>Seb (2026-12-21): the long title if it fits at the TGT title's size (phase 13: never shrunk), else the short one.</summary>
        private static void CheckTitle()
        {
            if (titleChecked || title == null) return;
            bool? fits = GameLook.TitleFits(title, LongTitle);
            if (fits == null) return;
            titleChecked = true;
            if (fits.Value) return;
            title.text = ShortTitle;
            GameLook.Logged("wing title", "\"" + LongTitle + "\" does not fit at the TGT title's size, \"" + ShortTitle + "\" instead");
        }

        private static void Build(Transform content, MFDScreen source)
        {
            refreshers.Clear();
            wingmanRows.Clear();
            requestRows.Clear();
            // 0.10.0: the boxes at the TGT tab's places (TgtLayout), the title in the TGT title's style and size.
            GameObject root = TgtLayout.Root(content, "NO-Pings wing screen", out TgtLayout.Measures m);
            TargetListSelector tgt = GameLook.Tgt();
            title = GameLook.Title(root.transform, tgt != null && tgt.screen != null ? tgt.screen : source, LongTitle, m, ShortName);
            TgtLayout.Gap(root.transform, m, m != null ? m.TitleToBox : 0);
            rowHeight = GameLook.RowHeight(26);

            // The group (from the WP tab's Wingmen page, 0.5.0-0.7.0).
            GameObject team = TgtLayout.TopBox(root.transform, "Group box", m, refreshers);
            GameLook.Switches(team.transform, "Pings to", new[] { ("WHOLE TEAM", Plugin.ShareWithTeam) }, refreshers, Changed);
            // Phase 6 (Seb): the wingmen's names next to their aircraft on the HUD, all the time.
            GameLook.Switches(team.transform, "On the HUD", new[] { ("WINGMAN NAMES", Plugin.WingmanNames) }, refreshers, Changed);
            TgtLayout.Gap(root.transform, m, m != null ? m.BoxToList : 0);
            wingmenList = GameLook.List(root.transform, "Wingman list", VisibleWingmanRows, rowHeight, 4);
            wingmenEmpty = TabUi.Label(root.transform, "No other player with NO-Pings on your side.", 13, 18);
            wingmenEmpty.color = TabUi.OffColor;
            wingmenMore = TabUi.Label(root.transform, "", 12, 16);
            wingmenMore.color = TabUi.OffColor;
            requestsCaption = TabUi.Label(root.transform, "Requests", 13, 16);
            requestsCaption.color = TabUi.OffColor;
            for (int i = 0; i < MaxRequestRows; i++) requestRows.Add(RequestRowFor(root.transform, i));
            TabUi.Label(root.transform, "Swatch: the next colour. Box: he gets your waypoints (and your pings with WHOLE TEAM off). ASK on " +
                                        "a teammate's row asks him to be your wingman.", 12, 30).color = TabUi.OffColor;

            // The settings (from the PNG tab's Settings page, 0.6.0-0.7.0): MAP OPTIONS rows in an outlined group.
            TgtLayout.Gap(root.transform, m, m != null ? m.BoxToList : 0);
            GameObject group = GameLook.Group(root.transform, "Settings box", refreshers);
            GameLook.Switches(group.transform, "Show", new[] { ("PLAYER", Plugin.ShowPlayerPings), ("TARGETS*", Plugin.ShowMissionTargets) },
                refreshers, Changed);
            GameLook.Switches(group.transform, "", new[] { ("REQUESTS*", Plugin.ShowAcceptedRequests), ("OBJECTIVES*", Plugin.ShowObjectives) },
                refreshers, Changed);
            TabUi.Label(group.transform, "* needs a server with NO-Pings (later)", 12, 16).color = TabUi.OffColor;
            GameLook.Switches(group.transform, "Enemies", new[] { ("MARK OUTDATED", Plugin.StaleContacts) }, refreshers, Changed);
            GameLook.Choice(group.transform, "Lifetime", PanelChoices.Lifetimes.Length, i => PanelChoices.LifetimeLabels[i],
                () => PanelChoices.NearestIndex(PanelChoices.Lifetimes, Plugin.Lifetime.Value),
                i => Plugin.Lifetime.Value = (float)PanelChoices.Lifetimes[i], refreshers, Changed);
            GameLook.Choice(group.transform, "Per player", PanelChoices.PingsPerPlayer.Length, i => PanelChoices.PingsPerPlayerLabels[i],
                () => PanelChoices.NearestIndex(PanelChoices.PingsPerPlayer, Plugin.MaxPerPlayer.Value),
                i => Plugin.MaxPerPlayer.Value = (int)PanelChoices.PingsPerPlayer[i], refreshers, Changed);
            GameLook.Switches(group.transform, "Sound", new[] { ("PING SOUNDS", Plugin.PingSounds) }, refreshers, Changed);
            TabUi.Label(root.transform, "Lifetime and pings per player apply to every ping you see. Keys: Controls > Edit bindings > " +
                                        "NO-Pings.", 12, 30).color = TabUi.OffColor;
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
            // A teammate with the mod who is not a wingman yet: ASK is the only way to ask him since 0.8.0.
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

        private static void RefreshWingmen()
        {
            List<FriendEntry> online = Wingmen.Online();
            // You first (your own colour), then the wingmen on the server, then the other teammates with the mod.
            var players = new List<(ulong id, PlayerRowKind kind)>();
            if (PingService.Self != 0) players.Add((PingService.Self, PlayerRowKind.You));
            players.AddRange(online.Select(e => (e.SteamId, PlayerRowKind.Wingman)));
            players.AddRange(Wingmen.OtherModdedTeammates().Select(id => (id, PlayerRowKind.Teammate)));
            while (wingmanRows.Count < players.Count) wingmanRows.Add(WingmanRowFor(wingmenList.Content, wingmanRows.Count));
            var lines = new List<RowLine>();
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
                // Phase 13: no right group; the name is cut before REMOVE / ASK and the scrollbar (RowLine).
                r.Ui.Line.Set(null);
                lines.Add(r.Ui.Line);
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
            RowLine.Columns("WING", lines);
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
