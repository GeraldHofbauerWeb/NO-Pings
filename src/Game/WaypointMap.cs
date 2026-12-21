using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using NOPings.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using Ping = NOPings.Core.Ping;

namespace NOPings.Game
{
    // The waypoints on the maximized map, drawn with the game's own pieces (Gerry 2026-12-20: reuse the vanilla
    // waypoint system; Seb: the mission editor's waypoint look, client-side only):
    //  - the marker is a copy of the objective marker the map shows for a mission's "reach waypoint" objective
    //    (ObjectiveMarkerManager.markerPrefab with its waypointObjective sprite and objName label, 0.35 IL), so a mod
    //    waypoint looks like a mission waypoint, labelled "WP1 30k ft";
    //  - the route line between two waypoints is the move-order line (DynamicMap.mapWaypointVector), placed by the
    //    game's own MapWaypoint geometry (PlaceMarker: position, angle and length toward the previous point, zoom
    //    compensation 1 / mapImage.localScale.x).
    // Only copies are made, under the mod's own container in the icon layer. Nothing goes into DynamicMap.waypoints
    // (the unit move orders) or the objective marker manager's list, and the copies lose every game script, so the
    // mission's objectives, the move orders and the server's state stay untouched.
    // Current waypoint: bigger and full colour. Done: the game's masked look (half colour, half alpha). Deselected in
    // the WP pane: not drawn. Each route in its player's colour (0.3.6), the own one too.
    // On the minimap too (0.3.6): the game's own geometry scales with 1 / mapImage.localScale as its icons do; the
    // minimap turns heading-up, so the markers are kept upright and the line's angle is set in the map's own frame
    // (MapWaypoint.PlaceMarker sets it as a world angle, which only matches an unturned map); no labels there.
    internal static class WaypointMap
    {
        private const float CurrentScale = 1.35f;
        private const float FallbackMarkerSize = 20f;

        private sealed class Marker
        {
            public Ping Ping;
            public GameObject Go;
            public GameObject Line;
            public MapWaypoint Geometry;
            public Graphic Shape;
            public Graphic[] LineGraphics;
            public Text Label;
            public TextMeshProUGUI TmpLabel;
            public string Text;
            /// <summary>Phase 19: the label as a copy of the lock box's name text (PingBoxes.MakeTexts), null without the prefab.</summary>
            public PingBoxes.Box Texts;
        }

        private static GameObject root;
        private static DynamicMap boundMap;
        private static int builtRevision = -1;
        private static readonly Dictionary<(ulong, uint), Marker> markers = new Dictionary<(ulong, uint), Marker>();
        private static GameObject markerPrefab, linePrefab;
        private static Sprite waypointSprite;

        /// <summary>The game's waypoint sprite (the objective marker's), once the map has been bound; null before.</summary>
        internal static Sprite WaypointSprite => waypointSprite;

        /// <summary>The objective marker's label (objName, a UI Text): the look of the waypoint labels, for the ping labels.</summary>
        internal static Text LabelTemplate { get; private set; }
        private static bool loggedSource;
        private static float nextOrder;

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
            List<Ping> listed = Waypoints.Listed();
            if (builtRevision != PingService.Book.Revision) Rebuild(listed);
            bool maximized = DynamicMap.mapMaximized;
            if (Time.unscaledTime >= nextOrder)
            {
                nextOrder = Time.unscaledTime + 0.5f;
                root.transform.SetAsLastSibling();
            }

