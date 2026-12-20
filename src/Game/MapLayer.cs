using System.Collections.Generic;
using NOPings.Core;
using Ping = NOPings.Core.Ping;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NOPings.Game
{
    // The active pings on the maximized map. One container under DynamicMap.iconLayer holds a marker per ping, placed
    // like the game places unit icons (UnitMapIcon.UpdateIcon: localPosition (x, z, 0) * mapDisplayFactor in the
    // icon layer). The icon layer moves and scales with pan and zoom, so the position stays put; only the size is
    // compensated each frame to stay constant on screen. DynamicMap.ClearMap only removes MapIcons (0.35 IL), so the
    // container survives a side change; a new map (new scene) is noticed and the container rebuilt there.
    internal static class MapLayer
    {
        /// <summary>Marker size in pixels at 1080p.</summary>
        private const float MarkerSize = 30f;
        private const float LabelSize = 15f;

        private sealed class Marker
        {
            public Ping Ping;
            public GameObject Go;
            public RectTransform Rect;
            public Image Shape;
            public Image Centre;
            public TextMeshProUGUI Label;
            public CanvasGroup Group;
        }

        private static GameObject root;
        private static DynamicMap boundMap;
        private static int builtRevision = -1;
        private static readonly Dictionary<(ulong, uint), Marker> markers = new Dictionary<(ulong, uint), Marker>();
        private static float nextOrder;

        internal static void LateTick(double now)
        {
            DynamicMap map = DynamicMap.i;
            bool show = map != null && DynamicMap.mapMaximized && map.iconLayer != null && GameContext.InMatch;
            if (!show)
            {
                if (root != null && root.activeSelf) root.SetActive(false);
                return;
            }
            if (root == null || boundMap != map || root.transform.parent != map.iconLayer.transform) Bind(map);
            if (!root.activeSelf) root.SetActive(true);
            if (builtRevision != PingService.Book.Revision) Rebuild(now);

            // New unit icons are appended to the icon layer; keep the pings drawn above them.
            if (Time.unscaledTime >= nextOrder)
            {
                nextOrder = Time.unscaledTime + 0.5f;
                root.transform.SetAsLastSibling();
            }

            float layerScale = Mathf.Max(1e-6f, map.iconLayer.transform.lossyScale.x);
            float pixels = Screen.height / 1080f;
            foreach (Marker m in markers.Values)
            {
                Ping p = m.Ping;
                bool visible = PingService.Shows(p);
                if (m.Go.activeSelf != visible) m.Go.SetActive(visible);
                if (!visible) continue;
                GlobalPosition at = PingPositions.Map(p);
                m.Rect.localPosition = new Vector3(at.x, at.z, 0) * map.mapDisplayFactor;
                double age = p.Age(now);
                m.Rect.localScale = Vector3.one * (pixels / layerScale);
                m.Shape.rectTransform.localScale = Vector3.one * (float)PingLook.Pulse(age);
                m.Group.alpha = (float)PingLook.Alpha(age, PingService.Book.Limits.LifetimeOf(p.Kind));
            }
        }

        private static void Bind(DynamicMap map)
        {
            if (root != null) Object.Destroy(root);
            markers.Clear();
            boundMap = map;
            root = new GameObject("NO-Pings map layer", typeof(RectTransform));
            root.transform.SetParent(map.iconLayer.transform, false);
            var rt = (RectTransform)root.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = Vector2.zero;
            rt.localPosition = Vector3.zero;
            rt.localScale = Vector3.one;
            builtRevision = -1;
            Plugin.Debug("map layer bound to " + map.iconLayer.name);
        }

        private static void Rebuild(double now)
        {
            builtRevision = PingService.Book.Revision;
            PingPositions.Prune();
            var alive = new HashSet<(ulong, uint)>();
            foreach (Ping p in PingService.Book.Snapshot(now, PingCategory.Ping))
            {
                var key = (p.Sender, p.Id);
                alive.Add(key);
                if (markers.TryGetValue(key, out Marker existing))
                {
                    if (existing.Ping == p) continue;
                    Object.Destroy(existing.Go);
                }
                markers[key] = Create(p);
            }
            var gone = new List<(ulong, uint)>();
            foreach (KeyValuePair<(ulong, uint), Marker> kv in markers)
            {
                if (alive.Contains(kv.Key)) continue;
                Object.Destroy(kv.Value.Go);
                gone.Add(kv.Key);
            }
            foreach ((ulong, uint) key in gone) markers.Remove(key);
        }

        private static Marker Create(Ping p)
        {
            var go = new GameObject("NO-Pings " + p.Kind + " " + p.Sender + "/" + p.Id, typeof(RectTransform));
            go.transform.SetParent(root.transform, false);
            var rect = (RectTransform)go.transform;
            rect.sizeDelta = new Vector2(MarkerSize, MarkerSize);
            var group = go.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;
            Color color = Ui.ColorFor(p.Kind);
            Image shape = Ui.Image(go.transform, "Shape", Ui.ShapeFor(p.Kind), new Vector2(MarkerSize, MarkerSize));
            shape.color = color;
            Image centre = Ui.Image(go.transform, "Centre", Ui.Dot, new Vector2(MarkerSize * 0.4f, MarkerSize * 0.4f));
            centre.color = color;
            string name = PingService.IsOwn(p) ? "You" : GameContext.NameOf(p.Sender);
            TextMeshProUGUI label = Ui.Text(go.transform, "Label", LabelSize, TextAlignmentOptions.Top);
            label.text = name;
            label.color = color;
            var lr = label.rectTransform;
            lr.sizeDelta = new Vector2(200, 24);
            lr.anchoredPosition = new Vector2(0, -(MarkerSize / 2 + 12));
            return new Marker { Ping = p, Go = go, Rect = rect, Shape = shape, Centre = centre, Label = label, Group = group };
        }
    }
}
