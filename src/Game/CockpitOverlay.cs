using System.Collections.Generic;
using NOPings.Core;
using Ping = NOPings.Core.Ping;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NOPings.Game
{
    // The active pings in the 3D view while the map is not maximized. An own screen-space overlay canvas, so it works
    // with both HUD modes (the legacy canvas HUD and the physical 3D HUD, which is GPU-instanced and cannot be extended).
    // Positions come from CameraStateManager.mainCamera.WorldToScreenPoint(globalPosition.ToLocalPosition()); a ping
    // off screen or behind the camera is pinned to the screen edge with an arrow (Core.ScreenEdge). Each marker shows
    // the sender and the horizontal distance from the own aircraft (or the camera) in the game's own distance reading
    // (UnitConverter.DistanceReading: km/m or nm/yd as the player set it; 0.3.0 dropped the double "km / nm").
    // Waypoints go to the game's own objective markers (WaypointHud); only while those do not run (no mission runner,
    // objective markers off) this overlay draws the current waypoints too, as "WP1 - 2.1nm".
    internal static class CockpitOverlay
    {
        private const float IconSize = 22f;
        private const float EdgeMargin = 64f;
        private const float LabelSize = 15f;

        private sealed class Marker
        {
            public Ping Ping;
            public GameObject Go;
            public RectTransform Rect;
            public Image Shape;
            public Image Arrow;
            public TextMeshProUGUI Label;
            public CanvasGroup Group;
            public string Name;
            public int ShownMetres = -1;
        }

        private static Canvas canvas;
        private static int builtRevision = -1;
        private static int builtWaypoints;
        private static readonly List<Ping> NoWaypoints = new List<Ping>();
        private static readonly Dictionary<(ulong, uint), Marker> markers = new Dictionary<(ulong, uint), Marker>();

        internal static void LateTick(double now)
        {
            Camera cam = CameraStateManager.i != null ? CameraStateManager.i.mainCamera : null;
            bool show = cam != null && !DynamicMap.mapMaximized && GameContext.InMatch && PingService.Book.Count > 0;
            if (!show)
            {
                if (canvas != null && canvas.enabled) canvas.enabled = false;
                return;
            }
            if (canvas == null) Create();
            if (!canvas.enabled) canvas.enabled = true;
            List<Ping> waypoints = WaypointHud.VanillaActive ? NoWaypoints : WaypointHud.Targets();
            int signature = 17;
            foreach (Ping w in waypoints) signature = signature * 31 + (int)w.Id * 7 + (int)w.Sender;
            if (builtRevision != PingService.Book.Revision || builtWaypoints != signature) Rebuild(now, waypoints, signature);

            float scale = Screen.height / 1080f;
            bool haveViewer = GameContext.TryViewerPosition(out GlobalPosition viewer);
            foreach (Marker m in markers.Values)
            {
                Ping p = m.Ping;
                bool visible = p.Category == PingCategory.Waypoint || PingService.Shows(p);
                if (m.Go.activeSelf != visible) m.Go.SetActive(visible);
                if (!visible) continue;
                GlobalPosition world = PingPositions.World(p);
                Vector3 screen = cam.WorldToScreenPoint(world.ToLocalPosition());
                EdgePin pin = ScreenEdge.Pin(screen.x, screen.y, screen.z, Screen.width, Screen.height, EdgeMargin * scale);
                m.Rect.anchoredPosition = new Vector2((float)pin.X, (float)pin.Y);
                m.Rect.localScale = Vector3.one * scale;
                m.Arrow.enabled = !pin.OnScreen;
                if (!pin.OnScreen) m.Arrow.rectTransform.localEulerAngles = new Vector3(0, 0, (float)pin.Angle);
                double age = p.Age(now);
                m.Group.alpha = p.Category == PingCategory.Waypoint ? 1f : (float)PingLook.Alpha(age, PingService.Book.Limits.LifetimeOf(p.Kind));
                if (haveViewer)
                {
                    double metres = Distance.Metres(viewer.x, viewer.z, world.x, world.z);
                    // Rewrite the text only when the shown value changes (100 m steps).
                    int shown = (int)(metres / 100);
                    if (shown != m.ShownMetres)
                    {
                        m.ShownMetres = shown;
                        m.Label.text = p.Category == PingCategory.Waypoint ? m.Name + " - " + TabUi.DistanceText(metres) : m.Name + "\n" + TabUi.DistanceText(metres);
                    }
                }
                else if (m.ShownMetres != -2)
                {
                    m.ShownMetres = -2;
                    m.Label.text = m.Name;
                }
            }
        }

        private static void Create()
        {
            var go = new GameObject("NO-Pings cockpit overlay");
            Object.DontDestroyOnLoad(go);
            canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            // Below the game's own overlay canvases (HUD texts, menus), above the 3D world.
            canvas.sortingOrder = -10;
            canvas.pixelPerfect = false;
        }

        private static void Rebuild(double now, List<Ping> waypoints, int signature)
        {
            builtRevision = PingService.Book.Revision;
            builtWaypoints = signature;
            PingPositions.Prune();
            var alive = new HashSet<(ulong, uint)>();
            var shown = new List<Ping>(PingService.Book.Snapshot(now, PingCategory.Ping));
            shown.AddRange(waypoints);
            foreach (Ping p in shown)
            {
                var key = (p.Sender, p.Id);
                alive.Add(key);
                if (markers.TryGetValue(key, out Marker existing))
                {
                    if (existing.Ping == p) continue;
                    Object.Destroy(existing.Go);
                }
                markers[key] = Make(p);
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

        private static Marker Make(Ping p)
        {
            var go = new GameObject("NO-Pings " + p.Kind + " " + p.Sender + "/" + p.Id, typeof(RectTransform));
            go.transform.SetParent(canvas.transform, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = Vector2.zero;
            rect.sizeDelta = new Vector2(IconSize, IconSize);
            var group = go.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;
            bool waypoint = p.Category == PingCategory.Waypoint;
            Color color = !waypoint ? Ui.ColorFor(p.Kind) : p.Sender == PingService.Self ? Ui.GroundColor : Wingmen.ColourOf(p.Sender);
            Image shape = Ui.Image(go.transform, "Shape", waypoint ? Ui.Diamond : Ui.ShapeFor(p.Kind), new Vector2(IconSize, IconSize));
            shape.color = color;
            Image arrow = Ui.Image(go.transform, "Arrow", Ui.Arrow, new Vector2(IconSize * 2.4f, IconSize * 2.4f));
            arrow.color = color;
            arrow.enabled = false;
            // The arrow's chevron sits on its right half, so it points outward from the icon.
            TextMeshProUGUI label = Ui.Text(go.transform, "Label", LabelSize, TextAlignmentOptions.Top);
            label.color = color;
            label.rectTransform.sizeDelta = new Vector2(220, 40);
            label.rectTransform.anchoredPosition = new Vector2(0, -(IconSize / 2 + 22));
            string name = waypoint ? Waypoints.Title(p) : PingService.IsOwn(p) ? "You" : GameContext.NameOf(p.Sender);
            label.text = name;
            return new Marker { Ping = p, Go = go, Rect = rect, Shape = shape, Arrow = arrow, Label = label, Group = group, Name = name };
        }
    }
}