            var currents = new HashSet<(ulong, uint)>();
            foreach (ulong owner in Waypoints.Owners(listed))
            {
                Ping c = Waypoints.CurrentOf(owner, listed);
                if (c != null) currents.Add((c.Sender, c.Id));
            }
            var previous = new Dictionary<ulong, Vector3>();
            // Phase 18: the route lines follow placement (the numbers 1 to 10 wrap), as RouteState.Ordered.
            foreach (Ping p in listed.OrderBy(p => p.Sender).ThenBy(p => p.Kind).ThenBy(p => p.Created).ThenBy(p => p.Id))
            {
                if (!markers.TryGetValue((p.Sender, p.Id), out Marker m)) continue;
                bool visible = !Waypoints.Route.IsHidden(p);
                if (m.Go.activeSelf != visible) m.Go.SetActive(visible);
                if (m.Texts != null && m.Texts.Go == null) m.Texts = null;
                if (!visible)
                {
                    if (m.Line != null && m.Line.activeSelf) m.Line.SetActive(false);
                    if (m.Texts != null && m.Texts.Go.activeSelf) m.Texts.Go.SetActive(false);
                    continue;
                }
                GlobalPosition at = PingPositions.Map(p);
                Vector3 local = new Vector3(at.x, at.z, 0) * map.mapDisplayFactor;
                bool hasPrevious = p.Kind == PingKind.Waypoint && previous.TryGetValue(p.Sender, out Vector3 prev);
                Vector3 from = hasPrevious ? previous[p.Sender] : local;
                if (p.Kind == PingKind.Waypoint) previous[p.Sender] = local;
                Place(m, local, from);
                // Seb (2026-12-20): the lines can be switched off on the WP tab; the markers stay.
                bool line = hasPrevious && Plugin.RouteLines.Value;
                if (m.Line != null && m.Line.activeSelf != line) m.Line.SetActive(line);
                Style(m, p, currents.Contains((p.Sender, p.Id)), Waypoints.Route.IsDone(p), maximized, at);
            }
        }

        private static void Place(Marker m, Vector3 local, Vector3 previousLocal)
        {
            Vector3 world = root.transform.TransformPoint(local);
            if (m.Geometry != null)
            {
                m.Geometry.waypointPosition = world;
                m.Geometry.previousWaypoint = previousLocal;
                m.Geometry.PlaceMarker();
                // PlaceMarker gives the line a world angle worked out from local positions: right on the unturned
                // maximized map, off by the heading on the minimap. Use it as the local angle.
                if (m.Line != null)
                {
                    float z = m.Line.transform.eulerAngles.z;
                    m.Line.transform.localEulerAngles = new Vector3(0, 0, z);
                }
            }
            else
            {
                m.Go.transform.localPosition = local;
                float inv = 1f / Mathf.Max(1e-6f, boundMap.mapImage.transform.localScale.x);
                m.Go.transform.localScale = Vector3.one * inv;
            }
            // Upright like the game's objective markers (ObjectiveMarker.UpdateMarker resets its rotation).
            m.Go.transform.rotation = Quaternion.identity;
        }

        private static void Style(Marker m, Ping p, bool current, bool done, bool maximized, GlobalPosition at)
        {
            Color c = Wingmen.ColourOf(p.Sender);
            if (done)
            {
                // ObjectiveMarker.Mask's look for a finished objective: half colour, half alpha.
                c *= 0.5f;
                c.a = 0.5f;
            }
            else if (!current) c.a = 0.85f;
            if (m.Shape != null) m.Shape.color = c;
            if (m.LineGraphics != null)
                foreach (Graphic g in m.LineGraphics)
                    if (g != null) g.color = new Color(c.r, c.g, c.b, c.a * 0.8f);
            if (current && !done) m.Go.transform.localScale *= CurrentScale;
            // Phase 19 (Seb): the title only ("WP1"), " (done)" kept; the height is on the WP tab.
            string text = MapTextSpec.WaypointLabel(Waypoints.Title(p), done);
            if (m.Texts == null && boundMap != null && PingBoxes.Ready(boundMap))
                m.Texts = PingBoxes.MakeTexts(boundMap, "NO-Pings WP texts " + p.Sender + "/" + p.Id, MapTextKind.Waypoint);
            if (m.Texts != null)
            {
                // Phase 19 (Seb: one text style): the lock box's name text, at its offset, scaled like the lock box.
                if (m.Label != null && m.Label.enabled) m.Label.enabled = false;
                if (m.TmpLabel != null && m.TmpLabel.enabled) m.TmpLabel.enabled = false;
                if (m.Texts.Go.activeSelf != maximized) m.Texts.Go.SetActive(maximized);
                if (!maximized) return;
                PingBoxes.Place(m.Texts, null, at, boundMap, true);
                if (m.Texts.Name.text != text) m.Texts.Name.text = text;
                if (!m.Texts.Name.enabled) m.Texts.Name.enabled = true;
                m.Texts.Name.color = c;
                m.Texts.Name.fontStyle = MapTextSpec.WaypointBold(current, done) ? FontStyle.Bold : FontStyle.Normal;
                return;
            }
            if (m.Text != text)
            {
                m.Text = text;
                if (m.Label != null) m.Label.text = text;
                if (m.TmpLabel != null) m.TmpLabel.text = text;
            }
            // No labels on the minimap, which shows none for the game's icons either.
            if (m.Label != null && m.Label.enabled != maximized) m.Label.enabled = maximized;
            if (m.TmpLabel != null && m.TmpLabel.enabled != maximized) m.TmpLabel.enabled = maximized;
            if (m.Label != null)
            {
                m.Label.color = c;
                m.Label.fontStyle = current && !done ? FontStyle.Bold : FontStyle.Normal;
            }
            if (m.TmpLabel != null) m.TmpLabel.color = c;
        }

