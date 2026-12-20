using System;
using System.Collections.Generic;
using System.Text;
using BepInEx.Configuration;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace NOPings.Game
{
    // The "PNG" tab on the map's left side panel. The phase 0 dump shows VirtualMFD's left column with PALA, MAP and
    // HUD and three buttons without a screen (index 3-5); the bottom right one (rightButtons[5]) stays free for the
    // phase 2 WP tab. VirtualMFD.SetupButtons (0.35 IL) calls MFDScreen.Setup for every button with a screen and
    // disables the others; PressLeftButton shows and hides screens by index. So the tab is a clone of the HUD tab's
    // screen (its frame and background), emptied of the game's content and scripts, put into leftScreens[3], with
    // button 3 enabled again. The rows are the mod's own, in the game's font and the HUD tab's on/off colours.
    // Two pages (Gerry, 2026-12-20): "Pings", shown whenever the screen opens, lists the active pings (kind, sender,
    // distance, time left; a click centres the map on it with DynamicMap.SetMapTarget, as the game's own objective and
    // unit group lists do; own pings have a remove button); "Settings" holds what shows, the lifetimes, the pings per
    // player and the sounds. The keys are in the game's controls settings (RewiredActions), so the tab only points there.
    internal static class SettingsTab
    {
        private const string ShortName = "PNG";
        private static readonly int[] FreeButtons = { 3, 4, 5 };

        private static readonly AccessTools.FieldRef<VirtualMFD, List<MFDScreen>> leftScreens =
            AccessTools.FieldRefAccess<VirtualMFD, List<MFDScreen>>("leftScreens");
        private static readonly AccessTools.FieldRef<VirtualMFD, List<Button>> leftButtons =
            AccessTools.FieldRefAccess<VirtualMFD, List<Button>>("leftButtons");
        private static readonly AccessTools.FieldRef<VirtualMFD, Vector3> hidePos =
            AccessTools.FieldRefAccess<VirtualMFD, Vector3>("hidePos");

        private static MFDScreen screen;
        private static VirtualMFD installedOn;
        private static bool failed;
        private static float nextCheck;
        private static Color onColor = new Color(0.5f, 1f, 0.51f), offColor = new Color(0.5f, 0.5f, 0.5f);
        private static readonly List<(ConfigEntry<bool> entry, TextMeshProUGUI state)> toggles = new List<(ConfigEntry<bool>, TextMeshProUGUI)>();
        private static readonly List<Action> stepperRefreshers = new List<Action>();
        private static TextMeshProUGUI statusText, emptyText, moreText;
        private static GameObject pingsPage, settingsPage;
        private static (Image bg, TextMeshProUGUI text) pingsTab, settingsTab;
        private static bool showingPings = true;
        private static bool wasActive;
        private static int listedRevision = -1;
        private static float nextListRefresh;
        private const int MaxRows = 8;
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
            private static void Postfix(VirtualMFD __instance) => TryInstall(__instance);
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
            foreach ((ConfigEntry<bool> entry, TextMeshProUGUI state) in toggles)
            {
                state.text = entry.Value ? "ON" : "OFF";
                state.color = entry.Value ? onColor : offColor;
            }
            foreach (Action a in stepperRefreshers) a();
            if (statusText != null)
            {
                int own = PingService.Self != 0 ? PingService.Book.Of(PingService.Self).Count : 0;
                statusText.text = "Your pings: " + own + "   Teammates with NO-Pings: " +
                                  (SteamTransport.Ready ? SteamTransport.ModdedCount.ToString() : "Steam off");
            }
        }

        private static void ShowPage(bool pings)
        {
            showingPings = pings;
            if (pingsPage != null) pingsPage.SetActive(pings);
            if (settingsPage != null) settingsPage.SetActive(!pings);
            Highlight(pingsTab, pings);
            Highlight(settingsTab, !pings);
            listedRevision = -1;
            Refresh();
        }

        /// <summary>The active page's tab: filled in the on colour with dark text; the other one dark with grey text.</summary>
        private static void Highlight((Image bg, TextMeshProUGUI text) tab, bool on)
        {
            if (tab.bg == null) return;
            tab.bg.color = on ? new Color(onColor.r, onColor.g, onColor.b, 0.85f) : new Color(0, 0, 0, 0.45f);
            tab.text.color = on ? new Color(0.05f, 0.05f, 0.05f, 1f) : offColor;
            tab.text.fontStyle = on ? FontStyles.Bold : FontStyles.Normal;
        }

        /// <summary>Fills the row pool from the ping book: newest first, own and teammates', as the display toggles allow.</summary>
        private static void RefreshList()
        {
            if (pingsPage == null) return;
            bool haveViewer = GameContext.TryViewerPosition(out GlobalPosition viewer);
            List<NOPings.Core.PingRow> list = NOPings.Core.PingList.Rows(PingService.Book, PingService.Now, PingService.Self,
                p => { GlobalPosition at = PingPositions.Map(p); return (at.x, at.z); }, GameContext.NameOf,
                haveViewer ? ((double)viewer.x, (double)viewer.z) : ((double, double)?)null, PingService.Shows);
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
                r.Shape.color = Ui.ColorFor(row.Ping.Kind);
                r.Who.text = row.KindLabel + "  " + row.Sender;
                r.Distance.text = row.DistanceLabel;
                r.Left.text = row.RemainingLabel;
                if (r.Remove.activeSelf != row.Own) r.Remove.SetActive(row.Own);
            }
            emptyText.gameObject.SetActive(list.Count == 0);
            int more = list.Count - rows.Count;
            moreText.gameObject.SetActive(more > 0);
            if (more > 0) moreText.text = "+" + more + " more";
        }

        private static void TryInstall(VirtualMFD mfd)
        {
            if (mfd == null || (installedOn == mfd && screen != null)) return;
            try
            {
                Install(mfd);
            }
            catch (Exception e)
            {
                failed = true;
                Plugin.Log.LogError("Settings tab not installed: " + e);
            }
        }

        private static void Install(VirtualMFD mfd)
        {
            List<MFDScreen> screens = leftScreens(mfd);
            List<Button> buttons = leftButtons(mfd);
            if (screens == null || buttons == null) throw new InvalidOperationException("VirtualMFD has no left column");
            int index = -1;
            foreach (int i in FreeButtons)
            {
                if (i < buttons.Count && buttons[i] != null && (i >= screens.Count || screens[i] == null))
                {
                    index = i;
                    break;
                }
            }
            if (index < 0)
            {
                failed = true;
                Plugin.Log.LogWarning("Settings tab: no free button on the map's left side panel.");
                return;
            }
            MFDScreen source = FindSource(screens);
            if (source == null) throw new InvalidOperationException("no screen to copy on the left side panel");
            int sourceIndex = screens.IndexOf(source);
            Button sourceButton = sourceIndex < buttons.Count ? buttons[sourceIndex] : null;
            Button button = buttons[index];
            HarvestColors();

            // Cloned under an inactive holder, so none of the game's scripts on the copy (the HUD tab's HUDOptions is a
            // scene singleton) wakes up before it is removed.
            var holder = new GameObject("NO-Pings holder");
            holder.SetActive(false);
            GameObject clone = Object.Instantiate(source.gameObject, holder.transform);
            clone.name = "MFD_NOPings";
            MFDScreen tab = clone.GetComponent<MFDScreen>();
            if (tab == null) tab = clone.GetComponentInChildren<MFDScreen>(true);
            if (tab == null) throw new InvalidOperationException("the copy has no MFDScreen");
            StripGameScripts(clone, tab);
            Transform content = tab.displayPanel != null && tab.displayPanel.transform.IsChildOf(clone.transform)
                ? tab.displayPanel.transform
                : clone.transform;
            ClearContent(content);
            BuildContent(content);

            tab.aircraftOnly = false;
            tab.label = FindOnButton(source.label, sourceButton, button, tab.label, clone.transform);
            tab.highlight = FindOnButton(source.highlight, sourceButton, button, tab.highlight, clone.transform);
            if (tab.label == null) throw new InvalidOperationException("no label for the tab button");
            if (tab.highlight == null)
            {
                // ShowScreen and CloseScreen switch the highlight; give it one that shows nothing.
                tab.highlight = Ui.Image(button.transform, "NO-Pings highlight", null, Vector2.zero);
                tab.highlight.enabled = false;
            }

            Transform parent = source.transform.parent;
            clone.transform.SetParent(parent, false);
            clone.transform.SetSiblingIndex(source.transform.GetSiblingIndex() + 1);
            clone.transform.localScale = source.transform.localScale;
            Object.Destroy(holder);

            while (screens.Count <= index) screens.Add(null);
            screens[index] = tab;
            tab.Setup(mfd, ShortName);
            button.enabled = true;
            if (!WiredToPress(button))
            {
                Button b = button;
                button.onClick.AddListener(() => mfd.PressLeftButton(b));
            }
            clone.SetActive(true);
            tab.CloseScreen(-hidePos(mfd));
            screen = tab;
            installedOn = mfd;
            Refresh();
            Plugin.Log.LogInfo("Settings tab \"" + ShortName + "\" installed on left button " + index + " (copy of " + source.name + ").");
            if (Plugin.DebugOutput.Value) Plugin.Debug("settings tab layout:\n" + Tree(clone.transform, 0));
        }

        private static MFDScreen FindSource(List<MFDScreen> screens)
        {
            foreach (MFDScreen s in screens)
                if (s != null && s.name == "MFD_HUDOptions") return s;
            foreach (MFDScreen s in screens)
                if (s != null && s.shortName == "HUD") return s;
            foreach (MFDScreen s in screens)
                if (s != null) return s;
            return null;
        }

        /// <summary>The HUD tab's toggle colours (HUDOptions_ToggleButton.colorIsOn/colorIsOff), if it is there.</summary>
        private static void HarvestColors()
        {
            HUDOptions hud = HUDOptions.i;
            HUDOptions_ToggleButton sample = null;
            if (hud != null && hud.listModes != null && hud.listModes.Count > 0) sample = hud.listModes[0];
            if (sample == null && hud != null && hud.buttonPrefab != null) sample = hud.buttonPrefab.GetComponent<HUDOptions_ToggleButton>();
            if (sample == null) return;
            var t = Traverse.Create(sample);
            onColor = t.Field<Color>("colorIsOn").Value;
            offColor = t.Field<Color>("colorIsOff").Value;
        }

        /// <summary>Removes every game script from the copy except its MFDScreen; Unity's UI components stay.</summary>
        private static void StripGameScripts(GameObject clone, MFDScreen keep)
        {
            System.Reflection.Assembly game = typeof(MFDScreen).Assembly;
            foreach (MonoBehaviour mb in clone.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (mb == null || mb == keep || mb.GetType().Assembly != game) continue;
                try { Object.DestroyImmediate(mb); }
                catch (Exception e) { Plugin.Log.LogWarning("Settings tab: could not remove " + mb.GetType().Name + ": " + e.Message); }
            }
            // Buttons and toggles in the copy still call into the game's HUD options; they go with the content, and
            // whatever stays must not call anything.
            foreach (Button b in clone.GetComponentsInChildren<Button>(true)) b.onClick = new Button.ButtonClickedEvent();
            foreach (Toggle t in clone.GetComponentsInChildren<Toggle>(true)) t.onValueChanged = new Toggle.ToggleEvent();
        }

        /// <summary>Removes the HUD tab's rows; children that are only decoration (frame, background) stay.</summary>
        private static void ClearContent(Transform content)
        {
            for (int i = content.childCount - 1; i >= 0; i--)
            {
                Transform child = content.GetChild(i);
                bool hasContent = child.GetComponentInChildren<Selectable>(true) != null || child.GetComponentInChildren<TMP_Text>(true) != null ||
                                  child.GetComponentInChildren<Text>(true) != null || child.GetComponentInChildren<ScrollRect>(true) != null ||
                                  child.GetComponentInChildren<LayoutGroup>(true) != null;
                if (hasContent) Object.DestroyImmediate(child.gameObject);
            }
            foreach (LayoutGroup g in content.GetComponents<LayoutGroup>()) Object.DestroyImmediate(g);
            foreach (ContentSizeFitter f in content.GetComponents<ContentSizeFitter>()) Object.DestroyImmediate(f);
        }

        private static void BuildContent(Transform content)
        {
            toggles.Clear();
            stepperRefreshers.Clear();
            rows.Clear();
            GameObject root = Column(content, "NO-Pings screen");
            var rt = (RectTransform)root.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(14, 14);
            rt.offsetMax = new Vector2(-14, -14);

            Label(root.transform, "NO-PINGS", 22, 30);
            var bar = new GameObject("Tabs", typeof(RectTransform));
            bar.transform.SetParent(root.transform, false);
            var h = bar.AddComponent<HorizontalLayoutGroup>();
            h.spacing = 6;
            h.childControlWidth = h.childControlHeight = true;
            h.childForceExpandWidth = true;
            h.childForceExpandHeight = true;
            LayoutElement barSize = bar.AddComponent<LayoutElement>();
            barSize.minHeight = barSize.preferredHeight = 32;
            // A group that force-expands its children reports itself as flexible to the column around it; without a
            // flexible height of 0 here the bar took all the free height of the screen (0.2.3, Gerry's screenshot).
            barSize.flexibleHeight = 0;
            pingsTab = TabButton(bar.transform, "PINGS", () => ShowPage(pings: true));
            settingsTab = TabButton(bar.transform, "SETTINGS", () => ShowPage(pings: false));

            // Pings page
            pingsPage = Column(root.transform, "Pings page");
            for (int i = 0; i < MaxRows; i++) rows.Add(PingRowUi(pingsPage.transform, i));
            emptyText = Label(pingsPage.transform, "No active pings.", 15, 24);
            emptyText.color = offColor;
            moreText = Label(pingsPage.transform, "", 14, 20);
            moreText.color = offColor;
            Spacer(pingsPage.transform, 4);
            Row(pingsPage.transform, "Clear my pings", out _, () => { if (PingService.ClearOwn() > 0) Sounds.Play(PingSound.ClearAll); });
            statusText = Label(pingsPage.transform, "", 13, 34);
            statusText.color = offColor;

            // Settings page
            settingsPage = Column(root.transform, "Settings page");
            Label(settingsPage.transform, "Show", 15, 20).color = offColor;
            AddToggle(settingsPage.transform, "Player pings", Plugin.ShowPlayerPings);
            AddToggle(settingsPage.transform, "Mission targets*", Plugin.ShowMissionTargets);
            AddToggle(settingsPage.transform, "Accepted requests*", Plugin.ShowAcceptedRequests);
            AddToggle(settingsPage.transform, "Objectives*", Plugin.ShowObjectives);
            Label(settingsPage.transform, "* needs a server with NO-Pings (later)", 13, 18).color = offColor;
            Label(settingsPage.transform, "Lifetime (all pings, yours too)", 15, 20).color = offColor;
            AddStepper(settingsPage.transform, "Ground ping", NOPings.Core.Stepper.Lifetimes, () => Plugin.GroundLifetime.Value,
                v => Plugin.GroundLifetime.Value = (float)v, NOPings.Core.Stepper.Duration);
            AddStepper(settingsPage.transform, "Target designation", NOPings.Core.Stepper.Lifetimes, () => Plugin.TargetLifetime.Value,
                v => Plugin.TargetLifetime.Value = (float)v, NOPings.Core.Stepper.Duration);
            AddStepper(settingsPage.transform, "Pings per player", NOPings.Core.Stepper.PingsPerPlayer, () => Plugin.MaxPerPlayer.Value,
                v => Plugin.MaxPerPlayer.Value = (int)v, v => ((int)v).ToString());
            AddToggle(settingsPage.transform, "Ping sounds", Plugin.PingSounds);
            Label(settingsPage.transform, "Keys: Controls > Edit bindings > NO-Pings. Hold the Ping modifier (Alt) with Select to " +
                                          "ping, with Cancel to unping the last (hold: clear all), or left-click the map with it.", 13, 50).color = offColor;

            showingPings = true;
            settingsPage.SetActive(false);
            Highlight(pingsTab, true);
            Highlight(settingsTab, false);
        }

        private static GameObject Column(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var layout = go.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 5;
            layout.childAlignment = TextAnchor.UpperLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            return go;
        }

        private static TextMeshProUGUI Label(Transform parent, string text, float size, float height)
        {
            TextMeshProUGUI t = Ui.Text(parent, "Label", size, TextAlignmentOptions.TopLeft, outline: false);
            t.text = text;
            t.color = Color.white;
            t.textWrappingMode = TextWrappingModes.Normal;
            var le = t.gameObject.AddComponent<LayoutElement>();
            le.minHeight = le.preferredHeight = height;
            return t;
        }

        private static void Spacer(Transform parent, float height)
        {
            var go = new GameObject("Spacer", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            go.AddComponent<LayoutElement>().minHeight = height;
        }

        private static (Image, TextMeshProUGUI) TabButton(Transform parent, string text, Action onClick)
        {
            var go = new GameObject("Tab " + text, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var bg = go.AddComponent<Image>();
            bg.raycastTarget = true;
            // Without a size of its own a sprite-less image in a layout group is 0 high: the text shows, the click
            // area does not (0.2.2: "can't switch to Settings").
            var le = go.AddComponent<LayoutElement>();
            le.minHeight = le.preferredHeight = 32;
            le.flexibleWidth = 1;
            le.flexibleHeight = 0;
            go.AddComponent<ClickRow>().OnClick = onClick;
            TextMeshProUGUI label = Ui.Text(go.transform, "Text", 15, TextAlignmentOptions.Center, outline: false);
            label.text = text;
            Stretch(label.rectTransform, 4, -4);
            return (bg, label);
        }

        private static void AddToggle(Transform parent, string text, ConfigEntry<bool> entry)
        {
            Row(parent, text, out TextMeshProUGUI state, () =>
            {
                entry.Value = !entry.Value;
                PingService.ApplyConfig();
                Refresh();
            });
            toggles.Add((entry, state));
        }

        /// <summary>A row with the value between two arrows that step through <paramref name="steps"/>.</summary>
        private static void AddStepper(Transform parent, string text, double[] steps, Func<double> get, Action<double> set, Func<double, string> format)
        {
            GameObject go = Bar(parent, "Stepper " + text, 30);
            TextMeshProUGUI label = Ui.Text(go.transform, "Text", 15, TextAlignmentOptions.MidlineLeft, outline: false);
            label.text = text;
            Place(label.rectTransform, 0, 0.55f, 10, 0);
            TextMeshProUGUI value = Ui.Text(go.transform, "Value", 15, TextAlignmentOptions.Center, outline: false);
            Place(value.rectTransform, 0.55f, 1, 26, -26);
            Image down = IconButton(go.transform, "Down", Ui.Arrow, 180, () => Step(-1));
            Place(down.rectTransform, 0.55f, 0.55f, 2, 26);
            Image up = IconButton(go.transform, "Up", Ui.Arrow, 0, () => Step(1));
            Place(up.rectTransform, 1, 1, -26, -2);

            void Step(int direction)
            {
                double next = NOPings.Core.Stepper.Step(steps, get(), direction);
                if (Math.Abs(next - get()) < 1e-6) return;
                set(next);
                PingService.ApplyConfig();
                Refresh();
            }

            stepperRefreshers.Add(() =>
            {
                double v = get();
                value.text = format(v);
                down.color = NOPings.Core.Stepper.AtStart(steps, v) ? offColor : Color.white;
                up.color = NOPings.Core.Stepper.AtEnd(steps, v) ? offColor : Color.white;
            });
        }

        private static PingListRow PingRowUi(Transform parent, int index)
        {
            GameObject go = Bar(parent, "Ping row " + index, 28);
            var r = new PingListRow { Go = go };
            go.AddComponent<ClickRow>().OnClick = () => CentreMapOn(r.Ping);
            r.Shape = Ui.Image(go.transform, "Shape", Ui.Ring, new Vector2(16, 16));
            r.Shape.preserveAspect = true;
            Place(r.Shape.rectTransform, 0, 0, 6, 22);
            r.Who = Ui.Text(go.transform, "Who", 14, TextAlignmentOptions.MidlineLeft, outline: false);
            Place(r.Who.rectTransform, 0, 0.42f, 28, 0);
            r.Who.overflowMode = TextOverflowModes.Ellipsis;
            r.Distance = Ui.Text(go.transform, "Distance", 14, TextAlignmentOptions.MidlineRight, outline: false);
            Place(r.Distance.rectTransform, 0.42f, 0.8f, 0, 0);
            r.Left = Ui.Text(go.transform, "Left", 14, TextAlignmentOptions.MidlineRight, outline: false);
            Place(r.Left.rectTransform, 0.8f, 1, 0, -30);
            Image remove = IconButton(go.transform, "Remove", Ui.Cross, 0, () =>
            {
                if (r.Ping != null && PingService.RemoveOwn(r.Ping.Id)) Sounds.Play(PingSound.UnpingLast);
            });
            Place(remove.rectTransform, 1, 1, -26, -4);
            r.Remove = remove.gameObject;
            go.SetActive(false);
            return r;
        }

        /// <summary>Centres the map on a ping, the way the game's objective list does (DynamicMap.SetMapTarget).</summary>
        private static void CentreMapOn(NOPings.Core.Ping ping)
        {
            DynamicMap map = DynamicMap.i;
            if (ping == null || map == null) return;
            map.SetMapTarget(PingPositions.Map(ping));
        }

        /// <summary>A clickable row: a dark bar with the text on the left and, for toggles, ON/OFF on the right.</summary>
        private static void Row(Transform parent, string text, out TextMeshProUGUI state, Action onClick)
        {
            GameObject go = Bar(parent, "Row " + text, 30);
            go.AddComponent<ClickRow>().OnClick = onClick;
            TextMeshProUGUI label = Ui.Text(go.transform, "Text", 15, TextAlignmentOptions.MidlineLeft, outline: false);
            label.text = text;
            label.color = Color.white;
            Stretch(label.rectTransform, 10, -60);
            state = Ui.Text(go.transform, "State", 15, TextAlignmentOptions.MidlineRight, outline: false);
            Stretch(state.rectTransform, 10, -10);
        }

        /// <summary>A dark bar of a fixed height in a column; its image takes the clicks.</summary>
        private static GameObject Bar(Transform parent, string name, float height)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var bg = go.AddComponent<Image>();
            bg.color = new Color(0, 0, 0, 0.45f);
            bg.raycastTarget = true;
            var le = go.AddComponent<LayoutElement>();
            le.minHeight = le.preferredHeight = height;
            return go;
        }

        /// <summary>A small clickable picture (arrow, cross) inside a row; it takes the click before the row.</summary>
        private static Image IconButton(Transform parent, string name, Sprite sprite, float angle, Action onClick)
        {
            Image image = Ui.Image(parent, name, sprite, Vector2.zero);
            image.raycastTarget = true;
            image.preserveAspect = true;
            image.rectTransform.localEulerAngles = new Vector3(0, 0, angle);
            image.gameObject.AddComponent<ClickRow>().OnClick = onClick;
            return image;
        }

        /// <summary>Horizontal anchors from <paramref name="from"/> to <paramref name="to"/> with pixel offsets, full height.</summary>
        private static void Place(RectTransform rt, float from, float to, float left, float right)
        {
            rt.anchorMin = new Vector2(from, 0);
            rt.anchorMax = new Vector2(to, 1);
            rt.offsetMin = new Vector2(left, 3);
            rt.offsetMax = new Vector2(right, -3);
        }

        private static void Stretch(RectTransform rt, float left, float right)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, 0);
            rt.offsetMax = new Vector2(right, 0);
        }

        /// <summary>
        /// The tab button's label or highlight. On the HUD tab they sit on its button (MFDScreen.label and highlight
        /// point there, outside the screen), so the copy would still point at the HUD button's: take the element at
        /// the same place under the new button, or a copy of the HUD button's.
        /// </summary>
        private static T FindOnButton<T>(T sourceElement, Button sourceButton, Button button, T cloned, Transform clone) where T : Component
        {
            if (cloned != null && cloned.transform.IsChildOf(clone)) return cloned;
            if (sourceElement == null) return button.GetComponentInChildren<T>(true);
            if (sourceButton != null && sourceElement.transform.IsChildOf(sourceButton.transform))
            {
                string path = RelativePath(sourceButton.transform, sourceElement.transform);
                Transform same = path.Length == 0 ? button.transform : button.transform.Find(path);
                if (same != null && same.GetComponent<T>() != null) return same.GetComponent<T>();
                GameObject copy = Object.Instantiate(sourceElement.gameObject, button.transform, false);
                copy.name = sourceElement.gameObject.name;
                return copy.GetComponent<T>();
            }
            return button.GetComponentInChildren<T>(true);
        }

        private static string RelativePath(Transform root, Transform t)
        {
            var parts = new List<string>();
            for (Transform p = t; p != null && p != root; p = p.parent) parts.Insert(0, p.name);
            return string.Join("/", parts);
        }

        private static bool WiredToPress(Button button)
        {
            int n = button.onClick.GetPersistentEventCount();
            for (int i = 0; i < n; i++)
                if (button.onClick.GetPersistentMethodName(i) == nameof(VirtualMFD.PressLeftButton)) return true;
            return false;
        }

        private static string Tree(Transform t, int depth)
        {
            var sb = new StringBuilder();
            sb.Append(' ', depth * 2).Append(t.name).Append(t.gameObject.activeSelf ? "" : " (inactive)");
            foreach (Component c in t.GetComponents<Component>())
                if (c != null && !(c is Transform)) sb.Append(" [").Append(c.GetType().Name).Append(']');
            sb.Append('\n');
            if (depth < 6)
                for (int i = 0; i < t.childCount; i++) sb.Append(Tree(t.GetChild(i), depth + 1));
            return sb.ToString();
        }

        /// <summary>Calls back on a left click; the row's image is the raycast target.</summary>
        internal sealed class ClickRow : MonoBehaviour, IPointerClickHandler
        {
            internal Action OnClick;

            public void OnPointerClick(PointerEventData eventData)
            {
                if (eventData.button != PointerEventData.InputButton.Left) return;
                try { OnClick?.Invoke(); }
                catch (Exception e) { Plugin.Log.LogError("Settings tab: " + e); }
            }
        }
    }
}
