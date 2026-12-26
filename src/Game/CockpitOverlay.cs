using System;
using System.Collections.Generic;
using HarmonyLib;
using NOPings.Core;
using Ping = NOPings.Core.Ping;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace NOPings.Game
{
    // The active pings in the 3D view while the map is not maximized. An own screen-space overlay canvas, so it works
    // with both HUD modes (the legacy canvas HUD and the physical 3D HUD, which is GPU-instanced and cannot be extended).
    // A ping off screen or behind the camera gets the game's own off-screen target arrow (0.3.1, Gerry: "the vanilla
    // arrow shape", colours kept): the sprite, size and pivot of CombatHUD.targetArrow, placed where the game places it,
    // by HUDFunctions.PinToScreenEdge (on the screen edge, rotated by the angle minus 90 degrees), with the text at the
    // arrow's tail (CombatHUD.targetArrowTail), as CombatHUD.UpdateTargetArrow and SetTargetArrow do (0.35 IL). Until
    // the HUD is there, or if that fails, the mod's own chevron and edge pin (Core.ScreenEdge) stand in. Each marker shows
    // the sender and the horizontal distance from the own aircraft (or the camera) in the game's HUD text style (HudText)
    // and its own distance reading
    // (UnitConverter.DistanceReading: km/m or nm/yd as the player set it; 0.3.0 dropped the double "km / nm").
    // Waypoints go to the game's own objective markers (WaypointHud); only while those do not run (no mission runner,
    // objective markers off) this overlay draws the current waypoints too, as "WP1 - 2.1nm".
    // Phase 11 (Seb, 2026-12-21), like the game's target lock: on screen the name (ground ping) or the unit's code above
    // the icon and the range below; a unit ping shows the unit's own HUD icon (UnitDefinition.hostileIcon or
    // friendlyIcon, as HUDUnitMarker.SetFactionIcon picks it, 0.35 IL) half again as big, in the HUD's side colour, with
    // a thick frame (orange enemy, blue friendly, Core.PingStyle); off screen one line at the arrow's tail as before.
    // Phase 14 (Seb, 2026-12-21): every label is a copy of the game's own lock text on its HUD (HudLabels), laid out like
    // CombatHUD.ShowTargetInfo and so at the game's size: a unit ping's in the ping colour (orange, teal), flashing twice
    // with the marker when fresh; only the newest label shows where several crowd (2e). This canvas keeps the ground
    // ping rings, the waypoint icons and the edge arrows.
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
            /// <summary>The name or code above the icon, on screen (phase 11); the range goes in <see cref="Label"/> below.</summary>
            public TextMeshProUGUI Top;
            public Image Frame;
            public PingLookKind Kind;
            /// <summary>
            /// A known unit's ping (phase 12): the game's own marker shows the lock look (PingLocks); this overlay draws only
            /// the label, built like CombatHUD.targetInfo and centred on the marker, and the arrow off screen.
            /// </summary>
            public bool LockLabel;
            public string PlayerName;
            /// <summary>The pinged unit is on the viewer's side (teal), else orange (phase 14).</summary>
            public bool Friendly;
            /// <summary>Phase 24: the commander's mission target ("CMD PRIO TGT" / "RECON", lemon, ranked above player marks).</summary>
            public bool Commander;
            public float NextLook;
            /// <summary>The range text of the game-text label, rewritten in 100 m steps.</summary>
            public int RangeBucket = int.MinValue;
            public string Range;
            /// <summary>Half the icon's (or frame's) height in the marker's units, to clear it with the labels.</summary>
            public float IconHalf = IconSize / 2;
            public Color IconColour, FrameColour;
            public CanvasGroup Group;
            public string Name;
            public int ShownMetres = -1;
            /// <summary>The player's colour (0.3.6); the age fades the icon and the arrow, the label stays full bright.</summary>
            public Color Colour;
            /// <summary>The arrow is the game's sprite; its tail is where the text goes when off screen.</summary>
            public bool Vanilla;
            public Transform Tail;
            public bool LabelAtTail;
        }

        /// <summary>The game's off-screen target arrow, read once from the legacy HUD.</summary>
        private sealed class ArrowLook
        {
            public Sprite Sprite;
            public Vector2 Size, Pivot;
            public Image.Type Type;
            public bool PreserveAspect;
            /// <summary>Pixels per unit of the arrow on screen, from its canvas.</summary>
            public float PixelScale;
            /// <summary>The tail (text anchor) in the arrow's own units.</summary>
            public Vector3 Tail;
        }

        private static readonly AccessTools.FieldRef<CombatHUD, Image> hudArrow = AccessTools.FieldRefAccess<CombatHUD, Image>("targetArrow");
        private static readonly AccessTools.FieldRef<CombatHUD, Transform> hudArrowTail = AccessTools.FieldRefAccess<CombatHUD, Transform>("targetArrowTail");
        private static ArrowLook vanilla;
        private static float nextLookTry;
        private static bool pinFailed, lookFailed;

        private static Canvas canvas;
        private static int builtRevision = -1;
        private static int builtWaypoints;
        private static int builtColours = -1;
        private static readonly List<Ping> NoWaypoints = new List<Ping>();
        private static readonly Dictionary<(ulong, uint), Marker> markers = new Dictionary<(ulong, uint), Marker>();

        internal static void LateTick(double now)
        {
            Camera cam = CameraStateManager.i != null ? CameraStateManager.i.mainCamera : null;
            // Only in the cockpit view while flying (0.3.9: it showed in the aircraft selection before FLY).
            bool show = cam != null && !DynamicMap.mapMaximized && GameContext.InMatch && PingService.Book.Count > 0 && GameContext.InCockpitView;
            if (!show)
            {
                if (canvas != null && canvas.enabled) canvas.enabled = false;
                HudLabels.Hide();
                return;
            }
            if (canvas == null) Create();
            if (!canvas.enabled) canvas.enabled = true;
            List<Ping> waypoints = WaypointHud.VanillaActive ? NoWaypoints : WaypointHud.Targets();
            int signature = 17;
            foreach (Ping w in waypoints) signature = signature * 31 + (int)w.Id * 7 + (int)w.Sender;
            // The game's arrow and text style come with the HUD; markers made before get them on a rebuild.
            if ((vanilla == null && !lookFailed || !HudText.Ready) && Time.unscaledTime >= nextLookTry)
            {
                nextLookTry = Time.unscaledTime + 1f;
                bool arrowNew = vanilla == null && !lookFailed && TryVanillaLook();
                bool textNew = !HudText.Ready && HudText.TryResolve();
                if (arrowNew || textNew)
                {
                    foreach (Marker old in markers.Values) Object.Destroy(old.Go);
                    markers.Clear();
                    builtRevision = -1;
                }
            }
            if (builtColours != ColourStore.Signature)
            {
                // A player colour was picked on WING, or the colour menu changed one: every marker again.
                builtColours = ColourStore.Signature;
                foreach (Marker old in markers.Values) Object.Destroy(old.Go);
                markers.Clear();
                builtRevision = -1;
            }
            if (builtRevision != PingService.Book.Revision || builtWaypoints != signature) Rebuild(now, waypoints, signature);

            float scale = Screen.height / 1080f;
            // The game's text size for this HUD (phase 12: hmdTextSize or hudTextSize), read live, and its icon scaling.
            float fontSize = HudText.PixelSize / scale;
            float iconFactor = HudText.IconFactor;
            // Phase 14 (2a): the labels are copies of the game's own lock text on its HUD (HudLabels); the overlay's own
            // texts only stand in while that is not there.
            bool gameText = HudLabels.Begin();
            float labelSize = gameText ? HudLabels.ScreenSize(cam) : 0;
            List<(ulong, uint)> stale = null;
            foreach (KeyValuePair<(ulong, uint), Marker> kv in markers)
            {
                Marker m = kv.Value;
                Ping p = m.Ping;
                bool visible = p.Category == PingCategory.Waypoint || PingService.Drawn(p);
                if (m.Go.activeSelf != visible) m.Go.SetActive(visible);
                if (!visible) continue;
                bool waypointMarker = p.Category == PingCategory.Waypoint;
                if (!waypointMarker && Time.unscaledTime >= m.NextLook)
                {
                    // The unit may become known (or change sides) after the marker was made: then a new marker.
                    m.NextLook = Time.unscaledTime + 1f;
                    if (PingMarks.Of(p, "", "", listStyle: false, hud: true).Layout.Kind != m.Kind) (stale = stale ?? new List<(ulong, uint)>()).Add(kv.Key);
                }
                if (m.LockLabel)
                {
                    // Lock wins: while the player has the unit locked or selected, the game's lock shows; phase 18 (Seb's
                    // try): the ping's top line stays, alone, above the game's lock text.
                    Unit unit = PingPositions.UnitOf(p);
                    if (unit == null)
                    {
                        m.Go.SetActive(false);
                        continue;
                    }
                    if (PingLocks.LockedByPlayer(unit))
                    {
                        m.Go.SetActive(false);
                        string locked = PingLines.LockedHudText(TopLine(m), m.PlayerName != null);
                        if (gameText && locked != null && LockedAnchor(unit, p, cam, out Vector2 lockAt))
                        {
                            double lockLife = PingService.Book.Limits.LifetimeOf(p);
                            float lockFade = Mathf.Clamp01((float)((lockLife - p.Age(now)) / PingLook.FadeOutSeconds));
                            HudLabels.Add(lockAt, locked, new Color(m.Colour.r, m.Colour.g, m.Colour.b, lockFade), p.Created, m.Commander ? 1 : 0);
                        }
                        continue;
                    }
                }
                GlobalPosition world = PingPositions.World(p);
                Vector3 local = world.ToLocalPosition();
                bool gameMarker = m.LockLabel && PingLocks.TryMarkerScreen(PingPositions.UnitOf(p), out _);
                m.Rect.localScale = Vector3.one * scale;
                m.Shape.rectTransform.localScale = Vector3.one * iconFactor;
                if (Mathf.Abs(m.Label.fontSize - fontSize) > 0.05f) SizeLabel(m, fontSize, scale);
                bool offScreen = false;
                if (m.Vanilla && VanillaPin(local, out Vector2 at, out bool off, out float angle))
                {
                    m.Rect.anchoredPosition = at;
                    offScreen = off;
                    // Phase 19: never our label without its icon: where the game draws no marker for a known unit, ours.
                    m.Shape.enabled = !off && (!m.LockLabel || !gameMarker);
                    m.Arrow.enabled = off;
                    if (off)
                    {
                        m.Arrow.rectTransform.localEulerAngles = new Vector3(0, 0, angle - 90f);
                        m.Arrow.rectTransform.localScale = Vector3.one * (vanilla.PixelScale / scale);
                    }
                    PlaceLabel(m, off, scale);
                }
                else
                {
                    Vector3 screen = cam.WorldToScreenPoint(local);
                    EdgePin pin = ScreenEdge.Pin(screen.x, screen.y, screen.z, Screen.width, Screen.height, EdgeMargin * scale);
                    m.Rect.anchoredPosition = new Vector2((float)pin.X, (float)pin.Y);
                    offScreen = !pin.OnScreen;
                    m.Shape.enabled = !m.LockLabel || (pin.OnScreen && !gameMarker);
                    m.Arrow.enabled = !pin.OnScreen;
                    m.Arrow.rectTransform.localScale = Vector3.one * iconFactor;
                    if (!pin.OnScreen) m.Arrow.rectTransform.localEulerAngles = new Vector3(0, 0, (float)pin.Angle);
                    PlaceLabel(m, false, scale);
                }
                double age = p.Age(now);
                // Over its life a ping's icon and arrow fade (PingLook); the label stays at full brightness like the
                // game's objective label (0.3.6, Gerry: ours looked dim) until the last fade-out.
                float alpha = 1f, labelAlpha = 1f;
                if (p.Category != PingCategory.Waypoint)
                {
                    double life = PingService.Book.Limits.LifetimeOf(p);
                    alpha = (float)PingLook.Alpha(age, life);
                    labelAlpha = Mathf.Clamp01((float)((life - age) / PingLook.FadeOutSeconds));
                }
                m.Group.alpha = 1f;
                m.Shape.color = new Color(m.IconColour.r, m.IconColour.g, m.IconColour.b, alpha);
                if (m.Frame != null)
                {
                    m.Frame.enabled = !offScreen;
                    m.Frame.color = new Color(m.FrameColour.r, m.FrameColour.g, m.FrameColour.b, Mathf.Max(alpha, 0.6f));
                }
                m.Arrow.color = new Color(m.Colour.r, m.Colour.g, m.Colour.b, Mathf.Max(alpha, 0.6f) * labelAlpha);
                // Phase 17: the ping colour straight away (the 0.11.0 flash is gone).
                Color labelColour = m.Colour;
                if (gameText)
                {
                    if (m.Label.enabled) m.Label.enabled = false;
                    if (m.Top != null && m.Top.enabled) m.Top.enabled = false;
                    string range = RangeText(m);
                    HudLabels.Add(LabelAnchor(m, offScreen, labelSize), GameLabel(m, waypointMarker, offScreen, range),
                        new Color(labelColour.r, labelColour.g, labelColour.b, labelAlpha), p.Created, m.Commander ? 1 : 0);
                    continue;
                }
                if (!m.Label.enabled) m.Label.enabled = true;
                m.Label.color = new Color(labelColour.r, labelColour.g, labelColour.b, labelAlpha);
                // Phase 11: on screen the name or code above, the range below; off screen and for waypoints one line.
                // Phase 12: a known unit's label is one block centred on the game's marker, like CombatHUD.targetInfo.
                bool split = !waypointMarker && !offScreen && !m.LockLabel;
                if (m.LockLabel && !offScreen && !m.LabelAtTail) m.Label.rectTransform.anchoredPosition = Vector2.zero;
                if (m.Top != null)
                {
                    if (m.Top.enabled != split) m.Top.enabled = split;
                    if (split)
                    {
                        m.Top.color = m.Label.color;
                        if (Mathf.Abs(m.Top.fontSize - fontSize) > 0.05f) m.Top.fontSize = fontSize;
                        m.Top.rectTransform.sizeDelta = m.Label.rectTransform.sizeDelta;
                        m.Top.rectTransform.anchoredPosition = new Vector2(0, m.IconHalf + 2 + m.Top.rectTransform.sizeDelta.y / 2);
                    }
                }
                // Phase 17: no range while the pinged contact is outdated; the key holds the test's result, so the range is
                // back at the next update when the game calls it accurate again.
                float? gameMetres = GameRange.Accurate(p) ? GameRange.Metres(p) : null;
                if (gameMetres.HasValue)
                {
                    // Phase 15: the game's 3D range; the text rewritten when the metre changes or the label moves.
                    int shown = (int)gameMetres.Value * 4 + (split ? 1 : 0) + (offScreen ? 2 : 0);
                    if (shown != m.ShownMetres)
                    {
                        m.ShownMetres = shown;
                        string range = TabUi.DistanceText(gameMetres.Value);
                        // One line like the game's objective label ("WP1 - 2.1nm", off screen "MBT 7.3nm"), else the range;
                        // a known unit on screen as the game's target label (the top line, code, three line breaks, range).
                        m.Label.text = waypointMarker ? m.Name + " - " + range
                            : m.LockLabel && !offScreen ? PingLines.HudText(TopLine(m), m.PlayerName, m.Name, range)
                            : m.LockLabel ? PingLines.EdgeText(TopLine(m), m.Name, range)
                            : split ? range : m.Name + " " + range;
                    }
                }
                else if (m.ShownMetres != -2)
                {
                    m.ShownMetres = -2;
                    m.Label.text = m.LockLabel && !offScreen ? PingLines.HudText(TopLine(m), m.PlayerName, m.Name, null)
                        : m.LockLabel ? PingLines.EdgeText(TopLine(m), m.Name, null)
                        : split ? "" : m.Name;
                }
            }
            if (gameText) HudLabels.End(cam);
            if (stale != null)
                foreach ((ulong, uint) key in stale)
                {
                    Object.Destroy(markers[key].Go);
                    markers[key] = Make(markers[key].Ping);
                }
        }

        /// <summary>
        /// Phase 15: the game's own range (GameRange: 3D from the own aircraft, DistanceReading), rewritten when the metre
        /// changes; null without an own aircraft (no range, as the game).
        /// </summary>
        private static string RangeText(Marker m)
        {
            // Phase 17: none while the pinged contact is outdated (the game's 20 m test, asked every update).
            if (!GameRange.Accurate(m.Ping)) return null;
            float? metres = GameRange.Metres(m.Ping);
            if (!metres.HasValue) return null;
            int bucket = (int)metres.Value;
            if (bucket != m.RangeBucket || m.Range == null)
            {
                m.RangeBucket = bucket;
                m.Range = TabUi.DistanceText(metres.Value);
            }
            return m.Range;
        }

        /// <summary>
        /// The game-text label (phase 14): a unit ping as CombatHUD.ShowTargetInfo writes the lock ("[player]\ncode\n\n\nrange",
        /// centred on the marker); a ground ping the same with the sender's name; off screen one line at the arrow; a
        /// waypoint one line under its icon.
        /// </summary>
        private static string GameLabel(Marker m, bool waypoint, bool offScreen, string range)
        {
            if (offScreen) return m.LockLabel ? PingLines.EdgeText(TopLine(m), m.Name, range) : m.Name + (range != null ? " " + range : "");
            if (waypoint) return "\n\n\n" + m.Name + (range != null ? " - " + range : "");
            // Phase 17: a unit ping's "TGT" / "PNG" line above the code, the game's lock text layout kept (Core.PingLines).
            return m.LockLabel ? PingLines.HudText(TopLine(m), m.PlayerName, m.Name, range) : PingLock.LabelText(null, m.Name, range);
        }

        /// <summary>
        /// Where the game puts its lock text for a locked unit (CombatHUD.ShowTargetInfo, PhysicalHMDCenter.UpdateTargetInfo):
        /// at the unit's HUD marker, else at its known position's screen point; false behind the camera.
        /// </summary>
        private static bool LockedAnchor(Unit unit, Ping p, Camera cam, out Vector2 at)
        {
            if (PingLocks.TryMarkerScreen(unit, out at)) return true;
            Vector3 screen = cam.WorldToScreenPoint(PingPositions.World(p).ToLocalPosition());
            at = new Vector2(screen.x, screen.y);
            return screen.z > 0;
        }

        /// <summary>A unit ping's top line: "TGT" on an enemy, "PNG" on a friendly (phase 18: also while locked).</summary>
        private static string TopLine(Marker m) => m.LockLabel ? PingLines.TopLine(m.Kind, m.Commander) : null;

        /// <summary>Where the game-text label goes, in screen pixels: the game's marker, our icon, or the arrow's tail.</summary>
        private static Vector2 LabelAnchor(Marker m, bool offScreen, float size)
        {
            if (offScreen)
            {
                Vector3 tail = m.Tail != null ? m.Tail.position : m.Rect.position;
                float x = Mathf.Clamp(tail.x, size * 4, Mathf.Max(size * 4, Screen.width - size * 4));
                float y = Mathf.Clamp(tail.y, size, Mathf.Max(size, Screen.height - size));
                return new Vector2(x, y);
            }
            if (m.LockLabel && PingLocks.TryMarkerScreen(PingPositions.UnitOf(m.Ping), out Vector2 marker)) return marker;
            Vector3 at = m.Rect.position;
            return new Vector2(at.x, at.y);
        }

        /// <summary>
        /// The label's centre under the icon, as the game puts its objective label (centred 25 px below the marker's dot,
        /// ObjectiveOverlay.UpdateOverlay), or lower if the text is too tall to clear the icon.
        /// </summary>
        private static Vector2 UnderIcon(RectTransform label, float scale, float iconHalf = IconSize / 2) =>
            new Vector2(0, -Mathf.Max(25f / Mathf.Max(0.01f, scale), iconHalf + 2 + label.sizeDelta.y / 2));

        /// <summary>One line at the objective label's size; the box follows the font.</summary>
        private static void SizeLabel(Marker m, float fontSize, float scale)
        {
            m.Label.fontSize = fontSize;
            // The target label's block holds up to five lines (name, code, three breaks, range).
            m.Label.rectTransform.sizeDelta = new Vector2(Mathf.Max(360f, fontSize * 18f), fontSize * (m.LockLabel ? 7f : 1.5f));
            if (!m.LabelAtTail) m.Label.rectTransform.anchoredPosition = UnderIcon(m.Label.rectTransform, scale, m.IconHalf);
        }

        /// <summary>The game's edge pin (HUDFunctions.PinToScreenEdge): the screen point, or the point on the screen edge
        /// with the arrow's angle in degrees (0 = right, counter-clockwise) when off screen or behind.</summary>
        private static bool VanillaPin(Vector3 local, out Vector2 at, out bool off, out float angle)
        {
            at = default;
            off = false;
            angle = 0;
            if (pinFailed) return false;
            try
            {
                off = HUDFunctions.PinToScreenEdge(local, out Vector3 ray, out float radians);
                at = new Vector2(ray.x, ray.y);
                angle = radians * Mathf.Rad2Deg;
                return true;
            }
            catch (Exception e)
            {
                pinFailed = true;
                Plugin.Log.LogWarning("Cockpit overlay: the game's edge pin failed (" + e.Message + "); the mod's own stands in.");
                return false;
            }
        }

        /// <summary>On screen the text sits under the icon; off screen at the arrow's tail, centred, as the game's target
        /// text does, kept inside the screen.</summary>
        private static void PlaceLabel(Marker m, bool atTail, float scale)
        {
            RectTransform lr = m.Label.rectTransform;
            if (atTail != m.LabelAtTail)
            {
                m.LabelAtTail = atTail;
                if (!atTail) lr.anchoredPosition = UnderIcon(lr, scale, m.IconHalf);
            }
            if (!atTail || m.Tail == null) return;
            Vector3 tail = m.Tail.position;
            float halfW = lr.sizeDelta.x * 0.5f * scale, halfH = lr.sizeDelta.y * 0.5f * scale;
            tail.x = Mathf.Clamp(tail.x, halfW, Mathf.Max(halfW, Screen.width - halfW));
            tail.y = Mathf.Clamp(tail.y, halfH, Mathf.Max(halfH, Screen.height - halfH));
            lr.position = tail;
        }

        /// <summary>Reads the game's target arrow from the legacy HUD: sprite, size, pivot, scale on screen, tail.</summary>
        private static bool TryVanillaLook()
        {
            try
            {
                CombatHUD hud = CombatHUD.i;
                if (hud == null) return false;
                Image arrow = hudArrow(hud);
                if (arrow == null || arrow.sprite == null) return false;
                RectTransform rt = arrow.rectTransform;
                // The HUD canvas places the arrow in screen pixels (SetTargetArrow sets its position to the pinned point),
                // so its lossy scale is pixels per unit; outside sane values the 1080p size stands in.
                float pixelScale = Mathf.Abs(rt.lossyScale.x);
                float pixels = rt.rect.height * pixelScale;
                if (float.IsNaN(pixels) || pixels < 6f || pixels > 300f) pixelScale = Screen.height / 1080f;
                Transform tail = hudArrowTail(hud);
                Vector3 tailLocal = tail != null ? rt.InverseTransformPoint(tail.position) : new Vector3(0, -rt.rect.height, 0);
                vanilla = new ArrowLook
                {
                    Sprite = arrow.sprite,
                    Size = rt.rect.size,
                    Pivot = rt.pivot,
                    Type = arrow.type,
                    PreserveAspect = arrow.preserveAspect,
                    PixelScale = pixelScale,
                    Tail = tailLocal,
                };
                Plugin.Log.LogInfo("Cockpit overlay: the game's target arrow for pings off screen (sprite " + arrow.sprite.name + ", " +
                                   rt.rect.size + " units, pivot " + rt.pivot + ", " + pixelScale.ToString("0.###") + " px/unit, tail " + tailLocal + ").");
                return true;
            }
            catch (Exception e)
            {
                lookFailed = true;
                Plugin.Log.LogWarning("Cockpit overlay: the game's target arrow is not reachable (" + e.Message + "); the mod's chevron stands in.");
                return false;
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
            // The player's colour (0.3.6) for the labels and the arrow.
            Color color = Wingmen.ColourOf(p);
            PingMark mark = waypoint ? default : PingMarks.Of(p, PingMarks.SenderName(p), "", listStyle: false, hud: true);
            if (!waypoint) color = mark.LabelColour;
            // A waypoint has the game's waypoint sprite; a ping its mark (phase 11: the ring, or the unit's HUD icon).
            Sprite shapeSprite = !waypoint ? (mark.Icon == Ui.Ring ? Ui.HudRing : mark.Icon) : WaypointMap.WaypointSprite != null ? WaypointMap.WaypointSprite : Ui.Box;
            // Phase 12: no bigger NATO icon of our own on the HUD (the game's marker shows the lock look).
            float iconSize = IconSize;
            bool lockLabel = !waypoint && mark.Layout.UnitIcon && mark.Unit != null;
            string playerName = null;
            if (lockLabel)
            {
                // Phase 14: the label in the ping colour with the unit's marker (orange enemy, teal friendly), or the
                // sender's per Core.PingLock.HudLabelInSenderColour.
                color = PingLock.HudLabelInSenderColour ? Wingmen.ColourOf(p) : PingLocks.ColourOf(p, mark.Friendly);
                if (mark.Unit is Aircraft a && a.Player != null) playerName = GameContext.NameOf(a.Player.SteamID);
            }
            Image shape = Ui.Image(go.transform, "Shape", shapeSprite, new Vector2(iconSize, iconSize));
            shape.preserveAspect = true;
            // A known unit's stand-in icon (phase 19, only while the game draws no marker for it) in the ping colour.
            Color iconColour = waypoint || lockLabel ? color : mark.IconColour;
            shape.color = iconColour;
            // Phase 12 (Seb): no frame on the HUD (it drew a black box); the map keeps it.
            Image frame = null;
            float iconHalf = iconSize / 2;
            Image arrow;
            Transform tail = null;
            if (vanilla != null)
            {
                arrow = Ui.Image(go.transform, "Arrow", vanilla.Sprite, vanilla.Size);
                arrow.type = vanilla.Type;
                arrow.preserveAspect = vanilla.PreserveAspect;
                arrow.rectTransform.pivot = vanilla.Pivot;
                arrow.rectTransform.anchoredPosition = Vector2.zero;
                var t = new GameObject("Tail", typeof(RectTransform));
                t.transform.SetParent(arrow.transform, false);
                t.transform.localPosition = vanilla.Tail;
                tail = t.transform;
            }
            else
            {
                // The mod's chevron sits on its right half, so it points outward from the icon.
                arrow = Ui.Image(go.transform, "Arrow", Ui.Arrow, new Vector2(IconSize * 2.4f, IconSize * 2.4f));
            }
            arrow.color = color;
            arrow.enabled = false;
            TextMeshProUGUI label = Ui.Text(go.transform, "Label", LabelSize, TextAlignmentOptions.Center, outline: false);
            // The HUD's own text style, modelled on the objective label (0.3.6), in the player's colour.
            float scale = Screen.height / 1080f;
            HudText.Apply(label, scale);
            label.color = color;
            label.rectTransform.sizeDelta = new Vector2(Mathf.Max(360f, label.fontSize * 18f), label.fontSize * (lockLabel ? 7f : 1.5f));
            label.rectTransform.anchoredPosition = lockLabel ? Vector2.zero : UnderIcon(label.rectTransform, scale, iconHalf);
            string name = waypoint ? Waypoints.Title(p) : mark.Layout.Top;
            label.text = name;
            TextMeshProUGUI top = null;
            if (!waypoint)
            {
                top = Ui.Text(go.transform, "Top", LabelSize, TextAlignmentOptions.Center, outline: false);
                HudText.Apply(top, scale);
                top.color = color;
                top.text = name;
                top.rectTransform.sizeDelta = label.rectTransform.sizeDelta;
                top.rectTransform.anchoredPosition = new Vector2(0, iconHalf + 2 + top.rectTransform.sizeDelta.y / 2);
                top.enabled = false;
            }
            return new Marker
            {
                Ping = p, Go = go, Rect = rect, Shape = shape, Arrow = arrow, Label = label, Group = group, Name = name,
                Vanilla = vanilla != null, Tail = tail, Colour = color, Top = top, Frame = frame, IconHalf = iconHalf,
                LockLabel = lockLabel, PlayerName = playerName, Friendly = mark.Friendly, Commander = !waypoint && mark.Commander,
                IconColour = iconColour, FrameColour = mark.Frame ?? Color.clear, Kind = waypoint ? PingLookKind.Ground : mark.Layout.Kind,
            };
        }
    }
}
