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
    // "Display wingman info" on the game's MAP tab (MFD_MapOptions, MapOptions.screen), as its own row "WINGMEN: INFO"
    // below TOOLTIP, in the style of the game's rows (Seb, 2026-12-20; own row since 0.3.11). The game's toggles are MapOptions_ToggleButton (0.35 IL): a click calls Toggle(),
    // which invokes OnToggleMethod (a UnityEvent wired to MapOptions.ToggleShow...) and flips Set(status), which colours
    // it; Start() reads the start state by reflection from the field named variableName on the MonoBehaviour script. So a
    // copy of one of them, with its own event, its own label and a small holder for the field, is a toggle of the game's
    // own kind. If the row cannot be added, the WP tab's Wingmen page carries the switch instead.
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

        /// <summary>The method a toggle's event calls in the scene (its persistent listener), e.g. "SetToolTipType".</summary>
        private static string Calls(MapOptions_ToggleButton t)
        {
            if (t == null || t.OnToggleMethod == null || t.OnToggleMethod.GetPersistentEventCount() == 0) return "";
            return t.OnToggleMethod.GetPersistentMethodName(0) ?? "";
        }

        /// <summary>
        /// 0.3.11 (Gerry: the switch squeezed into the MARKERS row, "TARGETWingman infoJAMMING", LABELS cut off): its own
        /// row "WINGMEN: INFO" right below the TOOLTIP row, since it follows the tooltip mode. The row is a copy of the
        /// TOOLTIP row (its label and buttons, so the same style and button size); the first button becomes the switch,
        /// the others stay as invisible placeholders so the button keeps its size. Without a layout group the rows below
        /// move down by one row; if that would leave the panel, nothing changes and the WP tab carries the switch.
        /// </summary>
        private static void Install(MapOptions options)
        {
            MapOptions_ToggleButton[] all = options.screen.GetComponentsInChildren<MapOptions_ToggleButton>(true);
            MapOptions_ToggleButton tooltipButton = all.FirstOrDefault(t => Calls(t) == nameof(MapOptions.SetToolTipType));
            if (tooltipButton == null) throw new InvalidOperationException("no TOOLTIP row on the MAP tab (" + all.Length + " buttons)");
            // The row: the highest ancestor of the tooltip buttons that holds no button of another group.
            Transform screenRoot = options.screen.transform;
            Transform row = tooltipButton.transform;
            while (row.parent != null && row.parent != screenRoot &&
                   row.parent.GetComponentsInChildren<MapOptions_ToggleButton>(true).All(t => Calls(t) == nameof(MapOptions.SetToolTipType)))
                row = row.parent;
            Transform column = row.parent;
            if (column == null) throw new InvalidOperationException("the TOOLTIP row has no parent");

            var holder = new GameObject("NO-Pings holder");
            holder.SetActive(false);
            GameObject copy = Object.Instantiate(row.gameObject, holder.transform, false);
            copy.name = "NO-Pings WINGMEN row";
            MapOptions_ToggleButton[] buttons = copy.GetComponentsInChildren<MapOptions_ToggleButton>(true);
            if (buttons.Length == 0) throw new InvalidOperationException("the copied row has no buttons");
            MapOptions_ToggleButton mine = buttons[0];
            var buttonTexts = new HashSet<TextMeshProUGUI>();
            foreach (MapOptions_ToggleButton b in buttons)
                foreach (TextMeshProUGUI t in b.GetComponentsInChildren<TextMeshProUGUI>(true)) buttonTexts.Add(t);
            // The others keep their place in the layout but show nothing and take no clicks.
            for (int i = 1; i < buttons.Length; i++)
            {
                GameObject slot = buttons[i].gameObject;
                Object.DestroyImmediate(buttons[i]);
                foreach (Graphic g in slot.GetComponentsInChildren<Graphic>(true))
                {
                    g.enabled = false;
                    g.raycastTarget = false;
                }
            }
            // The row label: "TOOLTIP:" becomes "WINGMEN:" (a TMP text or a UI Text, whichever the row has).
            foreach (TextMeshProUGUI t in copy.GetComponentsInChildren<TextMeshProUGUI>(true))
                if (!buttonTexts.Contains(t)) t.text = RowLabel(t.text);
            foreach (Text t in copy.GetComponentsInChildren<Text>(true))
                if (!buttons.Any(b => b != null && t.transform.IsChildOf(b.transform))) t.text = RowLabel(t.text);
            Flag flag = copy.AddComponent<Flag>();
            flag.displayWingmanInfo = Plugin.WingmanInfo.Value;
            script(mine) = flag;
            variableName(mine) = nameof(Flag.displayWingmanInfo);
            otherButtons(mine) = new List<MapOptions_ToggleButton>();
            mine.OnToggleMethod = new MapOptions_ToggleButton.CallBackEvent();
            mine.OnToggleMethod.AddListener(new UnityAction(() =>
            {
                Plugin.WingmanInfo.Value = !Plugin.WingmanInfo.Value;
                flag.displayWingmanInfo = Plugin.WingmanInfo.Value;
                WingmanTips.Refresh();
            }));
            TextMeshProUGUI text = label(mine);
            if (text != null) text.text = "INFO";
            else
                foreach (TextMeshProUGUI t in mine.GetComponentsInChildren<TextMeshProUGUI>(true)) t.text = "INFO";

            copy.transform.SetParent(column, false);
            copy.transform.SetSiblingIndex(row.GetSiblingIndex() + 1);
            bool laidOut = column.GetComponent<LayoutGroup>() != null;
            if (!laidOut && !MakeRoom(copy.transform as RectTransform, row as RectTransform, column))
            {
                Object.Destroy(holder);
                Object.Destroy(copy);
                throw new InvalidOperationException("no room for a row below TOOLTIP without leaving the panel");
            }
            Object.Destroy(holder);
            copy.SetActive(true);
            if (laidOut && !FitsScreen(column, options.screen.transform as RectTransform))
            {
                Object.Destroy(copy);
                throw new InvalidOperationException("a row below TOOLTIP would leave the MAP screen");
            }
            toggle = mine;
            boundOptions = options;
            Plugin.Log.LogInfo("Wingman info toggle on the MAP tab: row \"WINGMEN: INFO\" below " + row.name + " (" +
                               (laidOut ? "in its layout" : "rows below moved down") + ").");
        }

        private static string RowLabel(string original) =>
            original != null && original.IndexOf("TOOLTIP", StringComparison.OrdinalIgnoreCase) >= 0
                ? original.Replace("TOOLTIP", "WINGMEN").Replace("Tooltip", "Wingmen")
                : "WINGMEN:";

        /// <summary>After the layout pass: the column's lowest row still ends inside the MAP screen.</summary>
        private static bool FitsScreen(Transform column, RectTransform screen)
        {
            if (!(column is RectTransform c) || screen == null) return true;
            LayoutRebuilder.ForceRebuildLayoutImmediate(c);
            var corners = new Vector3[4];
            screen.GetWorldCorners(corners);
            float screenBottom = corners[0].y;
            for (int i = 0; i < c.childCount; i++)
            {
                if (!(c.GetChild(i) is RectTransform r) || !r.gameObject.activeInHierarchy) continue;
                r.GetWorldCorners(corners);
                if (corners[0].y < screenBottom - 0.5f) return false;
            }
            return true;
        }

        /// <summary>
        /// Without a layout group: the new row takes the TOOLTIP row's place one row lower and every row below moves down
        /// by the same step; false (and nothing moved) if the lowest row would leave the column.
        /// </summary>
        private static bool MakeRoom(RectTransform added, RectTransform row, Transform column)
        {
            if (added == null || row == null) return false;
            var rows = new List<RectTransform>();
            for (int i = 0; i < column.childCount; i++)
                if (column.GetChild(i) is RectTransform r && r != added && r.gameObject.activeSelf) rows.Add(r);
            // The step between rows: the gap to the next row below the TOOLTIP row, else its height plus 4.
            float step = row.rect.height + 4f;
            RectTransform next = rows.Where(r => r.anchoredPosition.y < row.anchoredPosition.y - 1f).OrderByDescending(r => r.anchoredPosition.y).FirstOrDefault();
            if (next != null) step = Mathf.Max(row.rect.height, row.anchoredPosition.y - next.anchoredPosition.y);
            List<RectTransform> below = rows.Where(r => r.anchoredPosition.y < row.anchoredPosition.y - 1f).ToList();
            var parentRect = column as RectTransform;
            if (parentRect != null)
            {
                // Anchored positions are relative to each row's own anchors; compare the bottom edges in the column's space.
                RectTransform last = below.Count > 0 ? below.OrderBy(r => r.anchoredPosition.y).First() : row;
                Vector3[] corners = new Vector3[4];
                last.GetWorldCorners(corners);
                float bottom = parentRect.InverseTransformPoint(corners[0]).y - step;
                if (bottom < parentRect.rect.yMin - 0.5f) return false;
            }
            added.anchorMin = row.anchorMin;
            added.anchorMax = row.anchorMax;
            added.pivot = row.pivot;
            added.sizeDelta = row.sizeDelta;
            added.anchoredPosition = row.anchoredPosition - new Vector2(0, step);
            foreach (RectTransform r in below) r.anchoredPosition -= new Vector2(0, step);
            return true;
        }

    }
}
