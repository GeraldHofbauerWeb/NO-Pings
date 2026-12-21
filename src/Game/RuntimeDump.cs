using System;
using System.Collections;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using BepInEx;
using HarmonyLib;
using NuclearOption.UIStyleSystem;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NOPings.Game
{
    // Phase 0 (docs/plan.md): what can only be seen at run time. Once per game start, a second after the
    // map is first maximized, it writes BepInEx/NO-Pings-dump.txt and a screenshot NO-Pings-map.png:
    // - the maximized map's UI tree with screen rectangles (where "bottom right" is, spare room);
    // - the map's side panels (VirtualMFD): every tab and button with its screen rectangle;
    // - the faction colours and the theme's map icon colours (the hostile red the stale-contact fade starts from);
    // - Rewired's mouse bindings (which mouse buttons the game leaves free for the ping key).
    // Each part catches its own errors, so one broken part does not cost the others.
    // Phase 7: once per game start, two seconds after the side panels with the mod's tabs are first built (PanelDump, on
    // by default), BepInEx/NO-Pings-panels.txt: the game's TGT, MAP and HUD screens, the TGT row and button prefabs and the
    // PNG and WP panels, every object with its rectangle, layout settings, sprites, fonts, colours, theme appliers (and
    // their style labels), stored listeners and the game scripts' references. The child names and sizes the IL cannot
    // tell come from there.
    internal static class RuntimeDump
    {
        private static bool done;
        private static bool panelsPending, panelsDone;
        private const int MaxDepth = 7;
        private const int MaxChildren = 40;
        private const int PanelDepth = 16;
        private const int PanelChildren = 30;

        /// <summary>The mod's tabs were just installed: the panel dump follows on the next driver tick.</summary>
        internal static void PanelsBuilt()
        {
            if (!panelsDone && (PingsTab.Screen != null || WingTab.Screen != null || WaypointTab.Screen != null)) panelsPending = true;
        }

        internal static void Tick(MonoBehaviour host)
        {
            if (panelsPending && !panelsDone && Plugin.PanelDump.Value)
            {
                panelsPending = false;
                panelsDone = true;
                host.StartCoroutine(RunPanels());
            }
            if (done || !Plugin.RuntimeDump.Value || !DynamicMap.mapMaximized) return;
            done = true;
            host.StartCoroutine(Run());
        }

        private static IEnumerator Run()
        {
            yield return new WaitForSecondsRealtime(1f);
            var sb = new StringBuilder();
            sb.Append("NO-Pings runtime dump ").Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture))
              .Append(", screen ").Append(Screen.width).Append('x').Append(Screen.height).Append("\n\n");
            Part(sb, "Maximized map", MapTree);
            Part(sb, "Map side panels (VirtualMFD)", Panels);
            Part(sb, "Colours", Colours);
            Part(sb, "Mouse bindings (Rewired)", MouseBindings);
            string dir = Paths.BepInExRootPath;
            File.WriteAllText(Path.Combine(dir, "NO-Pings-dump.txt"), sb.ToString());
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, "NO-Pings-map.png"));
            Plugin.Log.LogInfo("Runtime dump written to BepInEx/NO-Pings-dump.txt and NO-Pings-map.png.");
        }

        private static IEnumerator RunPanels()
        {
            // Layout passes, the copies' Start (theme appliers) and a first refresh happen in between.
            yield return new WaitForSecondsRealtime(2f);
            var sb = new StringBuilder();
            sb.Append("NO-Pings panel dump ").Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture))
              .Append(", screen ").Append(Screen.width).Append('x').Append(Screen.height).Append(", NO-Pings ").Append(MyPluginInfo.PLUGIN_VERSION).Append("\n\n");
            Part(sb, "Theme", ThemeColours);
            TargetListSelector tgt = GameLook.Tgt();
            HUDOptions hud = GameLook.Hud();
            MapOptions map = GameLook.Map();
            Part(sb, "TGT screen (TargetListSelector.screen)", b => ScreenTree(b, tgt != null ? tgt.screen : null, tgt != null ? tgt.transform : null));
            Part(sb, "TGT row prefab (TargetListSelector.unitPrefab)", b => Prefab(b, tgt != null ? Traverse.Create(tgt).Field<GameObject>("unitPrefab").Value : null));
            Part(sb, "TGT button prefab (TargetListSelector.buttonPrefab)", b => Prefab(b, tgt != null ? Traverse.Create(tgt).Field<GameObject>("buttonPrefab").Value : null));
            Part(sb, "MAP screen (MapOptions.screen)", b => ScreenTree(b, map != null ? map.screen : null, map != null ? map.transform : null));
            Part(sb, "HUD screen (HUDOptions.screen)", b => ScreenTree(b, hud != null ? hud.screen : null, hud != null ? hud.transform : null));
            Part(sb, "HUD button prefab (HUDOptions.buttonPrefab)", b => Prefab(b, hud != null ? hud.buttonPrefab : null));
            Part(sb, "List margins (NO-Pings)", b => b.Append(GameLook.ListMargins).Append('\n'));
            Part(sb, "TGT layout copied to PNG, WP and WING (NO-Pings)", b => b.Append(TgtLayout.Text).Append('\n'));
            // Phase 13: the TGT title's size and ours, and the top boxes' heights.
            Part(sb, "Titles (NO-Pings)", b => b.Append(GameLook.TitleReport()));
            Part(sb, "Top boxes (NO-Pings)", b => b.Append(TgtLayout.BoxReport()));
            // Phase 15: per list the TGT row text's shown size and ours, the columns measured and drawn, the right inset.
            Part(sb, "Row texts (NO-Pings)", b =>
            {
                foreach (System.Collections.Generic.KeyValuePair<string, string> kv in RowLine.Reports) b.Append(kv.Key).Append(": ").Append(kv.Value).Append('\n');
            });
            Part(sb, "PNG panel (NO-Pings)", b => ScreenTree(b, PingsTab.Screen, null));
            Part(sb, "WING panel (NO-Pings)", b => ScreenTree(b, WingTab.Screen, null));
            Part(sb, "WP panel (NO-Pings)", b => ScreenTree(b, WaypointTab.Screen, null));
            string path = Path.Combine(Paths.BepInExRootPath, "NO-Pings-panels.txt");
            File.WriteAllText(path, sb.ToString());
            Plugin.Log.LogInfo("Panel dump written to BepInEx/NO-Pings-panels.txt (the game's TGT, MAP and HUD screens, the TGT prefabs, the list margins, " +
                               "the PNG, WING and WP panels).");
        }

        /// <summary>
        /// Phase 5: the first time the colour menu builds its rows in a game start (main menu or mission), its hierarchy,
        /// the scroll content the NO-PINGS section goes into, the colour section and the title and row prefabs, to
        /// BepInEx/NO-Pings-colours.txt.
        /// </summary>
        internal static void WriteColourMenu(AccessibilityMenu menu, Transform colourSection, Transform content, NuclearOption.UI.CategoryTitle title,
            NuclearOption.UI.ColorPicker row)
        {
            var sb = new StringBuilder();
            sb.Append("NO-Pings colour menu dump ").Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture))
              .Append(", screen ").Append(Screen.width).Append('x').Append(Screen.height).Append(", NO-Pings ").Append(MyPluginInfo.PLUGIN_VERSION).Append("\n\n");
            Part(sb, "Theme", ThemeColours);
            Part(sb, "Scroll content (the sections' common parent)", b =>
            {
                if (content == null) { b.Append("not found\n"); return; }
                b.Append(PathOf(content)).Append('\n');
                PanelTree(b, content, 0, 3);
            });
            Part(sb, "Colour section (colorThemeTransform)", b =>
            {
                if (colourSection == null) { b.Append("not found\n"); return; }
                PanelTree(b, colourSection, 0, 4);
            });
            Part(sb, "Category title prefab", b => Prefab(b, title != null ? title.gameObject : null));
            Part(sb, "Colour row prefab (colorPickerPrefab)", b => Prefab(b, row != null ? row.gameObject : null));
            Part(sb, "The whole menu (AccessibilityMenu)", b =>
            {
                if (menu == null) { b.Append("not found\n"); return; }
                b.Append(PathOf(menu.transform)).Append('\n');
                PanelTree(b, menu.transform, 0, 8);
            });
            Part(sb, "NO-Pings colours", b =>
            {
                foreach (Core.ColourSlot slot in Core.ColourSlots.All)
                    b.Append("  ").Append(slot.Id).Append(' ').Append(Core.PingColours.Current.Get(slot.Id))
                     .Append(Core.PingColours.Current.IsSet(slot.Id) ? " (set)" : " (default)").Append('\n');
            });
            File.WriteAllText(Path.Combine(Paths.BepInExRootPath, "NO-Pings-colours.txt"), sb.ToString());
            Plugin.Log.LogInfo("Colour menu dump written to BepInEx/NO-Pings-colours.txt.");
        }

        private static void ThemeColours(StringBuilder sb)
        {
            ThemeGroup group = ThemeManager.Active;
            if (group == null) { sb.Append("no active theme\n"); return; }
            sb.Append("theme group ").Append(group.name).Append('\n');
            ColorTheme c = group.ColorTheme;
            if (c == null) return;
            foreach (PropertyInfo p in c.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance).Where(p => p.PropertyType == typeof(Color)))
                sb.Append("  ").Append(p.Name).Append(' ').Append(Hex((Color)p.GetValue(c))).Append('\n');
        }

        private static void ScreenTree(StringBuilder sb, MFDScreen screen, Transform script)
        {
            if (screen == null) { sb.Append("not found\n"); return; }
            sb.Append(PathOf(screen.transform)).Append(" shortName=").Append(screen.shortName).Append(" active=").Append(screen.isActive)
              .Append(" displayPanel=").Append(screen.displayPanel != null ? screen.displayPanel.name : "-").Append('\n');
            if (script != null && !script.IsChildOf(screen.transform)) sb.Append("script object ").Append(PathOf(script)).Append(" (outside the screen)\n");
            PanelTree(sb, screen.transform, 0);
        }

        private static void Prefab(StringBuilder sb, GameObject prefab)
        {
            if (prefab == null) { sb.Append("not found\n"); return; }
            PanelTree(sb, prefab.transform, 0);
        }

        private static void PanelTree(StringBuilder sb, Transform t, int depth) => PanelTree(sb, t, depth, PanelDepth);

        private static void PanelTree(StringBuilder sb, Transform t, int depth, int maxDepth)
        {
            string pad = new string(' ', depth * 2);
            sb.Append(pad).Append(t.name);
            if (!t.gameObject.activeSelf) sb.Append(" (inactive)");
            if (t is RectTransform rt)
                sb.Append(Inv(" anchors({0:0.##},{1:0.##})-({2:0.##},{3:0.##}) pivot({4:0.##},{5:0.##}) rect {6:0.#}x{7:0.#} pos({8:0.#},{9:0.#}) sizeDelta({10:0.#},{11:0.#})",
                    rt.anchorMin.x, rt.anchorMin.y, rt.anchorMax.x, rt.anchorMax.y, rt.pivot.x, rt.pivot.y, rt.rect.width, rt.rect.height,
                    rt.anchoredPosition.x, rt.anchoredPosition.y, rt.sizeDelta.x, rt.sizeDelta.y));
            if (t.localScale != Vector3.one) sb.Append(Inv(" scale({0:0.###},{1:0.###})", t.localScale.x, t.localScale.y));
            sb.Append('\n');
            foreach (Component c in t.GetComponents<Component>())
            {
                if (c == null || c is Transform) continue;
                sb.Append(pad).Append("  - ").Append(Describe(c)).Append('\n');
            }
            if (depth >= maxDepth) { if (t.childCount > 0) sb.Append(pad).Append("  (").Append(t.childCount).Append(" children below max depth)\n"); return; }
            for (int i = 0; i < t.childCount && i < PanelChildren; i++) PanelTree(sb, t.GetChild(i), depth + 1, maxDepth);
            if (t.childCount > PanelChildren) sb.Append(pad).Append("  (").Append(t.childCount - PanelChildren).Append(" more)\n");
        }

        private static string Describe(Component c)
        {
            switch (c)
            {
                case Image img:
                    return Inv("Image sprite={0} type={1} colour={2} raycast={3} border=({4:0},{5:0},{6:0},{7:0}) ppuMultiplier={8:0.##} enabled={9}",
                        img.sprite != null ? img.sprite.name : "-", img.type, Hex(img.color), img.raycastTarget,
                        img.sprite != null ? img.sprite.border.x : 0, img.sprite != null ? img.sprite.border.y : 0,
                        img.sprite != null ? img.sprite.border.z : 0, img.sprite != null ? img.sprite.border.w : 0, img.pixelsPerUnitMultiplier, img.enabled);
                case RawImage raw:
                    return "RawImage texture=" + (raw.texture != null ? raw.texture.name : "-") + " colour=" + Hex(raw.color);
                case TMP_Text tmp:
                    return Inv("TMP \"{0}\" font={1} material={2} size={3:0.#} auto={4} ({5:0.#}-{6:0.#}) colour={7} align={8} style={9} wrap={10} raycast={11}",
                        Short(tmp.text), tmp.font != null ? tmp.font.name : "-", tmp.fontSharedMaterial != null ? tmp.fontSharedMaterial.name : "-",
                        tmp.fontSize, tmp.enableAutoSizing, tmp.fontSizeMin, tmp.fontSizeMax, Hex(tmp.color), tmp.alignment, tmp.fontStyle,
                        tmp.textWrappingMode, tmp.raycastTarget);
                case Text text:
                    return Inv("Text \"{0}\" font={1} size={2} colour={3}", Short(text.text), text.font != null ? text.font.name : "-", text.fontSize, Hex(text.color));
                case HorizontalOrVerticalLayoutGroup g:
                    return Inv("{0} spacing={1:0.#} padding(l{2} r{3} t{4} b{5}) align={6} control(w{7} h{8}) expand(w{9} h{10})", g.GetType().Name, g.spacing,
                        g.padding.left, g.padding.right, g.padding.top, g.padding.bottom, g.childAlignment, g.childControlWidth, g.childControlHeight,
                        g.childForceExpandWidth, g.childForceExpandHeight);
                case GridLayoutGroup grid:
                    return Inv("GridLayoutGroup cell({0:0.#}x{1:0.#}) spacing({2:0.#},{3:0.#}) constraint={4} {5}", grid.cellSize.x, grid.cellSize.y,
                        grid.spacing.x, grid.spacing.y, grid.constraint, grid.constraintCount);
                case LayoutElement le:
                    return Inv("LayoutElement min({0:0.#},{1:0.#}) preferred({2:0.#},{3:0.#}) flexible({4:0.#},{5:0.#}) ignore={6}", le.minWidth, le.minHeight,
                        le.preferredWidth, le.preferredHeight, le.flexibleWidth, le.flexibleHeight, le.ignoreLayout);
                case ContentSizeFitter f:
                    return "ContentSizeFitter h=" + f.horizontalFit + " v=" + f.verticalFit;
                case ScrollRect s:
                    return Inv("ScrollRect h={0} v={1} movement={2} inertia={3} sensitivity={4:0.#} vbar={5} visibility={6} spacing={7:0.#} content={8} viewport={9}",
                        s.horizontal, s.vertical, s.movementType, s.inertia, s.scrollSensitivity, s.verticalScrollbar != null ? s.verticalScrollbar.name : "-",
                        s.verticalScrollbarVisibility, s.verticalScrollbarSpacing, s.content != null ? s.content.name : "-", s.viewport != null ? s.viewport.name : "-");
                case Scrollbar bar:
                    return Inv("Scrollbar direction={0} size={1:0.##} value={2:0.##} handle={3}{4}", bar.direction, bar.size, bar.value,
                        bar.handleRect != null ? bar.handleRect.name : "-", Listeners(bar.onValueChanged));
                case Toggle tg:
                    return "Toggle isOn=" + tg.isOn + " graphic=" + (tg.graphic != null ? tg.graphic.name : "-") + SelectableInfo(tg) + Listeners(tg.onValueChanged);
                case Button b:
                    return "Button" + SelectableInfo(b) + Listeners(b.onClick);
                case Selectable sel:
                    return sel.GetType().Name + SelectableInfo(sel);
                case Shadow sh:
                    return Inv("{0} colour={1} distance({2:0.#},{3:0.#})", sh.GetType().Name, Hex(sh.effectColor), sh.effectDistance.x, sh.effectDistance.y);
                case CanvasGroup cg:
                    return Inv("CanvasGroup alpha={0:0.##} interactable={1} blocksRaycasts={2}", cg.alpha, cg.interactable, cg.blocksRaycasts);
                case Canvas canvas:
                    return "Canvas renderMode=" + canvas.renderMode + " sorting=" + canvas.sortingOrder + " override=" + canvas.overrideSorting;
                case StyleApplierBase applier:
                    StyleLabel label = Traverse.Create(applier).Field<StyleLabel>("styleLabel").Value;
                    return applier.GetType().Name + " context=" + applier.Context + " style=" + (label != null ? label.name + " \"" + label.displayLabel + "\"" : "-");
                case MonoBehaviour mb when mb.GetType().Assembly == typeof(MFDScreen).Assembly:
                    return mb.GetType().Name + References(mb);
                default:
                    return c.GetType().Name;
            }
        }

        private static string SelectableInfo(Selectable s) =>
            Inv(" interactable={0} transition={1} target={2} normal={3} highlighted={4} pressed={5} disabled={6}", s.interactable, s.transition,
                s.targetGraphic != null ? s.targetGraphic.name : "-", Hex(s.colors.normalColor), Hex(s.colors.highlightedColor), Hex(s.colors.pressedColor),
                Hex(s.colors.disabledColor));

        private static string Listeners(UnityEngine.Events.UnityEventBase e)
        {
            if (e == null || e.GetPersistentEventCount() == 0) return "";
            var sb = new StringBuilder(" listeners:");
            for (int i = 0; i < e.GetPersistentEventCount(); i++)
            {
                UnityEngine.Object target = e.GetPersistentTarget(i);
                sb.Append(' ').Append(target != null ? target.GetType().Name + "(" + target.name + ")" : "null").Append('.').Append(e.GetPersistentMethodName(i));
            }
            return sb.ToString();
        }

        /// <summary>A game script's serialized references and simple values (which child is its icon, label, button...).</summary>
        private static string References(MonoBehaviour mb)
        {
            var sb = new StringBuilder();
            for (Type type = mb.GetType(); type != null && type != typeof(MonoBehaviour); type = type.BaseType)
            {
                foreach (FieldInfo f in type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                {
                    if (f.IsNotSerialized && !f.IsPublic) continue;
                    object v;
                    try { v = f.GetValue(mb); }
                    catch { continue; }
                    if (v is UnityEngine.Object o) sb.Append(' ').Append(f.Name).Append('=').Append(o != null ? o.name : "null");
                    else if (v is Color col) sb.Append(' ').Append(f.Name).Append('=').Append(Hex(col));
                    else if (v is bool || v is float || v is int || v is string || (v != null && v.GetType().IsEnum))
                        sb.Append(' ').Append(f.Name).Append('=').Append(Convert.ToString(v, CultureInfo.InvariantCulture));
                    else if (v is IList list && list.Count > 0 && list[0] is UnityEngine.Object)
                        sb.Append(' ').Append(f.Name).Append("=[").Append(list.Count).Append(']');
                }
            }
            return sb.ToString();
        }

        private static string Inv(string format, params object[] args) => string.Format(CultureInfo.InvariantCulture, format, args);

        private static void Part(StringBuilder sb, string title, Action<StringBuilder> body)
        {
            sb.Append("== ").Append(title).Append('\n');
            try { body(sb); }
            catch (Exception e) { sb.Append("FAILED: ").Append(e).Append('\n'); }
            sb.Append('\n');
        }

        private static void MapTree(StringBuilder sb)
        {
            DynamicMap map = UnityEngine.Object.FindObjectOfType<DynamicMap>();
            if (map == null) { sb.Append("no DynamicMap\n"); return; }
            Canvas canvas = map.maximizedMapCanvas;
            sb.Append("canvas ").Append(canvas != null ? PathOf(canvas.transform) + " renderMode " + canvas.renderMode : "null").Append('\n');
            if (canvas != null) Tree(canvas.transform, 0, map.iconLayer, sb);
        }

        private static void Tree(Transform t, int depth, GameObject skip, StringBuilder sb)
        {
            sb.Append(' ', depth * 2).Append(t.name);
            if (!t.gameObject.activeInHierarchy) sb.Append(" (inactive)");
            if (t is RectTransform rt) sb.Append(' ').Append(ScreenRect(rt));
            foreach (Component c in t.GetComponents<Component>())
            {
                if (c == null || c is Transform) continue;
                sb.Append(" [").Append(c.GetType().Name);
                if (c is TMP_Text tmp) sb.Append(" \"").Append(Short(tmp.text)).Append('"');
                else if (c is Text text) sb.Append(" \"").Append(Short(text.text)).Append('"');
                else if (c is Image img && img.sprite != null) sb.Append(' ').Append(img.sprite.name);
                else if (c is MFDScreen screen) sb.Append(" shortName=").Append(screen.shortName);
                sb.Append(']');
            }
            sb.Append('\n');
            if (skip != null && t.gameObject == skip) { sb.Append(' ', depth * 2 + 2).Append("(map icons: ").Append(t.childCount).Append(" children, skipped)\n"); return; }
            if (depth >= MaxDepth) { if (t.childCount > 0) sb.Append(' ', depth * 2 + 2).Append("(").Append(t.childCount).Append(" children below max depth)\n"); return; }
            for (int i = 0; i < t.childCount && i < MaxChildren; i++) Tree(t.GetChild(i), depth + 1, skip, sb);
            if (t.childCount > MaxChildren) sb.Append(' ', depth * 2 + 2).Append("(").Append(t.childCount - MaxChildren).Append(" more)\n");
        }

        private static void Panels(StringBuilder sb)
        {
            foreach (VirtualMFD mfd in Resources.FindObjectsOfTypeAll<VirtualMFD>().Where(m => m.gameObject.scene.IsValid()))
            {
                sb.Append(PathOf(mfd.transform)).Append(mfd.gameObject.activeInHierarchy ? "" : " (inactive)").Append('\n');
                foreach (string side in new[] { "left", "right" })
                {
                    var screens = Field<System.Collections.IList>(mfd, side + "Screens");
                    var buttons = Field<System.Collections.IList>(mfd, side + "Buttons");
                    int n = Math.Max(screens?.Count ?? 0, buttons?.Count ?? 0);
                    for (int i = 0; i < n; i++)
                    {
                        var screen = screens != null && i < screens.Count ? screens[i] as MFDScreen : null;
                        var button = buttons != null && i < buttons.Count ? buttons[i] as Button : null;
                        sb.Append("  ").Append(side).Append('[').Append(i).Append("] screen ")
                          .Append(screen != null ? screen.shortName + " (" + screen.name + ")" : "-")
                          .Append(", button ").Append(button != null
                              ? button.name + " " + ScreenRect((RectTransform)button.transform) + (button.gameObject.activeInHierarchy ? "" : " inactive") + (button.interactable ? "" : " not interactable")
                              : "-").Append('\n');
                    }
                }
            }
        }

        private static void Colours(StringBuilder sb)
        {
            foreach (Faction f in Resources.FindObjectsOfTypeAll<Faction>())
                sb.Append("faction ").Append(f.factionName).Append(" color ").Append(Hex(f.color)).Append(" selected ").Append(Hex(f.selectedColor)).Append('\n');
            Type theme = AccessType("NuclearOption.UIStyleSystem.ColorTheme");
            if (theme == null || !typeof(UnityEngine.Object).IsAssignableFrom(theme)) { sb.Append("ColorTheme not found as a Unity object\n"); return; }
            foreach (UnityEngine.Object o in Resources.FindObjectsOfTypeAll(theme))
            {
                sb.Append("theme ").Append(o.name).Append(':');
                foreach (PropertyInfo p in theme.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                             .Where(p => p.PropertyType == typeof(Color) && p.Name.StartsWith("MapIcon")))
                    sb.Append(' ').Append(p.Name).Append('=').Append(Hex((Color)p.GetValue(o)));
                sb.Append('\n');
            }
        }

        private static void MouseBindings(StringBuilder sb)
        {
            if (!Rewired.ReInput.isReady) { sb.Append("Rewired not ready\n"); return; }
            foreach (Rewired.Player player in Rewired.ReInput.players.AllPlayers)
            {
                foreach (Rewired.ControllerMap map in player.controllers.maps.GetAllMaps(Rewired.ControllerType.Mouse))
                {
                    foreach (Rewired.ActionElementMap a in map.AllMaps)
                        sb.Append("player ").Append(player.name).Append(" map ").Append(map.categoryId).Append('/').Append(map.layoutId)
                          .Append(map.enabled ? "" : " (map off)").Append(": ").Append(a.elementIdentifierName).Append(" -> ")
                          .Append(a.actionDescriptiveName).Append(a.enabled ? "" : " (off)").Append('\n');
                }
            }
        }

        private static string ScreenRect(RectTransform rt)
        {
            var c = new Vector3[4];
            rt.GetWorldCorners(c);
            Canvas canvas = rt.GetComponentInParent<Canvas>();
            Camera cam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            Vector2 a = RectTransformUtility.WorldToScreenPoint(cam, c[0]), b = RectTransformUtility.WorldToScreenPoint(cam, c[2]);
            return string.Format(CultureInfo.InvariantCulture, "screen({0:0},{1:0} {2:0}x{3:0})", a.x, a.y, b.x - a.x, b.y - a.y);
        }

        private static T Field<T>(object o, string name) where T : class =>
            o.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)?.GetValue(o) as T;

        private static Type AccessType(string name) =>
            AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(name, false)).FirstOrDefault(t => t != null);

        private static string PathOf(Transform t)
        {
            string path = t.name;
            for (Transform p = t.parent; p != null; p = p.parent) path = p.name + "/" + path;
            return path;
        }

        private static string Hex(Color c) => "#" + ColorUtility.ToHtmlStringRGBA(c);

        private static string Short(string s)
        {
            s = (s ?? "").Replace('\n', ' ');
            return s.Length > 40 ? s.Substring(0, 40) + "…" : s;
        }
    }
}