        private static void Bind(DynamicMap map)
        {
            // The lock-box copies live in the info layer, outside root (phase 16/19): they go with their markers.
            foreach (Marker m in markers.Values) Destroy(m);
            if (root != null) Object.Destroy(root);
            markers.Clear();
            boundMap = map;
            root = new GameObject("NO-Pings waypoint layer", typeof(RectTransform));
            root.transform.SetParent(map.iconLayer.transform, false);
            var rt = (RectTransform)root.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = Vector2.zero;
            rt.localPosition = Vector3.zero;
            rt.localScale = Vector3.one;
            builtRevision = -1;
            FindPrefabs(map);
        }

        /// <summary>The game's objective marker (waypoint look) and move-order line, as far as this map has them.</summary>
        private static void FindPrefabs(DynamicMap map)
        {
            markerPrefab = null;
            waypointSprite = null;
            try
            {
                Traverse manager = Traverse.Create(map).Field("objectiveMarkerManager");
                ObjectiveMarker prefab = manager.Field<ObjectiveMarker>("markerPrefab").Value;
                if (prefab != null)
                {
                    markerPrefab = prefab.gameObject;
                    waypointSprite = Traverse.Create(prefab).Field<Sprite>("waypointObjective").Value;
                    LabelTemplate = Traverse.Create(prefab).Field<Text>("objName").Value;
                }
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("Waypoints: the game's objective marker is not reachable (" + e.Message + "); the move-order marker stands in.");
            }
            if (markerPrefab == null) markerPrefab = map.mapWaypoint;
            linePrefab = map.mapWaypointVector;
            if (!loggedSource)
            {
                loggedSource = true;
                Plugin.Log.LogInfo("Waypoints on the map: marker " + (markerPrefab != null ? markerPrefab.name : "the mod's own") +
                                   (waypointSprite != null ? " (waypoint sprite " + waypointSprite.name + ")" : "") +
                                   ", route line " + (linePrefab != null ? linePrefab.name : "none") + ".");
            }
        }

        private static void Rebuild(List<Ping> listed)
        {
            builtRevision = PingService.Book.Revision;
            var alive = new HashSet<(ulong, uint)>();
            foreach (Ping p in listed)
            {
                var key = (p.Sender, p.Id);
                alive.Add(key);
                if (markers.TryGetValue(key, out Marker existing))
                {
                    if (existing.Ping == p) continue;
                    Destroy(existing);
                }
                markers[key] = Create(p);
            }
            foreach ((ulong, uint) key in markers.Keys.Where(k => !alive.Contains(k)).ToList())
            {
                Destroy(markers[key]);
                markers.Remove(key);
            }
        }

        private static void Destroy(Marker m)
        {
            if (m.Go != null) Object.Destroy(m.Go);
            if (m.Line != null) Object.Destroy(m.Line);
            if (m.Texts != null && m.Texts.Go != null) Object.Destroy(m.Texts.Go);
        }

