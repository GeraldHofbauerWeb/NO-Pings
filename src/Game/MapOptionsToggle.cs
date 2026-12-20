using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace NOPings.Game
{
    // "Display wingman info" on the game's MAP tab (MFD_MapOptions, MapOptions.screen), next to its own toggles and in
    // their style (Seb, 2026-12-20). The game's toggles are MapOptions_ToggleButton (0.35 IL): a click calls Toggle(),
    // which invokes OnToggleMethod (a UnityEvent wired to MapOptions.ToggleShow...) and flips Set(status), which colours
    // it; Start() reads the start state by reflection from the field named variableName on the MonoBehaviour script. So a
    // copy of one of them, with its own event, its own label and a small holder for the field, is a toggle of the game's
    // own kind. It goes into the same column (after the copied toggle, if a layout group arranges them; else below the
    // lowest one). If no toggle is found, the WP tab's Wingmen page carries the switch instead.
    internal static class MapOptionsToggle
    {
        private static readonly AccessTools.FieldRef<MapOptions_ToggleButton, TextMeshProUGUI> label =
            AccessTools.FieldRefAccess<MapOptions_ToggleButton, TextMeshProUGUI>("label");
        private static readonly AccessTools.FieldRef<MapOptions_ToggleButton, MonoBehaviour> script =
            AccessTools.FieldRefAccess<MapOptions_ToggleButton, MonoBehaviour>("script");
        private static readonly AccessTools.FieldRef<MapOptions_ToggleButton, string> variableName =
            AccessTools.FieldRefAccess<MapOptions_ToggleButton, string>("variableName");
        private static readonly AccessTools.FieldRef<MapOptions_ToggleButton, List<MapOptions_ToggleButton>> otherButtons =
            AccessTools.FieldRefAccess<MapOptions_ToggleButton, List<MapOptions_ToggleButton>>("otherButtons");

        /// <summary>The field Start() reads; kept in step with the config.</summary>
        internal sealed class Flag : MonoBehaviour
        {
            public bool displayWingmanInfo;
        }

        private static MapOptions_ToggleButton toggle;
        private static MapOptions boundOptions;
        private static bool failed;
        private static float nextTry;

        /// <summary>True once the toggle sits on the MAP tab; false while it cannot (the WP tab shows the switch then).</summary>
        internal static bool Installed => toggle != null;

        internal static bool Failed => failed;

        internal static void Tick()
        {
            if (toggle != null)
            {
                // The config may change elsewhere (file, WP tab): show it.
                if (toggle.status != Plugin.WingmanInfo.Value) toggle.Set(Plugin.WingmanInfo.Value);
                return;
            }
            if (failed || Time.unscaledTime < nextTry || !DynamicMap.mapMaximized) return;
            nextTry = Time.unscaledTime + 2f;
            MapOptions options = MapOptions.i;
            if (options == null || options.screen == null || options == boundOptions && toggle != null) return;
            try
            {
                Install(options);
            }
            catch (Exception e)
            {
                failed = true;
                Plugin.Log.LogWarning("Wingman info toggle: not on the MAP tab (" + e.Message + "); it is on the WP tab's Wingmen page.");
            }
        }

        private static void Install(MapOptions options)
        {
            MapOptions_ToggleButton[] all = options.screen.GetComponentsInChildren<MapOptions_ToggleButton>(true);
            // A plain on/off toggle (not one of the tooltip-mode radio buttons), the target-info one if it is there.
            MapOptions_ToggleButton source = all.FirstOrDefault(t => variableName(t) == "showTargetInfo") ??
                                             all.FirstOrDefault(t => (otherButtons(t) == null || otherButtons(t).Count == 0) && !string.IsNullOrEmpty(variableName(t)));
            if (source == null) throw new InvalidOperationException("no on/off toggle on the MAP tab (" + all.Length + " buttons)");

            var holder = new GameObject("NO-Pings holder");
            holder.SetActive(false);
            GameObject copy = Object.Instantiate(source.gameObject, holder.transform, false);
            copy.name = "NO-Pings wingman info toggle";
            MapOptions_ToggleButton t2 = copy.GetComponent<MapOptions_ToggleButton>();
            Flag flag = copy.AddComponent<Flag>();
            flag.displayWingmanInfo = Plugin.WingmanInfo.Value;
            script(t2) = flag;
            variableName(t2) = nameof(Flag.displayWingmanInfo);
            otherButtons(t2) = new List<MapOptions_ToggleButton>();
            t2.OnToggleMethod = new MapOptions_ToggleButton.CallBackEvent();
            t2.OnToggleMethod.AddListener(new UnityAction(() =>
            {
                Plugin.WingmanInfo.Value = !Plugin.WingmanInfo.Value;
                flag.displayWingmanInfo = Plugin.WingmanInfo.Value;
                WingmanTips.Refresh();
            }));
            TextMeshProUGUI text = label(t2);
            if (text != null) text.text = "Wingman info";
            // Other texts on the copy (if the label field points elsewhere) get the same name.
            foreach (TextMeshProUGUI other in copy.GetComponentsInChildren<TextMeshProUGUI>(true))
                if (other != text && other.text == (label(source) != null ? label(source).text : null)) other.text = "Wingman info";

            Transform parent = source.transform.parent;
            copy.transform.SetParent(parent, false);
            if (parent.GetComponent<LayoutGroup>() != null) copy.transform.SetSiblingIndex(source.transform.GetSiblingIndex() + 1);
            else Below(copy.transform as RectTransform, all.Where(b => b.transform.parent == parent && b != t2));
            Object.Destroy(holder);
            copy.SetActive(true);
            toggle = t2;
            boundOptions = options;
            Plugin.Log.LogInfo("Wingman info toggle on the MAP tab (copy of " + source.name + ", " + (parent.GetComponent<LayoutGroup>() != null ? "in its layout" : "below the lowest toggle") + ").");
        }

        /// <summary>Without a layout group: one row below the lowest toggle of the column.</summary>
        private static void Below(RectTransform rt, IEnumerable<MapOptions_ToggleButton> column)
        {
            if (rt == null) return;
            RectTransform lowest = null;
            foreach (MapOptions_ToggleButton b in column)
            {
                var r = b.transform as RectTransform;
                if (r != null && (lowest == null || r.anchoredPosition.y < lowest.anchoredPosition.y)) lowest = r;
            }
            if (lowest == null) return;
            rt.anchorMin = lowest.anchorMin;
            rt.anchorMax = lowest.anchorMax;
            rt.pivot = lowest.pivot;
            rt.sizeDelta = lowest.sizeDelta;
            rt.anchoredPosition = lowest.anchoredPosition - new Vector2(0, lowest.rect.height + 4);
        }
    }
}
