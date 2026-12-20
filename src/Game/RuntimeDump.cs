using System;
using System.Collections;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using BepInEx;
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
    internal static class RuntimeDump
    {
        private static bool done;
        private const int MaxDepth = 7;
        private const int MaxChildren = 40;

        internal static void Tick(MonoBehaviour host)
        {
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
