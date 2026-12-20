using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;

namespace NOPings.Game
{
    // Phase 6, 4c (Seb, 2026-12-20): each wingman's name next to his aircraft on the HUD all the time, whichever way one
    // looks, while the aircraft is in view; the game shows an ally's name only while one looks at him (AllyInfo,
    // PhysicalAllyInfo.UpdateAllyInfoOnHover, 0.35 IL). Switch "Wingman names on the HUD" (Wingmen.NamesOnHud), off by
    // default. The labels are the cockpit overlay's (HudText, the objective label's style) in the wingman colour, centred
    // under the aircraft as the game puts its objective labels, in the cockpit view only.
    internal static class WingmanNames
    {
        private static Canvas canvas;
        private static readonly Dictionary<ulong, TextMeshProUGUI> labels = new Dictionary<ulong, TextMeshProUGUI>();
        private static int builtColours = -1;

        internal static void LateTick()
        {
            Camera cam = CameraStateManager.i != null ? CameraStateManager.i.mainCamera : null;
            bool show = Plugin.WingmanNames.Value && cam != null && !DynamicMap.mapMaximized && GameContext.InCockpitView;
            if (!show)
            {
                if (canvas != null && canvas.enabled) canvas.enabled = false;
                return;
            }
            if (canvas == null) Create();
            if (!canvas.enabled) canvas.enabled = true;
            if (builtColours != WingmanUnits.Revision || !HudText.Ready && HudText.TryResolve())
            {
                // New wingmen, another colour, or the HUD's text style is known now: the labels again.
                builtColours = WingmanUnits.Revision;
                foreach (TextMeshProUGUI l in labels.Values) if (l != null) Object.Destroy(l.gameObject);
                labels.Clear();
            }
            var seen = new HashSet<ulong>();
            Color colour = WingmanUnits.Colour;
            foreach (KeyValuePair<Unit, ulong> kv in WingmanUnits.All)
            {
                Unit unit = kv.Key;
                if (unit == null || unit.disabled) continue;
                seen.Add(kv.Value);
                if (!labels.TryGetValue(kv.Value, out TextMeshProUGUI label) || label == null)
                    labels[kv.Value] = label = Make(GameContext.NameOf(kv.Value), colour);
                Vector3 screen = cam.WorldToScreenPoint(unit.transform.position);
                bool inView = screen.z > 0 && screen.x >= 0 && screen.x <= Screen.width && screen.y >= 0 && screen.y <= Screen.height;
                if (label.enabled != inView) label.enabled = inView;
                if (!inView) continue;
                // Centred under the aircraft, as the game puts its objective labels under their dot (25 px).
                float drop = Mathf.Max(25f, label.fontSize * 0.75f + 12f);
                label.rectTransform.anchoredPosition = new Vector2(screen.x, screen.y - drop);
            }
            foreach (ulong gone in labels.Keys.Where(id => !seen.Contains(id)).ToList())
            {
                if (labels[gone] != null) Object.Destroy(labels[gone].gameObject);
                labels.Remove(gone);
            }
        }

        private static void Create()
        {
            var go = new GameObject("NO-Pings wingman names");
            Object.DontDestroyOnLoad(go);
            canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            // Below the game's own overlay canvases, like the cockpit overlay.
            canvas.sortingOrder = -10;
        }

        private static TextMeshProUGUI Make(string name, Color colour)
        {
            TextMeshProUGUI label = Ui.Text(canvas.transform, "Wingman " + name, 15, TextAlignmentOptions.Center, outline: false);
            HudText.Apply(label, 1f);
            label.text = name;
            label.color = colour;
            RectTransform rt = label.rectTransform;
            rt.anchorMin = rt.anchorMax = Vector2.zero;
            rt.sizeDelta = new Vector2(Mathf.Max(260f, label.fontSize * 14f), label.fontSize * 1.5f);
            return label;
        }
    }
}
