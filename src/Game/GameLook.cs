using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using HarmonyLib;
using NuclearOption.UIStyleSystem;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace NOPings.Game
{
    // Phase 7 (Seb, 2026-12-20): the PNG and WP panels built from the game's own pieces, found at run time by type and
    // field (0.35 IL), never by child names:
    // - the title: the topmost plain text of the screen the tab copies ("TARGET SELECTION", "HUD OPTIONS");
    // - outlined buttons: the TGT tab's LASER button (TargetListSelector.toggleLaser: image = the outline, label), else
    //   a HUD mode button (HUDOptions.listModes), else the two buttonPrefabs. Green (ColorTheme.AllClear) when on, grey
    //   (#808080, HUDOptions_ToggleButton.colorIsOff) when off, as HUDOptions_ToggleButton.SetColor paints them;
    // - the red buttons: the TGT tab's CLEAR TARGETS button (clearButtonImage/Label), ColorTheme.Alert when there is
    //   something to clear, Color.gray when not (TargetListSelector.AddItem/RemoveItem);
    // - lists: the box around TargetListSelector.container (its ScrollRect, outline and scrollbar);
    // - rows: TargetListSelector.unitPrefab (TargetListSelector_UnitItem: unitIcon, unitName, unitDist). Its selection
    //   box is the Selectable whose stored listener calls TargetListSelector_UnitItem.ToggleSelect (the method has no
    //   caller in code; it deselects the row's unit, so every TGT row's box is checked).
    // A copy loses every game script except the theme appliers (TextStyleApplier, ImageStyleApplier, ButtonStyleApplier),
    // so it follows theme changes, and every stored listener (they point at the game's originals). Whatever is not found
    // or fails to copy keeps the TabUi look; each element logs once which way it went.
    internal static class GameLook
    {
        private static readonly AccessTools.FieldRef<TargetListSelector, GameObject> tgtUnitPrefab =
            Ref<TargetListSelector, GameObject>("unitPrefab");
        private static readonly AccessTools.FieldRef<TargetListSelector, GameObject> tgtButtonPrefab =
            Ref<TargetListSelector, GameObject>("buttonPrefab");
        private static readonly AccessTools.FieldRef<TargetListSelector, Transform> tgtContainer =
            Ref<TargetListSelector, Transform>("container");
        private static readonly AccessTools.FieldRef<TargetListSelector, Image> tgtClearImage =
            Ref<TargetListSelector, Image>("clearButtonImage");
        private static readonly AccessTools.FieldRef<TargetListSelector, TextMeshProUGUI> tgtClearLabel =
            Ref<TargetListSelector, TextMeshProUGUI>("clearButtonLabel");
        private static readonly AccessTools.FieldRef<HUDOptions_ToggleButton, Image> hudImage =
            Ref<HUDOptions_ToggleButton, Image>("image");
        private static readonly AccessTools.FieldRef<HUDOptions_ToggleButton, TextMeshProUGUI> hudLabel =
            Ref<HUDOptions_ToggleButton, TextMeshProUGUI>("label");
        private static readonly AccessTools.FieldRef<TargetListSelector_UnitItem, Image> itemIcon =
            Ref<TargetListSelector_UnitItem, Image>("unitIcon");
        private static readonly AccessTools.FieldRef<TargetListSelector_UnitItem, TextMeshProUGUI> itemName =
            Ref<TargetListSelector_UnitItem, TextMeshProUGUI>("unitName");
        private static readonly AccessTools.FieldRef<TargetListSelector_UnitItem, TextMeshProUGUI> itemDist =
            Ref<TargetListSelector_UnitItem, TextMeshProUGUI>("unitDist");
        private static readonly AccessTools.FieldRef<TargetListSelector_UnitItem, Image> itemMissilesIcon =
            Ref<TargetListSelector_UnitItem, Image>("missilesIcon");
        private static readonly AccessTools.FieldRef<TargetListSelector_UnitItem, TextMeshProUGUI> itemMissiles =
            Ref<TargetListSelector_UnitItem, TextMeshProUGUI>("missilesIndicator");
        private static readonly AccessTools.FieldRef<TargetListSelector_UnitItem, TextMeshProUGUI> itemLaser =
            Ref<TargetListSelector_UnitItem, TextMeshProUGUI>("laserIndicator");

        private static readonly HashSet<string> logged = new HashSet<string>();

        /// <summary>A field of the game; null (logged) when a game update renamed it, so that piece falls back instead of the tabs.</summary>
        private static AccessTools.FieldRef<T, F> Ref<T, F>(string name) where F : class
        {
            try { return AccessTools.FieldRefAccess<T, F>(name); }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("Panels: " + typeof(T).Name + "." + name + " not found (" + e.Message + ").");
                return null;
            }
        }

        private static F Read<T, F>(AccessTools.FieldRef<T, F> field, T o) where F : class where T : class => field != null && o != null ? field(o) : null;

        /// <summary>A template search that cannot take the panel down with it.</summary>
        private static T Safe<T>(Func<T> find, string element) where T : class
        {
            try { return find(); }
            catch (Exception e)
            {
                Logged(element, "looking for the game's piece failed (" + e.Message + ")");
                return null;
            }
        }

        // ---- colours: the theme's, read when painted, so a theme change takes effect at the next refresh ----

        /// <summary>On and the title's green: ColorTheme.AllClear (HUDOptions_ToggleButton.colorIsOn in the default context).</summary>
        internal static Color On => Theme(t => t.AllClear, TabUi.OnColor);
        internal static Color Off => TabUi.OffColor;
        /// <summary>The CLEAR TARGETS red (TargetListSelector.clearColor = ColorTheme.Alert).</summary>
        internal static Color Alert => Theme(t => t.Alert, new Color(1f, 0.25f, 0.21f));
        /// <summary>The RESET FILTER yellow (TargetListSelector.resetColor = ColorTheme.Warning): the armed "clear all".</summary>
        internal static Color Warning => Theme(t => t.Warning, new Color(1f, 0.85f, 0.2f));
        /// <summary>The clear button without anything to clear (TargetListSelector: Color.gray).</summary>
        internal static Color Idle => Color.gray;
        /// <summary>The map's unit icon colours (the TGT row's): a unit ping's NATO icon in the list and on the map.</summary>
        internal static Color HostileIcon => Theme(t => t.MapIconHostile, new Color(1f, 0.25f, 0.21f));
        internal static Color FriendlyIcon => Theme(t => t.MapIconFriendly, new Color(0.16f, 0.64f, 1f));
        /// <summary>The HUD's unit colours: a unit ping's NATO icon in the cockpit overlay.</summary>
        internal static Color HudHostile => Theme(t => t.HudUnitHostile, new Color(1f, 0.25f, 0.21f));
        internal static Color HudFriendly => Theme(t => t.HudUnitFriendly, new Color(0.16f, 0.64f, 1f));
        /// <summary>A selected friendly icon on the map: the current waypoint's icon.</summary>
        internal static Color Selected => Theme(t => t.MapIconFriendlySelected, new Color(1f, 1f, 0.4f));

        private static Color Theme(Func<ColorTheme, Color> pick, Color fallback)
        {
            try
            {
                ThemeGroup group = ThemeManager.Active;
                ColorTheme theme = group != null ? group.ColorTheme : null;
                return theme != null ? pick(theme) : fallback;
            }
            catch
            {
                return fallback;
            }
        }

        /// <summary>
        /// Calls <paramref name="changed"/> on a theme change, for as long as <paramref name="owner"/> lives (SafeEvent drops
        /// destroyed owners). The tabs only set a flag there and repaint on their next tick: the theme appliers of the
        /// copies may come later in the same event and would paint over a repaint done right away.
        /// </summary>
        internal static void WatchTheme(Object owner, Action changed)
        {
            try { ThemeManager.ThemeGroupChanged.AddListener(owner, changed); }
            catch (Exception e) { Plugin.Log.LogWarning("Panels: no theme-change hook (" + e.Message + "); colours follow at the next refresh."); }
        }

        internal static void Logged(string element, string way)
        {
            if (logged.Add(element)) Plugin.Log.LogInfo("Panels: " + element + ": " + way + ".");
        }

        // ---- the game's screens ----

        internal static TargetListSelector Tgt()
        {
            foreach (TargetListSelector s in Resources.FindObjectsOfTypeAll<TargetListSelector>())
                if (s != null && s.gameObject.scene.IsValid()) return s;
            return null;
        }

        internal static HUDOptions Hud()
        {
            foreach (HUDOptions h in Resources.FindObjectsOfTypeAll<HUDOptions>())
                if (h != null && h.gameObject.scene.IsValid()) return h;
            return null;
        }

        internal static MapOptions Map()
        {
            foreach (MapOptions m in Resources.FindObjectsOfTypeAll<MapOptions>())
                if (m != null && m.gameObject.scene.IsValid()) return m;
            return null;
        }

        // ---- copying ----

        /// <summary>
        /// A copy of <paramref name="template"/> under <paramref name="parent"/>: made under an inactive holder, so none of its
        /// scripts wakes up; the game's scripts removed except the theme appliers; every stored listener emptied.
        /// </summary>
        internal static GameObject Clone(GameObject template, Transform parent, string name)
        {
            var holder = new GameObject("NO-Pings copy holder");
            holder.SetActive(false);
            try
            {
                GameObject copy = Object.Instantiate(template, holder.transform, false);
                copy.name = name;
                Strip(copy);
                copy.transform.SetParent(parent, false);
                if (!copy.activeSelf) copy.SetActive(true);
                return copy;
            }
            finally
            {
                Object.Destroy(holder);
            }
        }

        private static void Strip(GameObject copy)
        {
            System.Reflection.Assembly game = typeof(MFDScreen).Assembly;
            foreach (MonoBehaviour mb in copy.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (mb == null || mb.GetType().Assembly != game || mb is StyleApplierBase) continue;
                try { Object.DestroyImmediate(mb); }
                catch (Exception e) { Plugin.Log.LogWarning("Panels: could not remove " + mb.GetType().Name + " from a copy: " + e.Message); }
            }
            foreach (Button b in copy.GetComponentsInChildren<Button>(true)) b.onClick = new Button.ButtonClickedEvent();
            foreach (Toggle t in copy.GetComponentsInChildren<Toggle>(true)) t.onValueChanged = new Toggle.ToggleEvent();
            foreach (Scrollbar s in copy.GetComponentsInChildren<Scrollbar>(true)) s.onValueChanged = new Scrollbar.ScrollEvent();
            foreach (Slider s in copy.GetComponentsInChildren<Slider>(true)) s.onValueChanged = new Slider.SliderEvent();
            foreach (ScrollRect r in copy.GetComponentsInChildren<ScrollRect>(true)) r.onValueChanged = new ScrollRect.ScrollRectEvent();
            foreach (EventTrigger e in copy.GetComponentsInChildren<EventTrigger>(true)) e.triggers.Clear();
        }

        /// <summary>The sibling indices from <paramref name="root"/> down to <paramref name="t"/>; null if it is not below it.</summary>
        private static List<int> PathOf(Transform root, Transform t)
        {
            var path = new List<int>();
            for (Transform p = t; p != root; p = p.parent)
            {
                if (p == null) return null;
                path.Insert(0, p.GetSiblingIndex());
            }
            return path;
        }

        /// <summary>The copy's counterpart of <paramref name="part"/> (a component of the template).</summary>
        internal static T Same<T>(GameObject template, Component part, GameObject copy) where T : Component
        {
            if (part == null) return null;
            List<int> path = PathOf(template.transform, part.transform);
            if (path == null) return null;
            Transform t = copy.transform;
            foreach (int i in path)
            {
                if (i >= t.childCount) return null;
                t = t.GetChild(i);
            }
            return t.GetComponent<T>();
        }

        private static LayoutElement Size(GameObject go, float height, float flexibleWidth)
        {
            LayoutElement le = go.GetComponent<LayoutElement>() ?? go.AddComponent<LayoutElement>();
            le.ignoreLayout = false;
            le.minHeight = le.preferredHeight = height;
            le.flexibleHeight = 0;
            le.minWidth = le.preferredWidth = 0;
            le.flexibleWidth = flexibleWidth;
            foreach (ContentSizeFitter f in go.GetComponents<ContentSizeFitter>()) Object.DestroyImmediate(f);
            return le;
        }

        private static void StretchLike(RectTransform rt, RectTransform root, float inset)
        {
            if (rt == null || rt == root) return;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(inset, 0);
            rt.offsetMax = new Vector2(-inset, 0);
        }

        /// <summary>
        /// A click goes to the nearest IPointerClickHandler above what the pointer hit; a Selectable left inside a copy
        /// (its listener emptied) would take it, so it gets the same action.
        /// </summary>
        private static void RouteClicks(GameObject copy, Action onClick)
        {
            foreach (Selectable s in copy.GetComponentsInChildren<Selectable>(true))
                if (s.gameObject != copy && s.GetComponent<TabUi.ClickRow>() == null) s.gameObject.AddComponent<TabUi.ClickRow>().OnClick = onClick;
        }

        /// <summary>A click target for <paramref name="go"/>: its own graphic, or a clear image.</summary>
        private static void Clickable(GameObject go, Action onClick)
        {
            Graphic g = go.GetComponent<Graphic>();
            if (g == null)
            {
                Image hit = go.AddComponent<Image>();
                hit.color = new Color(0, 0, 0, 0);
                g = hit;
            }
            g.raycastTarget = true;
            go.AddComponent<TabUi.ClickRow>().OnClick = onClick;
        }

        // ---- titles ----

        /// <summary>Our titles and the game's they copy, for the panel dump (phase 13).</summary>
        private static readonly List<(string tab, TMP_Text ours, TMP_Text template, float tgtSize)> titles = new List<(string, TMP_Text, TMP_Text, float)>();

        /// <summary>
        /// The screen's title, a copy of <paramref name="source"/>'s (the TGT tab's "TARGET SELECTION") with new text and its
        /// text settings exactly (phase 13, Seb 2026-12-21: ours came out smaller): font, material, size, style, spacing,
        /// alignment, wrapping, margins, auto-sizing as the TGT title has it, and its rect (height, place and width in the
        /// panel, from TgtLayout). It never shrinks: a long title that does not fit is the tab's business (WING's short one).
        /// With auto-sizing on in the TGT title, ours may not grow past the TGT title's shown size either.
        /// </summary>
        internal static TMP_Text Title(Transform parent, MFDScreen source, string text, TgtLayout.Measures m, string tab)
        {
            try
            {
                TMP_Text template = source != null ? FindTitle(source) : null;
                if (template != null)
                {
                    // A holder of the TGT title's height in the column; the copy in it at the TGT title's place and width.
                    var holder = new GameObject("Title", typeof(RectTransform));
                    holder.transform.SetParent(parent, false);
                    Size(holder, m != null ? m.TitleHeight : Mathf.Clamp(template.rectTransform.rect.height, 20, 44), 1);
                    GameObject copy = Clone(template.gameObject, holder.transform, "Title text");
                    foreach (ContentSizeFitter f in copy.GetComponents<ContentSizeFitter>()) Object.DestroyImmediate(f);
                    LayoutElement le = copy.GetComponent<LayoutElement>();
                    if (le != null) le.ignoreLayout = true;
                    TMP_Text title = copy.GetComponent<TMP_Text>();
                    float shown = CopyTextSettings(template, title);
                    title.text = text;
                    title.raycastTarget = false;
                    RectTransform rt = title.rectTransform;
                    rt.localScale = template.rectTransform.localScale;
                    rt.localRotation = Quaternion.identity;
                    if (m != null && m.TitleWidth > 1)
                    {
                        // Centred on the TGT title's middle, whatever the copy's scale (0.18.1, Seb).
                        (double centre, double width) = NOPings.Core.PanelTitle.Place(m.TitleLeft, m.TitleWidth, m.Left, rt.localScale.x);
                        rt.anchorMin = new Vector2(0, 0);
                        rt.anchorMax = new Vector2(0, 1);
                        rt.pivot = new Vector2(0.5f, 0.5f);
                        rt.sizeDelta = new Vector2((float)width, 0);
                        rt.anchoredPosition = new Vector2((float)centre, 0);
                    }
                    else TabUi.Stretch(rt, 0, 0);
                    titles.RemoveAll(e => e.tab == tab || e.ours == null);
                    titles.Add((tab, title, template, shown));
                    Logged("title", "copies of \"" + template.text.Trim() + "\" (" + source.name + "), its text settings and rect (" + Describe(template, shown) + ")");
                    return title;
                }
                Logged("title", "the screen has no plain title, the mod's own");
            }
            catch (Exception e)
            {
                Logged("title", "copying the game's failed (" + e.Message + "), the mod's own");
            }
            TextMeshProUGUI own = TabUi.Label(parent, text, 22, m != null ? m.TitleHeight : 30);
            own.alignment = TextAlignmentOptions.Center;
            own.color = On;
            return own;
        }

        /// <summary>The template's text settings on <paramref name="to"/>; returns the size the template shows.</summary>
        private static float CopyTextSettings(TMP_Text from, TMP_Text to)
        {
            to.font = from.font;
            if (from.fontSharedMaterial != null) to.fontSharedMaterial = from.fontSharedMaterial;
            to.fontStyle = from.fontStyle;
            to.characterSpacing = from.characterSpacing;
            to.wordSpacing = from.wordSpacing;
            to.lineSpacing = from.lineSpacing;
            to.alignment = from.alignment;
            to.textWrappingMode = from.textWrappingMode;
            to.overflowMode = from.overflowMode;
            to.margin = from.margin;
            to.enableAutoSizing = from.enableAutoSizing;
            float shown = from.fontSize;
            if (from.enableAutoSizing)
            {
                to.fontSizeMin = Math.Min(from.fontSizeMin, shown);
                to.fontSizeMax = shown;
            }
            to.fontSize = shown;
            return shown;
        }

        private static string Describe(TMP_Text t, float tgtSize)
        {
            Rect r = t.rectTransform.rect;
            return t.fontSize.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + " pt" +
                   (t.enableAutoSizing ? " (auto-size " + t.fontSizeMin.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + "-" +
                                         t.fontSizeMax.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + ")" : ", no auto-size") +
                   ", TGT size " + tgtSize.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + " pt, " + t.alignment + ", " +
                   t.textWrappingMode + ", font " + (t.font != null ? t.font.name : "none") + ", spacing " +
                   t.characterSpacing.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + ", rect " + r.width.ToString("0") + "x" + r.height.ToString("0");
        }

        /// <summary>The TGT title and ours, for the panel dump.</summary>
        internal static string TitleReport()
        {
            var sb = new System.Text.StringBuilder();
            TargetListSelector tgt = Tgt();
            TMP_Text live = tgt != null && tgt.screen != null ? FindTitle(tgt.screen) : null;
            sb.Append("TGT \"").Append(live != null ? live.text.Trim() : "?").Append("\": ").Append(live != null ? Describe(live, live.fontSize) : "not found").Append('\n');
            foreach ((string tab, TMP_Text ours, TMP_Text _, float size) in titles)
                if (ours != null) sb.Append(tab).Append(" \"").Append(ours.text).Append("\": ").Append(Describe(ours, size)).Append('\n');
            return sb.ToString();
        }

        /// <summary>
        /// Whether <paramref name="text"/> fits the title's width at the TGT title's size, without shrinking (phase 13);
        /// null while the title has no width yet (not laid out).
        /// </summary>
        internal static bool? TitleFits(TMP_Text title, string text)
        {
            Vector4 margin = title.margin;
            float width = title.rectTransform.rect.width - margin.x - margin.z;
            if (width <= 1) return null;
            bool auto = title.enableAutoSizing;
            float size = title.fontSize;
            float tgt = size;
            foreach ((string _, TMP_Text ours, TMP_Text __, float s) in titles)
                if (ours == title) tgt = s;
            title.enableAutoSizing = false;
            title.fontSize = tgt;
            float needed = title.GetPreferredValues(text, float.PositiveInfinity, float.PositiveInfinity).x;
            title.fontSize = size;
            title.enableAutoSizing = auto;
            return NOPings.Core.PanelTitle.Fits(needed, width);
        }

        /// <summary>The topmost text of the screen that belongs to no button, no list and not the tab button.</summary>
        internal static TMP_Text FindTitle(MFDScreen screen)
        {
            Transform root = screen.displayPanel != null ? screen.displayPanel.transform : screen.transform;
            TMP_Text best = null;
            float bestTop = float.MinValue;
            var corners = new Vector3[4];
            foreach (TMP_Text t in root.GetComponentsInChildren<TMP_Text>(true))
            {
                if (t == null || !t.enabled || string.IsNullOrWhiteSpace(t.text) || t == screen.label || !ShownUnder(t.transform, root)) continue;
                if (t.GetComponentInParent<Selectable>(true) != null || t.GetComponentInParent<ScrollRect>(true) != null) continue;
                if (UnderClickHandler(t.transform, root)) continue;
                t.rectTransform.GetWorldCorners(corners);
                float top = root.InverseTransformPoint(corners[1]).y;
                if (top > bestTop + 0.5f)
                {
                    best = t;
                    bestTop = top;
                }
            }
            return best;
        }

        /// <summary>Whether <paramref name="t"/> and its parents up to <paramref name="root"/> are switched on (the screen itself may be closed).</summary>
        private static bool ShownUnder(Transform t, Transform root)
        {
            for (Transform p = t; p != null && p != root; p = p.parent)
                if (!p.gameObject.activeSelf) return false;
            return true;
        }

        private static bool UnderClickHandler(Transform t, Transform root)
        {
            for (Transform p = t; p != null; p = p.parent)
            {
                foreach (MonoBehaviour mb in p.GetComponents<MonoBehaviour>())
                    if (mb is IPointerClickHandler) return true;
                if (p == root) break;
            }
            return false;
        }

        // ---- outlined buttons ----

        /// <summary>A button of the panels: the game's outlined one, or the mod's bar button.</summary>
        internal sealed class LookButton
        {
            internal GameObject Go;
            internal Image Outline;
            internal TMP_Text Label;
            internal bool Game;

            internal string Text
            {
                get => Label.text;
                set { if (Label.text != value) Label.text = value; }
            }

            /// <summary>On green or off grey (the game's on/off button).</summary>
            internal void Set(bool on)
            {
                if (Game) Paint(on ? GameLook.On : GameLook.Off);
                else TabUi.Highlight((Outline, (TextMeshProUGUI)Label), on);
            }

            /// <summary>Read only (phase 8, a wingman's waypoint): the chosen one dim green, the others dim grey.</summary>
            internal void SetDisabled(bool chosen)
            {
                Color c = chosen ? GameLook.On : GameLook.Off;
                Paint(new Color(c.r, c.g, c.b, chosen ? 0.5f : 0.35f));
            }

            /// <summary>One of several colours to choose from (phase 29): in its colour, the outline dim unless it is the chosen one.</summary>
            internal void PaintColour(Color c, bool chosen)
            {
                Label.color = c;
                if (Game && Outline != null) Outline.color = new Color(c.r, c.g, c.b, chosen ? 1f : 0.3f);
            }

            /// <summary>Outline and text in <paramref name="c"/>, as the game paints its buttons.</summary>
            internal void Paint(Color c)
            {
                if (Game)
                {
                    if (Outline != null) Outline.color = c;
                    Label.color = c;
                    return;
                }
                if (Outline != null) Outline.color = TabUi.BarColor;
                Label.color = c;
                Label.fontStyle = FontStyles.Normal;
            }
        }

        internal sealed class ButtonTemplate
        {
            internal GameObject Root;
            internal Image Outline;
            internal TMP_Text Label;
            internal string From;
        }

        private static ButtonTemplate buttonTemplate;
        private static ButtonTemplate clearTemplate;
        private static bool clearSearched;

        private static ButtonTemplate FindButtonTemplate()
        {
            if (buttonTemplate != null && buttonTemplate.Root != null && buttonTemplate.Outline != null && buttonTemplate.Label != null) return buttonTemplate;
            buttonTemplate = null;
            TargetListSelector tgt = Tgt();
            HUDOptions hud = Hud();
            var candidates = new List<(GameObject root, Image image, TMP_Text label, string from)>();
            if (tgt != null && tgt.toggleLaser != null)
                candidates.Add((tgt.toggleLaser.gameObject, tgt.toggleLaser.image, tgt.toggleLaser.label, "the TGT tab's LASER button"));
            if (tgt != null && tgt.toggleFollowHUD != null)
                candidates.Add((tgt.toggleFollowHUD.gameObject, tgt.toggleFollowHUD.image, tgt.toggleFollowHUD.label, "the TGT tab's follow-HUD button"));
            if (hud != null && hud.listModes != null)
                foreach (HUDOptions_ToggleButton m in hud.listModes)
                    if (m != null) candidates.Add((m.gameObject, Read(hudImage, m), Read(hudLabel, m), "a HUD tab mode button"));
            HUDOptions_ToggleButton hudPrefab = hud != null && hud.buttonPrefab != null ? hud.buttonPrefab.GetComponent<HUDOptions_ToggleButton>() : null;
            if (hudPrefab != null) candidates.Add((hud.buttonPrefab, Read(hudImage, hudPrefab), Read(hudLabel, hudPrefab), "HUDOptions.buttonPrefab"));
            GameObject tgtPrefab = tgt != null ? Read(tgtButtonPrefab, tgt) : null;
            TargetListSelector_ToggleButton tgtButton = tgtPrefab != null ? tgtPrefab.GetComponent<TargetListSelector_ToggleButton>() : null;
            if (tgtButton != null) candidates.Add((tgtPrefab, tgtButton.image, tgtButton.label, "TargetListSelector.buttonPrefab"));
            foreach ((GameObject root, Image image, TMP_Text label, string from) in candidates)
            {
                if (root == null || image == null || label == null) continue;
                if (PathOf(root.transform, image.transform) == null || PathOf(root.transform, label.transform) == null) continue;
                buttonTemplate = new ButtonTemplate { Root = root, Outline = image, Label = label, From = from };
                break;
            }
            return buttonTemplate;
        }

        /// <summary>The TGT tab's CLEAR TARGETS button: the smallest object holding its image and label.</summary>
        internal static ButtonTemplate FindClearTemplate()
        {
            if (clearTemplate != null && clearTemplate.Root != null) return clearTemplate;
            if (clearSearched && clearTemplate == null) return null;
            clearSearched = true;
            clearTemplate = null;
            TargetListSelector tgt = Tgt();
            if (tgt == null) return null;
            Image image = Read(tgtClearImage, tgt);
            TMP_Text label = Read(tgtClearLabel, tgt);
            if (image == null || label == null) return null;
            Transform root = image.transform;
            while (root != null && PathOf(root, label.transform) == null) root = root.parent;
            if (root == null || root == tgt.transform || (tgt.screen != null && root == tgt.screen.transform)) return null;
            // It must be the button alone: no list, at most two texts.
            Transform list = Read(tgtContainer, tgt);
            if (list != null && list.IsChildOf(root)) return null;
            if (root.GetComponentsInChildren<TMP_Text>(true).Length > 2 || root.GetComponentInChildren<ScrollRect>(true) != null) return null;
            clearTemplate = new ButtonTemplate { Root = root.gameObject, Outline = image, Label = label, From = "the TGT tab's CLEAR TARGETS button" };
            return clearTemplate;
        }

        internal static Sprite OutlineSprite()
        {
            ButtonTemplate t = Safe(FindButtonTemplate, "outlined buttons");
            return t != null && t.Outline.sprite != null && t.Outline.sprite.border != Vector4.zero ? t.Outline.sprite : null;
        }

        /// <summary>An outlined button in a horizontal row (equal widths), the game's or the mod's bar button.</summary>
        internal static LookButton Button(Transform parent, string text, float height, Action onClick) =>
            FromTemplate(parent, text, height, onClick, Safe(FindButtonTemplate, "outlined buttons"), "outlined buttons", false);

        /// <summary>A button in the CLEAR TARGETS style; <see cref="LookButton.Paint"/> it <see cref="Alert"/> or <see cref="Idle"/>.</summary>
        /// <param name="size">The TGT clear button's size (TgtLayout): a fixed square two-line button like CLEAR / TARGETS.</param>
        internal static LookButton ClearStyle(Transform parent, string text, float height, Action onClick, Vector2? size = null)
        {
            ButtonTemplate t = Safe(FindClearTemplate, "clear buttons");
            LookButton b;
            if (t != null)
            {
                b = FromTemplate(parent, text, height, onClick, t, "clear buttons", true);
                // Phase 27 (Seb: exactly like RESET FILTER and CLEAR TARGETS): the frame had their size, the text shrank to fit.
                TgtButtonText(b, t);
            }
            else
            {
                Logged("clear buttons", "the TGT tab's clear button was not found, outlined buttons in red");
                b = Button(parent, text, height, onClick);
            }
            if (size.HasValue && size.Value.x > 10 && size.Value.y > 10)
            {
                LayoutElement le = b.Go.GetComponent<LayoutElement>() ?? b.Go.AddComponent<LayoutElement>();
                le.minWidth = le.preferredWidth = size.Value.x;
                le.flexibleWidth = 0;
                le.minHeight = le.preferredHeight = size.Value.y;
                if (!b.Game) b.Label.textWrappingMode = TextWrappingModes.Normal;
            }
            return b;
        }

        /// <summary>
        /// Equal buttons side by side (phase 27, the WP tab): the outlined button's frame, which is made for any width, a share
        /// of the row each, with the TGT clear button's text.
        /// </summary>
        internal static LookButton EqualButton(Transform parent, string text, float height, Action onClick)
        {
            LookButton b = Button(parent, text, height, onClick);
            TgtButtonText(b, Safe(FindClearTemplate, "clear buttons"));
            return b;
        }

        /// <summary>The TGT clear button's text settings: its fixed size as drawn (no shrinking), over the whole button, not cut.</summary>
        private static void TgtButtonText(LookButton b, ButtonTemplate t)
        {
            if (!b.Game || t == null) return;
            float scale = b.Label.transform.localScale.y;
            b.Label.enableAutoSizing = false;
            b.Label.fontSize = scale > 0.01f ? t.Label.fontSize * t.Label.transform.localScale.y / scale : t.Label.fontSize;
            b.Label.textWrappingMode = t.Label.textWrappingMode;
            b.Label.overflowMode = t.Label.overflowMode;
            if (b.Label.transform != b.Go.transform) StretchLike(b.Label.rectTransform, (RectTransform)b.Go.transform, 0);
        }

        private static LookButton FromTemplate(Transform parent, string text, float height, Action onClick, ButtonTemplate t, string element, bool keepWrap)
        {
            if (t != null)
            {
                try
                {
                    GameObject copy = Clone(t.Root, parent, "Button " + text);
                    Image outline = Same<Image>(t.Root, t.Outline, copy);
                    TMP_Text label = Same<TMP_Text>(t.Root, t.Label, copy);
                    if (outline == null || label == null) throw new InvalidOperationException("the copy lacks its outline or label");
                    var rt = (RectTransform)copy.transform;
                    // Outline over the whole button, text across it: the copy gets the row's size, not the template's.
                    StretchLike(outline.rectTransform, rt, 0);
                    StretchLike(label.rectTransform, rt, 2);
                    Size(copy, height, 1);
                    label.text = text;
                    label.alignment = TextAlignmentOptions.Center;
                    label.enableAutoSizing = true;
                    label.fontSizeMax = Math.Max(10, t.Label.fontSize);
                    label.fontSizeMin = 7;
                    if (!keepWrap) label.textWrappingMode = TextWrappingModes.NoWrap;
                    label.raycastTarget = false;
                    outline.raycastTarget = true;
                    outline.enabled = true;
                    label.enabled = true;
                    copy.AddComponent<TabUi.ClickRow>().OnClick = onClick;
                    RouteClicks(copy, onClick);
                    var b = new LookButton { Go = copy, Outline = outline, Label = label, Game = true };
                    b.Set(false);
                    Logged(element, "copies of " + t.From);
                    return b;
                }
                catch (Exception e)
                {
                    Logged(element, "copying " + t.From + " failed (" + e.Message + "), the mod's bar buttons");
                }
            }
            else Logged(element, "no game button found, the mod's bar buttons");
            (Image bg, TextMeshProUGUI label) own = TabUi.BarButton(parent, text, height, 13, onClick);
            var fallback = new LookButton { Go = own.bg.gameObject, Outline = own.bg, Label = own.label, Game = false };
            fallback.Set(false);
            return fallback;
        }

        // ---- rows of buttons ----

        /// <summary>A horizontal row of a fixed height; children share the width by their flexible widths.</summary>
        internal static GameObject HRow(Transform parent, string name, float height, float spacing = 4)
        {
            var row = new GameObject(name, typeof(RectTransform));
            row.transform.SetParent(parent, false);
            var h = row.AddComponent<HorizontalLayoutGroup>();
            h.spacing = spacing;
            h.childAlignment = TextAnchor.MiddleLeft;
            h.childControlWidth = h.childControlHeight = true;
            h.childForceExpandWidth = false;
            h.childForceExpandHeight = true;
            LayoutElement le = row.AddComponent<LayoutElement>();
            le.minHeight = le.preferredHeight = height;
            le.flexibleHeight = 0;
            return row;
        }

        /// <summary>Empty room in a row: <paramref name="flexibleWidth"/> shares of its width.</summary>
        internal static void Filler(Transform row, float flexibleWidth)
        {
            var go = new GameObject("Filler", typeof(RectTransform));
            go.transform.SetParent(row, false);
            LayoutElement le = go.AddComponent<LayoutElement>();
            le.minWidth = le.preferredWidth = 0;
            le.flexibleWidth = flexibleWidth;
        }

        /// <summary>The label on the left of a MAP OPTIONS row: the buttons' font, upper case, in the theme's green.</summary>
        private static TMP_Text RowLabel(Transform row, string text, List<Action> refreshers)
        {
            TextMeshProUGUI label = Ui.Text(row, "Label", 13, TextAlignmentOptions.MidlineLeft, outline: false);
            ButtonTemplate t = Safe(FindButtonTemplate, "outlined buttons");
            if (t != null && t.Label.font != null)
            {
                label.font = t.Label.font;
                if (t.Label.fontSharedMaterial != null) label.fontSharedMaterial = t.Label.fontSharedMaterial;
            }
            label.text = text.ToUpperInvariant();
            label.enableAutoSizing = true;
            label.fontSizeMax = 13;
            label.fontSizeMin = 8;
            LayoutElement le = label.gameObject.AddComponent<LayoutElement>();
            le.minWidth = le.preferredWidth = 0;
            le.flexibleWidth = 3;
            refreshers.Add(() => label.color = On);
            return label;
        }

        private static Transform ButtonHolder(Transform row, float flexibleWidth)
        {
            GameObject holder = HRow(row, "Buttons", 0);
            LayoutElement le = holder.GetComponent<LayoutElement>();
            le.minHeight = le.preferredHeight = -1;
            le.minWidth = le.preferredWidth = 0;
            le.flexibleWidth = flexibleWidth;
            holder.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = true;
            return holder.transform;
        }

        /// <summary>
        /// A MAP OPTIONS row of on/off buttons (label left, buttons right; each green when on, grey when off), one per config
        /// switch. <paramref name="caption"/> null: the buttons take the whole width.
        /// </summary>
        internal static void Switches(Transform parent, string caption, (string text, ConfigEntry<bool> entry)[] items, List<Action> refreshers,
            Action changed, float height = 26)
        {
            GameObject row = HRow(parent, "Switches " + (caption ?? items[0].text), height);
            if (caption != null) RowLabel(row.transform, caption, refreshers);
            Transform holder = ButtonHolder(row.transform, caption != null ? 7 : 10);
            foreach ((string text, ConfigEntry<bool> entry) in items)
            {
                ConfigEntry<bool> e = entry;
                LookButton b = Button(holder, text, height, () =>
                {
                    e.Value = !e.Value;
                    changed?.Invoke();
                });
                refreshers.Add(() => b.Set(e.Value));
            }
        }

        /// <summary>
        /// A segmented row: one of <paramref name="count"/> values, the chosen one green (MAP OPTIONS' ICONS row);
        /// <paramref name="chosen"/> may be -1 (none lit). While <paramref name="editable"/> says no, the row is greyed and
        /// takes no clicks (phase 8: a wingman's waypoint).
        /// </summary>
        internal static List<LookButton> Choice(Transform parent, string caption, int count, Func<int, string> labelOf, Func<int> chosen,
            Action<int> choose, List<Action> refreshers, Action changed, float height = 26, Func<bool> editable = null)
        {
            GameObject row = HRow(parent, "Choice " + (caption ?? labelOf(0)), height);
            if (caption != null) RowLabel(row.transform, caption, refreshers);
            Transform holder = ButtonHolder(row.transform, caption != null ? 7 : 10);
            var buttons = new List<LookButton>();
            for (int i = 0; i < count; i++)
            {
                int index = i;
                buttons.Add(Button(holder, labelOf(i), height, () =>
                {
                    if (editable != null && !editable()) return;
                    if (chosen() == index) return;
                    choose(index);
                    changed?.Invoke();
                }));
            }
            refreshers.Add(() =>
            {
                int c = chosen();
                bool on = editable == null || editable();
                for (int i = 0; i < buttons.Count; i++)
                {
                    buttons[i].Text = labelOf(i);
                    if (on) buttons[i].Set(i == c);
                    else buttons[i].SetDisabled(i == c);
                }
            });
            return buttons;
        }

        /// <summary>A column in an outline like the MAP OPTIONS groups (the buttons' outline sprite, dimmed); without one, a plain column.</summary>
        internal static GameObject Group(Transform parent, string name, List<Action> refreshers)
        {
            GameObject col = TabUi.Column(parent, name, 4);
            Sprite outline = OutlineSprite();
            if (outline == null)
            {
                Logged("groups", "no outline sprite, plain columns");
                return col;
            }
            col.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(6, 6, 6, 6);
            Image img = col.AddComponent<Image>();
            img.sprite = outline;
            img.type = Image.Type.Sliced;
            img.raycastTarget = false;
            refreshers.Add(() =>
            {
                Color c = On;
                img.color = new Color(c.r, c.g, c.b, 0.55f);
            });
            Logged("groups", "outlined with the buttons' sprite " + outline.name);
            return col;
        }

        // ---- lists ----

        internal sealed class ListTemplate
        {
            internal Transform Box;
            internal ScrollRect Scroll;
            internal RectTransform Content;
            internal float Extra;
            internal float Spacing;
            internal float Top;
            /// <summary>The rows' inner margin inside the box (Seb, 2026-12-21: the box and the text touched the outline).</summary>
            internal int PadLeft, PadRight;
            internal string Measured;
        }

        /// <summary>The gap rows keep to the list box's outline, in the box's units (a few px, as the TGT rows keep).</summary>
        private const float RowGap = 4f;

        /// <summary>What the last list copy measured, for the log and the panel dump.</summary>
        internal static string ListMargins { get; private set; } = "not measured";

        /// <summary>A rectangle of <paramref name="rt"/> in <paramref name="space"/>'s local units.</summary>
        internal static Rect RectIn(RectTransform space, RectTransform rt)
        {
            var c = new Vector3[4];
            rt.GetWorldCorners(c);
            Vector3 a = space.InverseTransformPoint(c[0]), b = space.InverseTransformPoint(c[2]);
            return Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
        }

        /// <summary>
        /// The rows' inner margin, measured on the live TGT list: the widest sliced outline among the box's own images,
        /// less what the viewport is inset from the box already, plus <see cref="RowGap"/>. Never less than the game's own
        /// layout padding. The scrollbar where it lies over the viewport is measured for the log only (phase 13: the row
        /// texts keep off it while it shows, RowLine).
        /// </summary>
        private static void MeasureMargins(ListTemplate t, VerticalLayoutGroup layout)
        {
            var boxRect = (RectTransform)t.Box;
            RectTransform view = t.Scroll.viewport != null ? t.Scroll.viewport : (RectTransform)t.Scroll.transform;
            Transform bar = t.Scroll.verticalScrollbar != null ? t.Scroll.verticalScrollbar.transform : null;
            float border = 0;
            foreach (Image img in t.Box.GetComponentsInChildren<Image>(true))
            {
                if (img.transform.IsChildOf(t.Content) || (bar != null && img.transform.IsChildOf(bar))) continue;
                if (img.sprite == null || img.type != Image.Type.Sliced) continue;
                float ppu = Mathf.Max(0.01f, img.pixelsPerUnit * img.pixelsPerUnitMultiplier);
                border = Mathf.Max(border, Mathf.Max(img.sprite.border.x, img.sprite.border.z) / ppu);
            }
            Rect box = boxRect.rect;
            Rect inner = RectIn(boxRect, view);
            float insetLeft = Mathf.Max(0, inner.xMin - box.xMin), insetRight = Mathf.Max(0, box.xMax - inner.xMax);
            float barRoom = 0;
            if (bar is RectTransform barRect)
            {
                Rect b = RectIn(boxRect, barRect);
                if (b.xMin < inner.xMax && b.xMax > inner.xMin) barRoom = inner.xMax - b.xMin + 2;
            }
            int gameLeft = layout != null ? layout.padding.left : 0, gameRight = layout != null ? layout.padding.right : 0;
            t.PadLeft = Mathf.CeilToInt(Mathf.Max(gameLeft, border + RowGap - insetLeft));
            // Phase 13: the scrollbar is not in the padding any more; a row's texts keep off it while it shows (RowLine).
            t.PadRight = Mathf.CeilToInt(Mathf.Max(gameRight, border + RowGap - insetRight));
            t.Measured = "rows padded " + t.PadLeft + " px left, " + t.PadRight + " px right (outline " + border.ToString("0.#") + " px, viewport inset " +
                         insetLeft.ToString("0.#") + "/" + insetRight.ToString("0.#") + " px, the game's padding " + gameLeft + "/" + gameRight + ", gap " +
                         RowGap.ToString("0") + "); scrollbar over the viewport " + barRoom.ToString("0.#") + " px, the row texts keep off it while it shows";
        }

        internal static ListTemplate FindListTemplate()
        {
            TargetListSelector tgt = Tgt();
            Transform content = tgt != null ? Read(tgtContainer, tgt) : null;
            ScrollRect scroll = content != null ? content.GetComponentInParent<ScrollRect>(true) : null;
            if (scroll == null || scroll.content != content) return null;
            Transform box = scroll.transform;
            for (int up = 0; up < 3; up++)
            {
                Transform p = box.parent;
                if (p == null || p == tgt.transform || p.GetComponent<MFDScreen>() != null) break;
                if (tgt.screen != null && (p == tgt.screen.transform || (tgt.screen.displayPanel != null && p == tgt.screen.displayPanel.transform))) break;
                if (!OnlyDecor(p, box)) break;
                box = p;
            }
            var boxRect = (RectTransform)box;
            RectTransform view = scroll.viewport != null ? scroll.viewport : (RectTransform)scroll.transform;
            var layout = content.GetComponent<VerticalLayoutGroup>();
            var t = new ListTemplate
            {
                Box = box,
                Scroll = scroll,
                Content = (RectTransform)content,
                Extra = Mathf.Clamp(boxRect.rect.height - view.rect.height, 0, 40) + (layout != null ? layout.padding.top + layout.padding.bottom : 0),
                Spacing = layout != null ? layout.spacing : 0,
                Top = layout != null ? layout.padding.top : 0,
            };
            MeasureMargins(t, layout);
            return t;
        }

        /// <summary>Whether the other children of <paramref name="p"/> are decoration only (no text, button, list or layout).</summary>
        private static bool OnlyDecor(Transform p, Transform keep)
        {
            if (p.GetComponent<LayoutGroup>() != null) return false;
            for (int i = 0; i < p.childCount; i++)
            {
                Transform c = p.GetChild(i);
                if (c == keep) continue;
                if (c.GetComponentInChildren<TMP_Text>(true) != null || c.GetComponentInChildren<Text>(true) != null ||
                    c.GetComponentInChildren<Selectable>(true) != null || c.GetComponentInChildren<ScrollRect>(true) != null ||
                    c.GetComponentInChildren<LayoutGroup>(true) != null) return false;
            }
            return true;
        }

        /// <summary>
        /// A scrolling list like the TGT tab's (a copy of its box: outline, ScrollRect, scrollbar), rows go into
        /// <see cref="TabUi.ScrollList.Content"/>; else the mod's own (0.4.4/0.5.1) with the game's scrollbar.
        /// </summary>
        /// <param name="fill">The list box takes the rest of the screen (the TGT list's way, phase 10/11) and stays there when empty.</param>
        internal static TabUi.ScrollList List(Transform parent, string name, int visibleRows, float rowHeight, float fallbackSpacing, bool fill = false)
        {
            try
            {
                ListTemplate t = FindListTemplate();
                if (t != null)
                {
                    GameObject copy = Clone(t.Box.gameObject, parent, name);
                    ScrollRect scroll = Same<ScrollRect>(t.Box.gameObject, t.Scroll, copy);
                    RectTransform content = Same<RectTransform>(t.Box.gameObject, t.Content, copy);
                    if (scroll == null || content == null || scroll.content != content) throw new InvalidOperationException("the copy's ScrollRect lost its content");
                    // The TGT tab's rows of the moment came along.
                    for (int i = content.childCount - 1; i >= 0; i--) Object.DestroyImmediate(content.GetChild(i).gameObject);
                    content.anchorMin = new Vector2(0, 1);
                    content.anchorMax = new Vector2(1, 1);
                    content.pivot = new Vector2(0.5f, 1);
                    content.anchoredPosition = Vector2.zero;
                    var layout = content.GetComponent<VerticalLayoutGroup>();
                    if (layout == null)
                    {
                        if (content.GetComponent<LayoutGroup>() != null) throw new InvalidOperationException("the TGT list is not a vertical layout");
                        layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
                        layout.spacing = fallbackSpacing;
                    }
                    layout.childAlignment = TextAnchor.UpperLeft;
                    layout.childControlWidth = layout.childControlHeight = true;
                    layout.childForceExpandWidth = true;
                    layout.childForceExpandHeight = false;
                    // The rows' width is the viewport's inner width less the measured margin (Seb's clipping, 2026-12-21).
                    layout.padding = new RectOffset(t.PadLeft, t.PadRight, layout.padding.top, layout.padding.bottom);
                    content.offsetMin = new Vector2(0, content.offsetMin.y);
                    content.offsetMax = new Vector2(0, content.offsetMax.y);
                    ListMargins = t.Measured;
                    ContentSizeFitter fit = content.GetComponent<ContentSizeFitter>() ?? content.gameObject.AddComponent<ContentSizeFitter>();
                    fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
                    fit.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
                    scroll.horizontal = false;
                    scroll.vertical = true;
                    scroll.movementType = ScrollRect.MovementType.Clamped;
                    scroll.inertia = false;
                    scroll.scrollSensitivity = rowHeight + layout.spacing;
                    if (scroll.verticalScrollbar != null)
                    {
                        // Re-hooked to this list (the copy's stored listener was emptied with the others).
                        Scrollbar bar = scroll.verticalScrollbar;
                        scroll.verticalScrollbar = null;
                        scroll.verticalScrollbar = bar;
                    }
                    var rt = (RectTransform)copy.transform;
                    rt.anchorMin = new Vector2(0, 1);
                    rt.anchorMax = new Vector2(1, 1);
                    rt.pivot = new Vector2(0.5f, 1);
                    LayoutElement le = Size(copy, 0, 1);
                    Logged("lists", "copies of the TGT list box " + t.Box.name + " (outline and scrollbar), spacing " + layout.spacing.ToString("0") +
                                    ", frame " + t.Extra.ToString("0") + " px, " + t.Measured);
                    var list = new TabUi.ScrollList
                    {
                        Go = copy, Content = content, Scroll = scroll, Layout = le, VisibleRows = visibleRows, RowHeight = rowHeight,
                        Spacing = layout.spacing, Extra = t.Extra, Top = t.Top,
                    };
                    if (fill) list.SetFill(visibleRows);
                    return list;
                }
                Logged("lists", "the TGT list was not found, the mod's own scrolling lists");
            }
            catch (Exception e)
            {
                Logged("lists", "copying the TGT list failed (" + e.Message + "), the mod's own scrolling lists");
            }
            TabUi.ScrollList own = TabUi.ScrollingList(parent, name, visibleRows, rowHeight, fallbackSpacing);
            if (fill) own.SetFill(visibleRows);
            return own;
        }

        /// <summary>A grey note inside a list box (an empty list's text), above the rows and outside the layout.</summary>
        internal static TextMeshProUGUI ListNote(TabUi.ScrollList list, string text)
        {
            TextMeshProUGUI note = Ui.Text(list.Go.transform, "Note", 14, TextAlignmentOptions.TopLeft, outline: false);
            note.text = text;
            note.color = TabUi.OffColor;
            note.textWrappingMode = TextWrappingModes.Normal;
            note.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            RectTransform rt = note.rectTransform;
            rt.anchorMin = new Vector2(0, 1);
            rt.anchorMax = new Vector2(1, 1);
            rt.pivot = new Vector2(0.5f, 1);
            // Room for three lines: the hints of phase 27 name the player's keys.
            rt.offsetMin = new Vector2(12, -64);
            rt.offsetMax = new Vector2(-12, -10);
            return note;
        }

        // ---- rows ----

        /// <summary>A row of the panels' lists: a copy of the TGT tab's row, or the mod's bar row.</summary>
        internal sealed class LookRow
        {
            internal GameObject Go;
            internal Image Icon, Box, Check;
            /// <summary>The main label (phase 13: a copy of the row's name text, placed by <see cref="Line"/>).</summary>
            internal TMP_Text Name;
            /// <summary>The right group (sender, fixed columns) and the main label's place (phase 13).</summary>
            internal RowLine Line;
            internal bool Game;
            /// <summary>The template's own name and distance texts: empty, kept where the template's layout puts them.</summary>
            private TMP_Text nameSlot, rightSlot;
            private Image highlight, selection, frame;
            private bool outlined;
            private float height;

            internal static LookRow Make(GameObject go, Image icon, Image box, Image check, TMP_Text name, TMP_Text right, bool game, float height)
            {
                var r = new LookRow { Go = go, Icon = icon, Box = box, Check = check, nameSlot = name, rightSlot = right, Game = game, height = height };
                // The current row's tint, behind everything (the TGT list has no highlight of its own).
                var tint = new GameObject("Highlight", typeof(RectTransform));
                tint.transform.SetParent(go.transform, false);
                tint.transform.SetAsFirstSibling();
                tint.AddComponent<LayoutElement>().ignoreLayout = true;
                TabUi.Stretch((RectTransform)tint.transform, 0, 0);
                r.highlight = tint.AddComponent<Image>();
                r.highlight.raycastTarget = false;
                r.highlight.enabled = false;
                // The selected row (phase 8): the buttons' outline around it, else a brighter row.
                var mark = new GameObject("Selection", typeof(RectTransform));
                mark.transform.SetParent(go.transform, false);
                mark.transform.SetSiblingIndex(1);
                mark.AddComponent<LayoutElement>().ignoreLayout = true;
                TabUi.Stretch((RectTransform)mark.transform, 0, 0);
                r.selection = mark.AddComponent<Image>();
                r.selection.raycastTarget = false;
                Sprite outline = OutlineSprite();
                if (outline != null)
                {
                    r.selection.sprite = outline;
                    r.selection.type = Image.Type.Sliced;
                    r.outlined = true;
                }
                r.selection.enabled = false;
                r.Line = RowLine.Attach(go, name, right, r.highlight, r.selection);
                r.Line.SetIcon(icon, box);
                r.Name = r.Line.Main;
                return r;
            }

            /// <summary>A unit ping's thick frame around the row's icon (phase 11: orange enemy, blue friendly), or none.</summary>
            internal void SetIconFrame(Color? colour)
            {
                if (colour == null)
                {
                    if (frame != null && frame.enabled) frame.enabled = false;
                    return;
                }
                if (frame == null)
                {
                    frame = Ui.Image(Icon.transform, "Frame", Ui.Frame, Vector2.zero);
                    RectTransform rt = frame.rectTransform;
                    rt.anchorMin = Vector2.zero;
                    rt.anchorMax = Vector2.one;
                    rt.offsetMin = new Vector2(-3, -3);
                    rt.offsetMax = new Vector2(3, 3);
                }
                if (!frame.enabled) frame.enabled = true;
                frame.color = colour.Value;
            }

            /// <summary>The selected waypoint (phase 8): outlined in the theme green, or a brighter row; current and selected can both apply.</summary>
            internal void SetSelected(bool on)
            {
                if (selection.enabled != on) selection.enabled = on;
                if (!on) return;
                Color c = GameLook.On;
                selection.color = outlined ? c : new Color(c.r, c.g, c.b, 0.34f);
            }

            /// <summary>The selection box: checked (shown, gets my waypoints) or not. A row without a box ignores it.</summary>
            internal void SetBox(bool on)
            {
                if (Box == null) return;
                if (Check != null)
                {
                    if (Check.enabled != on) Check.enabled = on;
                    Box.color = on ? GameLook.On : GameLook.Off;
                }
                else if (Game) Box.color = on ? GameLook.On : new Color(GameLook.Off.r, GameLook.Off.g, GameLook.Off.b, 0.5f);
                else
                {
                    Box.sprite = on ? Ui.BoxChecked : Ui.Box;
                    Box.color = on ? GameLook.On : GameLook.Off;
                }
            }

            internal void ShowBox(bool show)
            {
                if (Box == null) return;
                bool holdsOthers = Box.gameObject == Go || nameSlot.transform.IsChildOf(Box.transform) || Icon.transform.IsChildOf(Box.transform) ||
                                   rightSlot.transform.IsChildOf(Box.transform);
                if (!holdsOthers)
                {
                    if (Box.gameObject.activeSelf != show) Box.gameObject.SetActive(show);
                    return;
                }
                Box.enabled = show;
                if (Check != null) Check.enabled = show;
            }

            /// <summary>The current waypoint: a faint green tint, the name bold.</summary>
            internal void SetCurrent(bool current)
            {
                if (highlight.enabled != current) highlight.enabled = current;
                if (current)
                {
                    Color c = GameLook.On;
                    highlight.color = new Color(c.r, c.g, c.b, 0.18f);
                }
                Name.fontStyle = current ? FontStyles.Bold : FontStyles.Normal;
            }

            /// <summary>
            /// A small button at the row's right end (remove, ask); the texts end before it while it shows, and it keeps off the
            /// scrollbar with them (RowLine).
            /// </summary>
            internal LookButton AddButton(string text, float width, Action onClick)
            {
                LookButton b = Button(Go.transform, text, Math.Max(14, height - 6), onClick);
                LayoutElement le = b.Go.GetComponent<LayoutElement>();
                if (le != null) le.ignoreLayout = true;
                var rt = (RectTransform)b.Go.transform;
                rt.anchorMin = rt.anchorMax = new Vector2(1, 0.5f);
                rt.pivot = new Vector2(1, 0.5f);
                rt.sizeDelta = new Vector2(width, Math.Max(14, height - 6));
                rt.anchoredPosition = new Vector2(-3, 0);
                Line.AddButton(rt, width);
                return b;
            }
        }

        private sealed class RowTemplate
        {
            internal GameObject Root;
            internal Image Icon, Box, Check, MissilesIcon;
            internal TMP_Text Name, Dist, Missiles, Laser;
            internal Selectable Select;
            internal float Height;
        }

        private static RowTemplate rowTemplate;
        private static string rowWay;

        private static RowTemplate FindRowTemplate()
        {
            if (rowTemplate != null && rowTemplate.Root != null) return rowTemplate;
            rowTemplate = null;
            TargetListSelector tgt = Tgt();
            GameObject prefab = tgt != null ? Read(tgtUnitPrefab, tgt) : null;
            TargetListSelector_UnitItem item = prefab != null ? prefab.GetComponent<TargetListSelector_UnitItem>() : null;
            if (item == null)
            {
                rowWay = "TargetListSelector.unitPrefab not found";
                return null;
            }
            var t = new RowTemplate
            {
                Root = prefab, Icon = Read(itemIcon, item), Name = Read(itemName, item), Dist = Read(itemDist, item), MissilesIcon = Read(itemMissilesIcon, item),
                Missiles = Read(itemMissiles, item), Laser = Read(itemLaser, item),
            };
            if (t.Icon == null || t.Name == null || t.Dist == null)
            {
                rowWay = "the TGT row lacks its icon, name or distance";
                return null;
            }
            var rt = (RectTransform)prefab.transform;
            LayoutElement le = prefab.GetComponent<LayoutElement>();
            float h = le != null && le.preferredHeight > 1 ? le.preferredHeight : rt.rect.height > 1 ? rt.rect.height : Math.Abs(rt.sizeDelta.y);
            t.Height = h >= 14 && h <= 60 ? h : 26;
            // The selection box: the Selectable whose stored listener calls ToggleSelect.
            Selectable select = null;
            foreach (Selectable s in prefab.GetComponentsInChildren<Selectable>(true))
            {
                UnityEngine.Events.UnityEventBase ev = s is Button b ? b.onClick : s is Toggle tg ? tg.onValueChanged : (UnityEngine.Events.UnityEventBase)null;
                if (ev == null) continue;
                for (int i = 0; i < ev.GetPersistentEventCount(); i++)
                    if (ev.GetPersistentMethodName(i) == nameof(TargetListSelector_UnitItem.ToggleSelect)) select = s;
                if (select != null) break;
            }
            t.Select = select;
            if (select is Toggle toggle)
            {
                t.Box = toggle.targetGraphic as Image;
                t.Check = toggle.graphic as Image;
                rowWay = "box = the ToggleSelect Toggle " + toggle.name + ", check = its graphic " + (t.Check != null ? t.Check.name : "(none)");
            }
            else if (select != null && select.gameObject != prefab)
            {
                t.Box = select.targetGraphic as Image ?? select.GetComponent<Image>();
                foreach (Image img in select.GetComponentsInChildren<Image>(true))
                    if (img != t.Box && img != t.Icon && img != t.MissilesIcon)
                    {
                        t.Check = img;
                        break;
                    }
                rowWay = "box = the ToggleSelect Button " + select.name + (t.Box != null && t.Box.sprite != null ? " (" + t.Box.sprite.name + ")" : "") +
                         ", check = " + (t.Check != null ? t.Check.name + (t.Check.sprite != null ? " (" + t.Check.sprite.name + ")" : "") : "none, the box's colour shows it");
            }
            else rowWay = select != null ? "ToggleSelect sits on the whole row, no box of its own" : "no Selectable calls ToggleSelect";
            rowTemplate = t;
            return t;
        }

        /// <summary>
        /// Phase 15: the sizes the TGT tab's rows show now (TargetListSelector's list: each row's unitName and unitDist
        /// after the game drew them, auto-size done); empty while no row is drawn.
        /// </summary>
        internal static void DrawnTgtRowSizes(out List<double> names, out List<double> dists)
        {
            names = new List<double>();
            dists = new List<double>();
            try
            {
                TargetListSelector tgt = Tgt();
                Transform list = tgt != null ? Read(tgtContainer, tgt) : null;
                if (list == null) return;
                foreach (TargetListSelector_UnitItem item in list.GetComponentsInChildren<TargetListSelector_UnitItem>(false))
                {
                    // The size as drawn: the number times the text's scale on its screen (RowTextSize.AtScale).
                    TMP_Text n = Read(itemName, item), d = Read(itemDist, item);
                    if (Drawn(n)) names.Add(n.fontSize * ScreenScale(n.transform));
                    if (Drawn(d)) dists.Add(d.fontSize * ScreenScale(d.transform));
                }
            }
            catch (Exception e)
            {
                Logged("drawn tgt rows", "reading the TGT rows failed (" + e.Message + ")");
            }
        }

        /// <summary>
        /// A transform's scale relative to its MFD screen (the screen's own world scale divided out, so the TGT screen on the
        /// right and ours on the left compare even if the two differ); its world scale without a screen; 0 when unknown.
        /// </summary>
        internal static float ScreenScale(Transform t)
        {
            if (t == null) return 0;
            float own = Mathf.Abs(t.lossyScale.y);
            MFDScreen screen = t.GetComponentInParent<MFDScreen>(true);
            float of = screen != null ? Mathf.Abs(screen.transform.lossyScale.y) : 1f;
            return of > 1e-6f ? own / of : own;
        }

        private static bool Drawn(TMP_Text t) =>
            t != null && t.isActiveAndEnabled && !string.IsNullOrEmpty(t.text) && t.textInfo != null && t.textInfo.characterCount > 0;

        /// <summary>The rows' height: the TGT row's, else <paramref name="fallback"/>.</summary>
        internal static float RowHeight(float fallback)
        {
            try
            {
                RowTemplate t = FindRowTemplate();
                return t != null ? t.Height : fallback;
            }
            catch
            {
                return fallback;
            }
        }

        /// <summary>
        /// A list row. <paramref name="withBox"/>: the row needs the selection box (waypoints, wingmen); when the TGT row's box
        /// cannot be told, such a row keeps the mod's look whole rather than mixing the two.
        /// </summary>
        internal static LookRow Row(Transform parent, string name, bool withBox, Action onClick, float fallbackHeight)
        {
            RowTemplate t = null;
            try { t = FindRowTemplate(); }
            catch (Exception e) { rowWay = "reading the TGT row failed (" + e.Message + ")"; }
            if (t != null && (!withBox || t.Box != null))
            {
                try
                {
                    GameObject copy = Clone(t.Root, parent, name);
                    Image icon = Same<Image>(t.Root, t.Icon, copy);
                    TMP_Text text = Same<TMP_Text>(t.Root, t.Name, copy);
                    TMP_Text right = Same<TMP_Text>(t.Root, t.Dist, copy);
                    if (icon == null || text == null || right == null) throw new InvalidOperationException("the copy lacks its icon or texts");
                    Image box = t.Box != null ? Same<Image>(t.Root, t.Box, copy) : null;
                    Image check = t.Check != null ? Same<Image>(t.Root, t.Check, copy) : null;
                    // A Toggle would fade its checkmark on every click by itself; the refresh alone shows the state.
                    if (t.Select is Toggle && Same<Toggle>(t.Root, t.Select, copy) is Toggle copied) copied.graphic = null;
                    Image missilesIcon = Same<Image>(t.Root, t.MissilesIcon, copy);
                    if (missilesIcon != null) missilesIcon.enabled = false;
                    TMP_Text missiles = Same<TMP_Text>(t.Root, t.Missiles, copy);
                    if (missiles != null) missiles.text = "";
                    TMP_Text laser = Same<TMP_Text>(t.Root, t.Laser, copy);
                    if (laser != null) laser.text = "";
                    Size(copy, t.Height, 1);
                    Clickable(copy, onClick);
                    RouteClicks(copy, onClick);
                    text.text = "";
                    right.text = "";
                    icon.sprite = null;
                    LookRow r = LookRow.Make(copy, icon, box, check, text, right, true, t.Height);
                    if (box != null && !withBox) r.ShowBox(false);
                    Logged("rows", "copies of the TGT row (" + t.Height.ToString("0") + " px; " + rowWay + ")");
                    return r;
                }
                catch (Exception e)
                {
                    Logged("rows", "copying the TGT row failed (" + e.Message + "), the mod's bar rows");
                }
            }
            else Logged(withBox ? "rows with a box" : "rows", (t == null ? rowWay : "the TGT row's box was not found (" + rowWay + ")") + ", the mod's bar rows");
            return OwnRow(parent, name, withBox, onClick, t != null ? t.Height : fallbackHeight);
        }

        private static LookRow OwnRow(Transform parent, string name, bool withBox, Action onClick, float height)
        {
            GameObject go = TabUi.Bar(parent, name, height);
            go.AddComponent<TabUi.ClickRow>().OnClick = onClick;
            Image box = null;
            float left = 6;
            if (withBox)
            {
                box = Ui.Image(go.transform, "Box", Ui.BoxChecked, Vector2.zero);
                box.preserveAspect = true;
                TabUi.Place(box.rectTransform, 0, 0, 4, 24);
                left = 28;
            }
            Image icon = Ui.Image(go.transform, "Icon", Ui.Ring, Vector2.zero);
            icon.preserveAspect = true;
            TabUi.Place(icon.rectTransform, 0, 0, left, left + 18);
            TextMeshProUGUI text = Ui.Text(go.transform, "Name", 14, TextAlignmentOptions.MidlineLeft, outline: false);
            text.overflowMode = TextOverflowModes.Ellipsis;
            TabUi.Place(text.rectTransform, 0, 0.5f, left + 24, 0);
            TextMeshProUGUI right = Ui.Text(go.transform, "Right", 14, TextAlignmentOptions.MidlineRight, outline: false);
            TabUi.Place(right.rectTransform, 0.5f, 1, 0, -6);
            return LookRow.Make(go, icon, box, null, text, right, false, height);
        }

        /// <summary>Makes <paramref name="image"/> (a row's box or icon) take its own clicks before the row.</summary>
        internal static void ClickOn(Image image, Action onClick)
        {
            if (image == null) return;
            image.raycastTarget = true;
            TabUi.ClickRow click = image.GetComponent<TabUi.ClickRow>() ?? image.gameObject.AddComponent<TabUi.ClickRow>();
            click.OnClick = onClick;
        }
    }
}