        private static Marker Create(Ping p)
        {
            var m = new Marker { Ping = p };
            Image img = null;
            Text label = null;
            GameObject go = markerPrefab != null ? Copy(markerPrefab, "NO-Pings WP " + p.Sender + "/" + p.Id, copy =>
            {
                // References first, scripts after: the copy keeps the game's image and text, not its behaviour.
                ObjectiveMarker om = copy.GetComponentInChildren<ObjectiveMarker>(true);
                if (om != null)
                {
                    img = om.markerImg;
                    label = Traverse.Create(om).Field<Text>("objName").Value;
                }
            }) : null;
            if (go != null)
            {
                m.Go = go;
                if (img == null) img = go.GetComponentInChildren<Image>(true);
                if (label == null) label = go.GetComponentInChildren<Text>(true);
                if (img != null)
                {
                    if (waypointSprite != null) img.sprite = waypointSprite;
                    img.enabled = true;
                    img.rectTransform.sizeDelta = Vector2.one * FallbackMarkerSize;
                    m.Shape = img;
                }
                if (label != null)
                {
                    label.enabled = true;
                    label.rectTransform.localPosition = new Vector3(0, FallbackMarkerSize, 0);
                    label.horizontalOverflow = HorizontalWrapMode.Overflow;
                    m.Label = label;
                }
            }
            else
            {
                go = new GameObject("NO-Pings WP " + p.Sender + "/" + p.Id, typeof(RectTransform));
                go.transform.SetParent(root.transform, false);
                m.Go = go;
                m.Shape = Ui.Image(go.transform, "Shape", Ui.Ring, new Vector2(FallbackMarkerSize, FallbackMarkerSize));
            }
            if (m.Label == null)
            {
                TextMeshProUGUI t = Ui.Text(go.transform, "Label", 14, TextAlignmentOptions.Bottom);
                t.rectTransform.sizeDelta = new Vector2(220, 22);
                t.rectTransform.anchoredPosition = new Vector2(0, FallbackMarkerSize);
                m.TmpLabel = t;
            }
            foreach (Graphic g in go.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false;

            if (linePrefab != null && p.Kind == PingKind.Waypoint)
            {
                m.Line = Copy(linePrefab, "NO-Pings WP line " + p.Sender + "/" + p.Id, null);
                if (m.Line != null)
                {
                    m.LineGraphics = m.Line.GetComponentsInChildren<Graphic>(true);
                    foreach (Graphic g in m.LineGraphics) g.raycastTarget = false;
                    // Behind the markers.
                    m.Line.transform.SetAsFirstSibling();
                }
            }
            if (m.Line != null)
            {
                try { m.Geometry = new MapWaypoint(go.transform.position, Vector3.zero, go, m.Line); }
                catch (Exception e)
                {
                    Plugin.Debug("waypoint geometry failed, placed by the mod: " + e.Message);
                    m.Geometry = null;
                }
            }
            return m;
        }

        /// <summary>A copy of a game prefab under the mod's layer, made under an inactive holder so no script wakes up.</summary>
        private static GameObject Copy(GameObject prefab, string name, Action<GameObject> inspect)
        {
            var holder = new GameObject("NO-Pings holder");
            holder.SetActive(false);
            try
            {
                GameObject copy = Object.Instantiate(prefab, holder.transform, false);
                copy.name = name;
                inspect?.Invoke(copy);
                StripScripts(copy);
                copy.transform.SetParent(root.transform, false);
                copy.SetActive(true);
                return copy;
            }
            catch (Exception e)
            {
                Plugin.Debug("waypoint marker copy failed: " + e.Message);
                return null;
            }
            finally
            {
                Object.Destroy(holder);
            }
        }

        private static void StripScripts(GameObject go)
        {
            System.Reflection.Assembly game = typeof(DynamicMap).Assembly;
            foreach (MonoBehaviour mb in go.GetComponentsInChildren<MonoBehaviour>(true))
                if (mb != null && mb.GetType().Assembly == game) Object.DestroyImmediate(mb);
        }
    }
}
