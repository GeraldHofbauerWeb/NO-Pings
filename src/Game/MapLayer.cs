using System.Collections.Generic;
using NOPings.Core;
using Ping = NOPings.Core.Ping;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NOPings.Game
{
    // The active pings on the map, maximized and minimized. One container under DynamicMap.iconLayer holds a marker per
    // ping, placed like the game places unit icons (UnitMapIcon.UpdateIcon: localPosition (x, z, 0) * mapDisplayFactor
    // in the icon layer). The game updates the same icons in both states (DynamicMap.Update -> UpdateIcons): Minimize
    // moves the map into the HUD's minimap anchor and the map image under mapScaleCenter, and CenterMinimizedMap follows
    // the aircraft and turns the map heading-up (0.35 IL). So the container stays in the icon layer and only the size and
    // the rotation need care:
    //  - maximized: a fixed size on screen (30 px at 1080p);
    //  - minimized: scaled with the map like the game's icons (they scale with 1 / mapImage.localScale, i.e. with the
    //    map's own scale without the zoom), relative to the maximized size, measured once the map has been open;
    //  - upright: the minimap turns, the markers do not (the game resets its icons' rotation too);
    //  - no labels on the minimap, which shows none for the game's icons either.
    // Colour = the sender's player colour (0.3.6), the kind is the shape: ring ground, diamond target.
    // Labels (0.3.8, Gerry: "You" was dark grey on the dark map): a copy of the waypoint labels' text (the objective
    // marker's objName) at their size on screen, in the owner's colour with a dark outline. The lifetime fade dims the
    // ring and the dot only (a faded label read as grey); the label goes in the last fade-out.
    // DynamicMap.ClearMap only removes MapIcons (0.35 IL), so the container survives a side change; a new map (new
    // scene) is noticed and the container rebuilt there.
    internal static class MapLayer
    {
        /// <summary>Marker size in pixels at 1080p on the maximized map.</summary>
        private const float MarkerSize = 30f;
        private const float LabelSize = 15f;
        /// <summary>The minimap's size factor until the maximized map has been measured.</summary>
        private const float DefaultMinimapFactor = 0.6f;

        private sealed class Marker
        {
            public Ping Ping;
            public GameObject Go;
            public RectTransform Rect;
            public Image Shape;
            public Image Centre;
            /// <summary>The label: a copy of the waypoint label's UI Text, or the mod's text until that is known.</summary>
            public Graphic Label;
            public RectTransform LabelRect;
            public bool Legacy;
            public Color Colour;
            public CanvasGroup Group;
        }

        private static GameObject root;
        private static DynamicMap boundMap;
        private static int builtRevision = -1, builtColours = -1;
        private static bool builtWithTemplate;
        private static readonly Dictionary<(ulong, uint), Marker> markers = new Dictionary<(ulong, uint), Marker>();
        private static float nextOrder;
        /// <summary>Screen pixels per icon-layer unit at zoom 1 on the maximized map, once measured.</summary>
        private static float maximizedBase;

        /// <summary>
        /// The map's scale on screen without the zoom (iconLayer's lossy scale divided by mapImage.localScale): what the
        /// game's icons scale with. Its ratio to the maximized value sizes markers on the minimap as the icons are sized.
        /// </summary>
        internal static float MapBase(DynamicMap map) =>
            Mathf.Abs(map.iconLayer.transform.lossyScale.x) / Mathf.Max(1e-6f, Mathf.Abs(map.mapImage.transform.localScale.x));

        /// <summary>The marker size factor for the current map state (1 on the maximized map).</summary>
        internal static float StateFactor(DynamicMap map)
        {
            float b = MapBase(map);
            if (DynamicMap.mapMaximized)
            {
                if (b > 1e-9f) maximizedBase = b;
                return 1f;
            }
            if (maximizedBase <= 1e-9f || b <= 1e-9f) return DefaultMinimapFactor;
            return Mathf.Clamp(b / maximizedBase, 0.2f, 1.5f);
        }

        internal static void LateTick(double now)
        {
            DynamicMap map = DynamicMap.i;
            bool show = map != null && map.iconLayer != null && map.mapImage != null && GameContext.InMatch;
            if (!show)
            {
                if (root != null && root.activeSelf) root.SetActive(false);
                return;
            }
            if (root == null || boundMap != map || root.transform.parent != map.iconLayer.transform) Bind(map);
            if (!root.activeSelf) root.SetActive(true);
            bool template = WaypointMap.LabelTemplate != null;
            if (builtColours != Wingmen.Colours.Revision || builtWithTemplate != template)
            {
                // A colour was changed, or the waypoint label's look is known now: every marker again.
                builtColours = Wingmen.Colours.Revision;
                builtWithTemplate = template;
                foreach (Marker m in markers.Values) Object.Destroy(m.Go);
                markers.Clear();
                builtRevision = -1;
            }
            if (builtRevision != PingService.Book.Revision) Rebuild(now);

            // New unit icons are appended to the icon layer; keep the pings drawn above them.
            if (Time.unscaledTime >= nextOrder)
            {
                nextOrder = Time.unscaledTime + 0.5f;
                root.transform.SetAsLastSibling();
            }

            bool maximized = DynamicMap.mapMaximized;
            float layerScale = Mathf.Max(1e-6f, map.iconLayer.transform.lossyScale.x);
            float size = Screen.height / 1080f * StateFactor(map);
            // The waypoint labels' size on screen: their units are the map's (MapBase), ours are "size" pixels.
            float labelScale = MapBase(map) / Mathf.Max(1e-6f, size);
            foreach (Marker m in markers.Values)
            {
                Ping p = m.Ping;
                bool visible = PingService.Shows(p);
                if (m.Go.activeSelf != visible) m.Go.SetActive(visible);
                if (!visible) continue;
                GlobalPosition at = PingPositions.Map(p);
                m.Rect.localPosition = new Vector3(at.x, at.z, 0) * map.mapDisplayFactor;
                // Upright on the heading-up minimap, as the game keeps its icons.
                m.Rect.rotation = Quaternion.identity;
                double age = p.Age(now);
                m.Rect.localScale = Vector3.one * (size / layerScale);
                m.Shape.rectTransform.localScale = Vector3.one * (float)PingLook.Pulse(age);
                double life = PingService.Book.Limits.LifetimeOf(p);
                float alpha = (float)PingLook.Alpha(age, life);
                float labelAlpha = Mathf.Clamp01((float)((life - age) / PingLook.FadeOutSeconds));
                m.Group.alpha = 1f;
                m.Shape.color = new Color(m.Colour.r, m.Colour.g, m.Colour.b, alpha);
                m.Centre.color = new Color(m.Colour.r, m.Colour.g, m.Colour.b, alpha);
                m.Label.color = new Color(m.Colour.r, m.Colour.g, m.Colour.b, labelAlpha);
                if (m.Label.enabled != maximized) m.Label.enabled = maximized;
                if (m.Legacy && maximized)
                {
                    m.LabelRect.localScale = Vector3.one * labelScale;
                    m.LabelRect.anchoredPosition = new Vector2(0, -(MarkerSize / 2 + 2 + m.LabelRect.rect.height * labelScale / 2));
                }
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
            Color color = Wingmen.ColourOf(p.Sender);
            Image shape = Ui.Image(go.transform, "Shape", Ui.ShapeFor(p.Kind), new Vector2(MarkerSize, MarkerSize));
            shape.color = color;
            Image centre = Ui.Image(go.transform, "Centre", Ui.Dot, new Vector2(MarkerSize * 0.4f, MarkerSize * 0.4f));
            centre.color = color;
            string name = PingService.IsOwn(p) ? "You" : p.IsServer ? PingList.ServerName(p) : GameContext.NameOf(p.Sender);
            var m = new Marker { Ping = p, Go = go, Rect = rect, Shape = shape, Centre = centre, Group = group, Colour = color };
            Text template = WaypointMap.LabelTemplate;
            if (template != null)
            {
                // The waypoint label's own text (font, size, style, effects), with a dark outline for any ground.
                GameObject copy = Object.Instantiate(template.gameObject, go.transform, false);
                copy.name = "Label";
                foreach (MonoBehaviour mb in copy.GetComponentsInChildren<MonoBehaviour>(true))
                    if (mb != null && mb.GetType().Assembly == typeof(DynamicMap).Assembly) Object.DestroyImmediate(mb);
                Text text = copy.GetComponent<Text>();
                text.text = name;
                text.color = color;
                text.alignment = TextAnchor.UpperCenter;
                text.horizontalOverflow = HorizontalWrapMode.Overflow;
                text.raycastTarget = false;
                text.enabled = true;
                copy.SetActive(true);
                if (copy.GetComponent<Outline>() == null)
                {
                    Outline outline = copy.AddComponent<Outline>();
                    outline.effectColor = new Color(0, 0, 0, 0.9f);
                    outline.effectDistance = new Vector2(1.2f, -1.2f);
                }
                RectTransform lr = text.rectTransform;
                lr.anchorMin = lr.anchorMax = new Vector2(0.5f, 0.5f);
                lr.pivot = new Vector2(0.5f, 0.5f);
                lr.localRotation = Quaternion.identity;
                m.Label = text;
                m.LabelRect = lr;
                m.Legacy = true;
            }
            else
            {
                TextMeshProUGUI label = Ui.Text(go.transform, "Label", LabelSize, TextAlignmentOptions.Top);
                label.text = name;
                label.color = color;
                label.fontStyle = FontStyles.Bold;
                var lr = label.rectTransform;
                lr.sizeDelta = new Vector2(200, 24);
                lr.anchoredPosition = new Vector2(0, -(MarkerSize / 2 + 12));
                m.Label = label;
                m.LabelRect = lr;
            }
            return m;
        }
    }
}
