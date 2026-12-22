using System.Collections.Generic;
using HarmonyLib;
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
    // Phase 11 (Seb, 2026-12-21), like the game's target lock: the name or the unit's code ABOVE, the range BELOW. A ground
    // ping is the ring in the sender's colour; a unit ping known to this client gets a thick frame (orange enemy, blue
    // friendly, Core.PingStyle) around the game's own map icon of the unit (DynamicMap.iconLookup, at that icon's place and
    // size; the map's target marker frames the icon the same way with GameAssets.targetUnitSprite, TargetMarker,
    // 0.35 IL), or around the unit's NATO icon drawn here when the map shows none. A unit this client does not know keeps
    // the diamond. The labels: a copy of the waypoint labels' text (the objective marker's objName) at their size on
    // screen, in the sender's colour with a dark outline. The lifetime fade dims the icons only (a faded label read as
    // grey); the labels go in the last fade-out.
    // DynamicMap.ClearMap only removes MapIcons (0.35 IL), so the container survives a side change; a new map (new
    // scene) is noticed and the container rebuilt there.
    // Phase 14 (Seb, 2026-12-21): a unit ping's frame and labels in the ping colour (orange enemy, teal friendly).
    // Phase 16: a copy of the game's lock box (PingBoxes), masked by the game's 80-unit rule.
    // Phase 17 (Seb): no fresh-ping flash; the box's "TGT" / "PNG" line above the code; "RNG -" while the contact is
    // outdated; the unit's map icon keeps the game's colours (only the box and its texts take the ping colour).
    internal static class MapLayer
    {
        /// <summary>Marker size in pixels at 1080p on the maximized map.</summary>
        private const float MarkerSize = 30f;
        private const float LabelSize = 15f;
        /// <summary>The minimap's size factor until the maximized map has been measured.</summary>
        private const float DefaultMinimapFactor = 0.6f;
        /// <summary>The frame's size around the game's icon, and its bounds in marker units.</summary>
        private const float FramePadding = 1.35f, FrameMin = 0.8f, FrameMax = 3f;

        private static readonly AccessTools.FieldRef<DynamicMap, Dictionary<Unit, UnitMapIcon>> iconLookup =
            AccessTools.FieldRefAccess<DynamicMap, Dictionary<Unit, UnitMapIcon>>("iconLookup");

        private sealed class Marker
        {
            public Ping Ping;
            public GameObject Go;
            public RectTransform Rect;
            public Image Shape;
            public Image Centre;
            public Image Frame;
            /// <summary>The labels: copies of the waypoint label's UI Text, or the mod's texts until that is known.</summary>
            public Graphic Top, Bottom;
            public RectTransform TopRect, BottomRect;
            public bool Legacy;
            public Color Colour;
            /// <summary>A unit ping's colour (orange, teal: frame and labels) and the label colour it was made with.</summary>
            public Color PingColour, LabelColour;
            public bool Friendly;
            /// <summary>Phase 16: a unit ping's copy of the game's lock box (PingBoxes), or null (the 0.11 frame then).</summary>
            public PingBoxes.Box Box;
            /// <summary>Phase 19: a ground ping's texts as copies of the lock box's name and range (PingBoxes.MakeTexts).</summary>
            public PingBoxes.Box Texts;
            public string Code;
            public bool LockBox, BoxMasked;
            /// <summary>Phase 24: the commander's mission target (lemon, "CMD PRIO TGT" / "RECON", ranked above player marks).</summary>
            public bool Commander;
            public CanvasGroup Group;
            public PingLookKind Kind;
            public int ShownMetres = -1;
            public float NextLook;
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
            if (builtColours != ColourStore.Signature || builtWithTemplate != template)
            {
                // A colour was changed (a player's pick, the colour menu), or the waypoint label's look is known now.
                builtColours = ColourStore.Signature;
                builtWithTemplate = template;
                ClearMarkers();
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
            Dictionary<Unit, UnitMapIcon> icons = null;
            try { icons = iconLookup(map); }
            catch { icons = null; }
            List<(ulong, uint)> stale = null;
            boxed.Clear();
            foreach (KeyValuePair<(ulong, uint), Marker> kv in markers)
            {
                Marker m = kv.Value;
                Ping p = m.Ping;
                bool visible = PingService.Drawn(p);
                if (m.Go.activeSelf != visible) m.Go.SetActive(visible);
                if (m.Box != null && m.Box.Go == null) m.Box = null;
                if (m.Texts != null && m.Texts.Go == null) m.Texts = null;
                if (!visible)
                {
                    // Unticked in the PNG list: its lock-box copies (in the info layer) go too.
                    if (m.Box != null && m.Box.Go.activeSelf) m.Box.Go.SetActive(false);
                    if (m.Texts != null && m.Texts.Go.activeSelf) m.Texts.Go.SetActive(false);
                    continue;
                }
                if (Time.unscaledTime >= m.NextLook)
                {
                    // The unit may become known (or its side change) after the marker was made: then a new marker.
                    m.NextLook = Time.unscaledTime + 1f;
                    if (PingMarks.Of(p, "", "", listStyle: false).Layout.Kind != m.Kind) (stale = stale ?? new List<(ulong, uint)>()).Add(kv.Key);
                }
                GlobalPosition at = PingPositions.Map(p);
                m.Rect.localPosition = new Vector3(at.x, at.z, 0) * map.mapDisplayFactor;
                // Upright on the heading-up minimap, as the game keeps its icons.
                m.Rect.rotation = Quaternion.identity;
                double age = p.Age(now);
                m.Rect.localScale = Vector3.one * (size / layerScale);
                double life = PingService.Book.Limits.LifetimeOf(p);
                float alpha = (float)PingLook.Alpha(age, life);
                float labelAlpha = Mathf.Clamp01((float)((life - age) / PingLook.FadeOutSeconds));
                float half = MarkerSize / 2;
                // Phase 17: the ping colour straight away (the 0.11.0 flash is gone); the unit's map icon keeps the game's.
                Color shownColour = m.PingColour;
                Unit pingedUnit = m.Frame != null ? PingPositions.UnitOf(p) : null;
                UnitMapIcon unitIcon = pingedUnit != null && icons != null && icons.TryGetValue(pingedUnit, out UnitMapIcon foundIcon) ? foundIcon : null;
                bool pingColour = true;
                if (m.Frame != null && m.Box == null && PingBoxes.Ready(map))
                {
                    m.Box = PingBoxes.Make(map, "NO-Pings box " + p.Sender + "/" + p.Id);
                    if (m.Box != null) m.Box.Name.text = MapBoxRules.NameText(m.Code);
                }
                if (m.Box != null)
                {
                    // Phase 16: the game's lock box copy instead of the frame; while the game's own lock box is there our
                    // square and texts hide (phase 18: the top line stays, above the game's name).
                    TargetMarker gameBox = PingBoxes.LockBox(unitIcon);
                    m.LockBox = !MapBoxRules.Shows(gameBox != null);
                    if (!m.Box.Go.activeSelf) m.Box.Go.SetActive(true);
                    if (m.Box.Square.enabled == m.LockBox) m.Box.Square.enabled = !m.LockBox;
                    if (m.Frame.enabled) m.Frame.enabled = false;
                    if (m.Top.enabled) m.Top.enabled = false;
                    if (m.Bottom.enabled) m.Bottom.enabled = false;
                    bool gameIcon = unitIcon != null && unitIcon.gameObject.activeInHierarchy && unitIcon.iconImage != null && unitIcon.iconImage.enabled;
                    if (gameIcon) m.Rect.position = unitIcon.iconImage.rectTransform.position;
                    if (m.Shape.enabled == gameIcon) m.Shape.enabled = !gameIcon;
                    if (m.Shape.enabled) m.Shape.color = WithAlpha(m.Shape.color, alpha);
                    // Phase 24: "CMD PRIO TGT" over a commander target's code, also while the player has it locked.
                    string top = PingLines.TopLine(m.Kind, m.Commander) ?? "";
                    if (m.Box.Top.text != top) m.Box.Top.text = top;
                    if (m.LockBox)
                    {
                        // Phase 18 (Seb's try): pinged and locked: the game's box and texts, our top line above its name,
                        // hidden with the game's texts and at half strength while the game masks that box.
                        PingBoxes.Place(m.Box, gameIcon ? unitIcon : null, at, map, maximized);
                        if (m.Box.Name.enabled) m.Box.Name.enabled = false;
                        if (m.Box.Range.enabled) m.Box.Range.enabled = false;
                        (bool gameTexts, bool gameMasked) = PingBoxes.LockBoxState(gameBox);
                        float strength = (float)LockedTopLine.Alpha(gameTexts, gameMasked);
                        bool showTop = strength > 0 && top.Length > 0;
                        if (m.Box.Top.enabled != showTop) m.Box.Top.enabled = showTop;
                        m.Box.Top.color = WithAlpha(shownColour, labelAlpha * strength);
                    }
                    else
                    {
                        PingBoxes.Place(m.Box, gameIcon ? unitIcon : null, at, map, maximized);
                        m.Box.Square.color = WithAlpha(shownColour, Mathf.Max(alpha, 0.6f));
                        bool texts = MapBoxRules.ShowsTexts(PingBoxes.ShowTargetInfo, maximized);
                        if (m.Box.Name.enabled != texts) m.Box.Name.enabled = texts;
                        // Phase 17: "TGT" / "PNG" above the code; "RNG -" while the contact is outdated (TargetMarker.Update).
                        if (m.Box.Top.enabled != (texts && top.Length > 0)) m.Box.Top.enabled = texts && top.Length > 0;
                        m.Box.Top.color = WithAlpha(shownColour, labelAlpha);
                        string range = texts ? PingRange.Map(GameRange.Accurate(p), GameRange.Text(p)) : "";
                        if (m.Box.Range.text != range) m.Box.Range.text = range;
                        if (m.Box.Range.enabled != (texts && range.Length > 0)) m.Box.Range.enabled = texts && range.Length > 0;
                        m.Box.Name.color = WithAlpha(shownColour, labelAlpha);
                        m.Box.Range.color = WithAlpha(shownColour, labelAlpha);
                        if (maximized) boxed.Add((m, m.Box.Rect.position));
                    }
                    continue;
                }
                if (m.Frame != null)
                {
                    // Around the game's own icon of the unit where the map draws one: its place and its size.
                    UnitMapIcon icon = unitIcon;
                    bool gameIcon = icon != null && icon.gameObject.activeInHierarchy && icon.iconImage != null && icon.iconImage.enabled;
                    float frame = MarkerSize * (float)PingStyle.UnitIconScale;
                    if (gameIcon)
                    {
                        m.Rect.position = icon.iconImage.rectTransform.position;
                        RectTransform ir = icon.iconImage.rectTransform;
                        float world = Mathf.Max(ir.rect.width * Mathf.Abs(ir.lossyScale.x), ir.rect.height * Mathf.Abs(ir.lossyScale.y));
                        float unitWorld = Mathf.Max(1e-6f, Mathf.Abs(m.Rect.lossyScale.y));
                        frame = Mathf.Clamp(world / unitWorld * FramePadding, MarkerSize * FrameMin, MarkerSize * FrameMax);
                    }
                    if (m.Shape.enabled == gameIcon) m.Shape.enabled = !gameIcon;
                    m.Frame.rectTransform.sizeDelta = new Vector2(frame, frame);
                    m.Frame.color = WithAlpha(shownColour, Mathf.Max(alpha, 0.6f));
                    half = frame / 2;
                }
                else m.Shape.rectTransform.localScale = Vector3.one * (float)PingLook.Pulse(age);
                if (m.Shape.enabled) m.Shape.color = WithAlpha(m.Shape.color, alpha);
                if (m.Centre != null) m.Centre.color = new Color(m.Colour.r, m.Colour.g, m.Colour.b, alpha);
                if (m.Frame == null && m.Texts == null && PingBoxes.Ready(map))
                    m.Texts = PingBoxes.MakeTexts(map, "NO-Pings texts " + p.Sender + "/" + p.Id, MapTextKind.GroundPing);
                if (m.Texts != null)
                {
                    // Phase 19 (Seb: one text style): the sender and the range as the lock box's name and range texts, at
                    // their offsets from the centre, scaled like the lock box; no labels on the minimap.
                    if (m.Top.enabled) m.Top.enabled = false;
                    if (m.Bottom.enabled) m.Bottom.enabled = false;
                    if (m.Texts.Go.activeSelf != maximized) m.Texts.Go.SetActive(maximized);
                    if (!maximized) continue;
                    PingBoxes.Place(m.Texts, null, at, map, true);
                    if (m.Texts.Name.text != (m.Code ?? "")) m.Texts.Name.text = m.Code ?? "";
                    if (!m.Texts.Name.enabled) m.Texts.Name.enabled = true;
                    m.Texts.Name.color = WithAlpha(m.LabelColour, labelAlpha);
                    float? groundMetres = GameRange.Metres(p);
                    string groundRange = groundMetres.HasValue ? TabUi.DistanceText(groundMetres.Value) : "";
                    if (m.Texts.Range.text != groundRange) m.Texts.Range.text = groundRange;
                    if (m.Texts.Range.enabled != (groundRange.Length > 0)) m.Texts.Range.enabled = groundRange.Length > 0;
                    m.Texts.Range.color = WithAlpha(m.LabelColour, labelAlpha);
                    boxed.Add((m, m.Rect.position));
                    continue;
                }
                if (m.Top.enabled != maximized) m.Top.enabled = maximized;
                if (m.Bottom.enabled != maximized) m.Bottom.enabled = maximized;
                if (!maximized) continue;
                Color label = m.Frame != null ? (pingColour ? m.LabelColour : shownColour) : m.LabelColour;
                m.Top.color = WithAlpha(label, labelAlpha);
                m.Bottom.color = WithAlpha(label, labelAlpha);
                boxed.Add((m, m.Rect.position));
                // Phase 15: the game's 3D range from the own aircraft; none without one. Phase 17: "-" while the pinged
                // contact is outdated, back at once when it is accurate again (the key holds the test's result).
                float? metres = GameRange.Metres(p);
                bool accurate = GameRange.Accurate(p);
                int shownMetres = !accurate ? -3 : metres.HasValue ? (int)metres.Value : -2;
                if (shownMetres != m.ShownMetres)
                {
                    m.ShownMetres = shownMetres;
                    SetText(m.Bottom, !accurate ? "-" : metres.HasValue ? TabUi.DistanceText(metres.Value) : "");
                }
                float scale = m.Legacy ? labelScale : 1f;
                PlaceLabel(m.TopRect, scale, half, above: true);
                PlaceLabel(m.BottomRect, scale, half, above: false);
            }
            if (maximized) Mask();
            if (stale != null)
                foreach ((ulong, uint) key in stale)
                {
                    Destroy(markers[key]);
                    markers[key] = Create(markers[key].Ping);
                }
        }

        private static readonly List<(Marker m, Vector3 at)> boxed = new List<(Marker, Vector3)>();
        private static readonly List<(double x, double y, double created, int rank)> marks = new List<(double, double, double, int)>();
        private static readonly List<(double x, double y)> lockBoxes = new List<(double, double)>();

        /// <summary>
        /// Phase 16 (Seb, 2026-12-21), the game's rule for crowded lock boxes (TargetMarker.DynamicHide): a ping's mark is
        /// masked when a newer ping's mark or any game lock box lies within 80 units of it (transform.position) on the
        /// maximized map. Masked: a box in the ping colour at half strength with its name dimmed and no RNG line; a ground
        /// ping's name dimmed and no range. Replaces the 2e label rule on the map (the HUD keeps Core.LabelSpread).
        /// </summary>
        private static void Mask()
        {
            marks.Clear();
            // Phase 24 (Seb: commander markers always on top): commander marks rank above player marks.
            foreach ((Marker m, Vector3 at) in boxed) marks.Add((at.x, at.y, m.Ping.Created, m.Commander ? 1 : 0));
            PingBoxes.LockBoxes(DynamicMap.i, lockBoxes);
            bool[] masked = MapBoxRules.Masked(marks, lockBoxes);
            for (int i = 0; i < boxed.Count; i++)
            {
                Marker m = boxed[i].m;
                bool mask = masked[i];
                m.BoxMasked = mask;
                float strength = (float)MapBoxRules.Alpha(mask);
                PingBoxes.Box texts = m.Box ?? m.Texts;
                if (texts != null)
                {
                    Color c = texts.Square.color;
                    texts.Square.color = new Color(c.r, c.g, c.b, c.a * strength);
                    Color n = texts.Name.color;
                    texts.Name.color = new Color(n.r, n.g, n.b, n.a * strength);
                    Color tl = texts.Top.color;
                    texts.Top.color = new Color(tl.r, tl.g, tl.b, tl.a * strength);
                    if (mask && texts.Range.enabled) texts.Range.enabled = false;
                }
                else
                {
                    Color t = m.Top.color;
                    m.Top.color = new Color(t.r, t.g, t.b, t.a * strength);
                    if (mask && m.Bottom.enabled) m.Bottom.enabled = false;
                }
            }
        }

        private static Color WithAlpha(Color c, float a) => new Color(c.r, c.g, c.b, a);

        /// <summary>A label's centre above or below the marker's icon (or frame), clear of it.</summary>
        private static void PlaceLabel(RectTransform lr, float scale, float half, bool above)
        {
            lr.localScale = Vector3.one * scale;
            float y = half + 2 + lr.rect.height * scale / 2;
            lr.anchoredPosition = new Vector2(0, above ? y : -y);
        }

        private static void SetText(Graphic g, string text)
        {
            if (g is Text t) t.text = text;
            else if (g is TMP_Text tmp) tmp.text = text;
        }

        /// <summary>A marker and its lock-box copy.</summary>
        private static void Destroy(Marker m)
        {
            if (m == null) return;
            if (m.Go != null) Object.Destroy(m.Go);
            if (m.Box != null && m.Box.Go != null) Object.Destroy(m.Box.Go);
            if (m.Texts != null && m.Texts.Go != null) Object.Destroy(m.Texts.Go);
        }

        private static void ClearMarkers()
        {
            foreach (Marker m in markers.Values) Destroy(m);
            markers.Clear();
            builtRevision = -1;
        }

        private static void Bind(DynamicMap map)
        {
            // The lock-box copies live in the info layer, outside root (phase 16/19): they go with their markers.
            foreach (Marker m in markers.Values) Destroy(m);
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
                    Destroy(existing);
                }
                markers[key] = Create(p);
            }
            var gone = new List<(ulong, uint)>();
            foreach (KeyValuePair<(ulong, uint), Marker> kv in markers)
            {
                if (alive.Contains(kv.Key)) continue;
                Destroy(kv.Value);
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
            PingMark mark = PingMarks.Of(p, PingMarks.SenderName(p), "", listStyle: false);
            Color colour = mark.LabelColour;
            var m = new Marker
            {
                Ping = p, Go = go, Rect = rect, Group = group, Colour = Wingmen.ColourOf(p), Kind = mark.Layout.Kind, LabelColour = colour,
                PingColour = mark.Frame ?? colour, Friendly = mark.Friendly, Code = mark.Layout.Top, Commander = mark.Commander,
            };
            if (mark.Frame.HasValue)
            {
                // A unit ping: the unit's NATO icon (shown only while the map draws none of its own), the thick frame.
                float iconSize = MarkerSize * (float)PingStyle.UnitIconScale * 0.8f;
                m.Shape = Ui.Image(go.transform, "Icon", mark.Icon, new Vector2(iconSize, iconSize));
                m.Shape.preserveAspect = true;
                m.Shape.color = mark.IconColour;
                m.Frame = Ui.Image(go.transform, "Frame", Ui.Frame, Vector2.one * MarkerSize * (float)PingStyle.UnitIconScale);
                m.Frame.color = mark.Frame.Value;
            }
            else
            {
                m.Shape = Ui.Image(go.transform, "Shape", mark.Icon, new Vector2(MarkerSize, MarkerSize));
                m.Shape.color = mark.IconColour;
                m.Centre = Ui.Image(go.transform, "Centre", Ui.Dot, new Vector2(MarkerSize * 0.4f, MarkerSize * 0.4f));
                m.Centre.color = m.Colour;
            }
            m.Top = Label(go.transform, "Top", mark.Layout.Top, colour, out m.TopRect, out m.Legacy);
            m.Bottom = Label(go.transform, "Bottom", "", colour, out m.BottomRect, out _);
            return m;
        }

        /// <summary>A label: the waypoint label's own text (font, size, style, effects) with a dark outline, or the mod's text.</summary>
        private static Graphic Label(Transform parent, string name, string text, Color colour, out RectTransform rect, out bool legacy)
        {
            Text template = WaypointMap.LabelTemplate;
            if (template != null)
            {
                GameObject copy = Object.Instantiate(template.gameObject, parent, false);
                copy.name = name;
                foreach (MonoBehaviour mb in copy.GetComponentsInChildren<MonoBehaviour>(true))
                    if (mb != null && mb.GetType().Assembly == typeof(DynamicMap).Assembly) Object.DestroyImmediate(mb);
                Text label = copy.GetComponent<Text>();
                label.text = text;
                label.color = colour;
                label.alignment = TextAnchor.MiddleCenter;
                label.horizontalOverflow = HorizontalWrapMode.Overflow;
                label.raycastTarget = false;
                label.enabled = true;
                copy.SetActive(true);
                if (copy.GetComponent<Outline>() == null)
                {
                    Outline outline = copy.AddComponent<Outline>();
                    outline.effectColor = new Color(0, 0, 0, 0.9f);
                    outline.effectDistance = new Vector2(1.2f, -1.2f);
                }
                rect = label.rectTransform;
                rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.localRotation = Quaternion.identity;
                legacy = true;
                return label;
            }
            TextMeshProUGUI own = Ui.Text(parent, name, LabelSize, TextAlignmentOptions.Center);
            own.text = text;
            own.color = colour;
            own.fontStyle = FontStyles.Bold;
            rect = own.rectTransform;
            rect.sizeDelta = new Vector2(200, 22);
            legacy = false;
            return own;
        }
    }
}
