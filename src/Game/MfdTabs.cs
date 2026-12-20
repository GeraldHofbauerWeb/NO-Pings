using System;
using System.Collections.Generic;
using System.Text;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace NOPings.Game
{
    // Puts a screen of the mod on a free button of the map's side panels (VirtualMFD). The phase 0 dump shows each column
    // with three screens and three buttons without one. VirtualMFD.SetupButtons (0.35 IL) calls MFDScreen.Setup for every
    // button with a screen and disables the others; PressLeftButton/PressRightButton show and hide screens by index (the
    // left ones at -hidePos/-showPos, the right ones at +hidePos/+showPos). So a tab is a clone of one of the game's
    // screens (its frame and background), emptied of the game's content and scripts, put into the screen list at that
    // index, with the button enabled again. The mod builds the content itself.
    internal static class MfdTabs
    {
        private static readonly AccessTools.FieldRef<VirtualMFD, List<MFDScreen>> leftScreens = AccessTools.FieldRefAccess<VirtualMFD, List<MFDScreen>>("leftScreens");
        private static readonly AccessTools.FieldRef<VirtualMFD, List<Button>> leftButtons = AccessTools.FieldRefAccess<VirtualMFD, List<Button>>("leftButtons");
        private static readonly AccessTools.FieldRef<VirtualMFD, List<MFDScreen>> rightScreens = AccessTools.FieldRefAccess<VirtualMFD, List<MFDScreen>>("rightScreens");
        private static readonly AccessTools.FieldRef<VirtualMFD, List<Button>> rightButtons = AccessTools.FieldRefAccess<VirtualMFD, List<Button>>("rightButtons");
        private static readonly AccessTools.FieldRef<VirtualMFD, Vector3> hidePos = AccessTools.FieldRefAccess<VirtualMFD, Vector3>("hidePos");

        /// <summary>
        /// Installs a tab on the first free button of <paramref name="freeButtons"/>. Returns the tab's screen, or null when
        /// none of them is free (logged). Throws when the panel's layout is not what the mod knows.
        /// </summary>
        internal static MFDScreen Install(VirtualMFD mfd, bool right, int[] freeButtons, string shortName, Func<List<MFDScreen>, MFDScreen> findSource,
            Action<Transform, MFDScreen> build, string what)
        {
            List<MFDScreen> screens = right ? rightScreens(mfd) : leftScreens(mfd);
            List<Button> buttons = right ? rightButtons(mfd) : leftButtons(mfd);
            if (screens == null || buttons == null) throw new InvalidOperationException("VirtualMFD has no " + (right ? "right" : "left") + " column");
            int index = -1;
            foreach (int i in freeButtons)
            {
                if (i < buttons.Count && buttons[i] != null && (i >= screens.Count || screens[i] == null))
                {
                    index = i;
                    break;
                }
            }
            if (index < 0)
            {
                Plugin.Log.LogWarning(what + ": no free button on the map's " + (right ? "right" : "left") + " side panel.");
                return null;
            }
            MFDScreen source = findSource(screens);
            if (source == null) throw new InvalidOperationException("no screen to copy on that side panel");
            int sourceIndex = screens.IndexOf(source);
            Button sourceButton = sourceIndex >= 0 && sourceIndex < buttons.Count ? buttons[sourceIndex] : null;
            Button button = buttons[index];
            TabUi.HarvestColors();

            // Cloned under an inactive holder, so none of the game's scripts on the copy (HUDOptions or TargetListSelector
            // are scene singletons) wakes up before it is removed.
            var holder = new GameObject("NO-Pings holder");
            holder.SetActive(false);
            GameObject clone = Object.Instantiate(source.gameObject, holder.transform);
            clone.name = "MFD_NOPings_" + shortName;
            MFDScreen tab = clone.GetComponent<MFDScreen>();
            if (tab == null) tab = clone.GetComponentInChildren<MFDScreen>(true);
            if (tab == null) throw new InvalidOperationException("the copy has no MFDScreen");
            StripGameScripts(clone, tab, what);
            Transform content = tab.displayPanel != null && tab.displayPanel.transform.IsChildOf(clone.transform) ? tab.displayPanel.transform : clone.transform;
            ClearContent(content);
            build(content, source);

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
            tab.Setup(mfd, shortName);
            button.enabled = true;
            if (!WiredToPress(button, right))
            {
                Button b = button;
                if (right) button.onClick.AddListener(() => mfd.PressRightButton(b));
                else button.onClick.AddListener(() => mfd.PressLeftButton(b));
            }
            clone.SetActive(true);
            tab.CloseScreen(right ? hidePos(mfd) : -hidePos(mfd));
            Plugin.Log.LogInfo(what + " \"" + shortName + "\" installed on " + (right ? "right" : "left") + " button " + index + " (copy of " + source.name + ").");
            if (Plugin.DebugOutput.Value) Plugin.Debug(what + " layout:\n" + Tree(clone.transform, 0));
            return tab;
        }

        /// <summary>The first screen named <paramref name="name"/>, else the one with <paramref name="shortName"/>, else any.</summary>
        internal static MFDScreen Find(List<MFDScreen> screens, string name, string shortName)
        {
            foreach (MFDScreen s in screens)
                if (s != null && s.name == name) return s;
            foreach (MFDScreen s in screens)
                if (s != null && s.shortName == shortName) return s;
            foreach (MFDScreen s in screens)
                if (s != null) return s;
            return null;
        }

        /// <summary>
        /// Removes every game script from the copy except its MFDScreen and the theme appliers (phase 7: the frame follows a
        /// theme change like the game's screens); Unity's UI components stay.
        /// </summary>
        private static void StripGameScripts(GameObject clone, MFDScreen keep, string what)
        {
            System.Reflection.Assembly game = typeof(MFDScreen).Assembly;
            foreach (MonoBehaviour mb in clone.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (mb == null || mb == keep || mb.GetType().Assembly != game || mb is NuclearOption.UIStyleSystem.StyleApplierBase) continue;
                try { Object.DestroyImmediate(mb); }
                catch (Exception e) { Plugin.Log.LogWarning(what + ": could not remove " + mb.GetType().Name + ": " + e.Message); }
            }
            // Buttons and toggles in the copy still call into the game's screen; they go with the content, and whatever
            // stays must not call anything.
            foreach (Button b in clone.GetComponentsInChildren<Button>(true)) b.onClick = new Button.ButtonClickedEvent();
            foreach (Toggle t in clone.GetComponentsInChildren<Toggle>(true)) t.onValueChanged = new Toggle.ToggleEvent();
        }

        /// <summary>Removes the game's rows; children that are only decoration (frame, background) stay.</summary>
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

        /// <summary>
        /// The tab button's label or highlight. On the game's tabs they sit on the button (MFDScreen.label and highlight
        /// point there, outside the screen), so the copy would still point at the source button's: take the element at the
        /// same place under the new button, or a copy of the source button's.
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

        private static bool WiredToPress(Button button, bool right)
        {
            string method = right ? nameof(VirtualMFD.PressRightButton) : nameof(VirtualMFD.PressLeftButton);
            int n = button.onClick.GetPersistentEventCount();
            for (int i = 0; i < n; i++)
                if (button.onClick.GetPersistentMethodName(i) == method) return true;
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
    }
}
