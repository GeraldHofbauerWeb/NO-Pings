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
        private static TextMeshProUGUI bindingsText, statusText;

        [HarmonyPatch(typeof(VirtualMFD), "Start")]
        internal static class StartPatch
        {
            private static void Postfix(VirtualMFD __instance) => TryInstall(__instance);
        }

        /// <summary>Installs the tab if the panel came up without it (mod loaded late), and keeps its text current.</summary>
        internal static void Tick()
        {
            if (Time.unscaledTime < nextCheck) return;
            nextCheck = Time.unscaledTime + 1f;
            if (screen == null && !failed && DynamicMap.mapMaximized)
            {
                VirtualMFD mfd = Object.FindObjectOfType<VirtualMFD>();
                if (mfd != null) TryInstall(mfd);
            }
            if (screen != null && screen.isActive) Refresh();
        }

        internal static void Refresh()
        {
            foreach ((ConfigEntry<bool> entry, TextMeshProUGUI state) in toggles)
            {
                state.text = entry.Value ? "ON" : "OFF";
                state.color = entry.Value ? onColor : offColor;
            }
            if (bindingsText != null) bindingsText.text = PingInput.Describe();
            if (statusText != null)
            {
                int own = PingService.Self != 0 ? PingService.Book.Of(PingService.Self).Count : 0;
                statusText.text = "Your pings: " + own + "\nTeammates with NO-Pings: " +
                                  (SteamTransport.Ready ? SteamTransport.ModdedCount.ToString() : "Steam off");
            }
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
            var go = new GameObject("NO-Pings settings", typeof(RectTransform));
            go.transform.SetParent(content, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(14, 14);
            rt.offsetMax = new Vector2(-14, -14);
            var layout = go.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 6;
            layout.childAlignment = TextAnchor.UpperLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            Label(go.transform, "NO-PINGS", 22, 30);
            Label(go.transform, "Show", 16, 22).color = offColor;
            AddToggle(go.transform, "Player pings", Plugin.ShowPlayerPings);
            AddToggle(go.transform, "Mission targets*", Plugin.ShowMissionTargets);
            AddToggle(go.transform, "Accepted requests*", Plugin.ShowAcceptedRequests);
            AddToggle(go.transform, "Objectives*", Plugin.ShowObjectives);
            Label(go.transform, "* needs a server with NO-Pings (later)", 13, 18).color = offColor;
            Spacer(go.transform, 6);
            Row(go.transform, "Clear my pings", out _, () => { if (PingService.ClearOwn() > 0) Sounds.Play(PingSound.ClearAll); });
            Spacer(go.transform, 6);
            Label(go.transform, "Bindings", 16, 22).color = offColor;
            bindingsText = Label(go.transform, PingInput.Describe(), 15, 64);
            statusText = Label(go.transform, "", 15, 44);
            statusText.color = offColor;
        }

        private static TextMeshProUGUI Label(Transform parent, string text, float size, float height)
        {
            TextMeshProUGUI t = Ui.Text(parent, "Label", size, TextAlignmentOptions.TopLeft);
            t.text = text;
            t.color = Color.white;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.outlineWidth = 0;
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

        /// <summary>A clickable row: a dark bar with the text on the left and, for toggles, ON/OFF on the right.</summary>
        private static void Row(Transform parent, string text, out TextMeshProUGUI state, Action onClick)
        {
            var go = new GameObject("Row " + text, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var bg = go.AddComponent<Image>();
            bg.color = new Color(0, 0, 0, 0.45f);
            bg.raycastTarget = true;
            go.AddComponent<LayoutElement>().minHeight = 34;
            go.AddComponent<ClickRow>().OnClick = onClick;

            TextMeshProUGUI label = Ui.Text(go.transform, "Text", 16, TextAlignmentOptions.MidlineLeft);
            label.text = text;
            label.color = Color.white;
            label.outlineWidth = 0;
            Stretch(label.rectTransform, 10, -60);

            state = Ui.Text(go.transform, "State", 16, TextAlignmentOptions.MidlineRight);
            state.outlineWidth = 0;
            Stretch(state.rectTransform, 10, -10);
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
