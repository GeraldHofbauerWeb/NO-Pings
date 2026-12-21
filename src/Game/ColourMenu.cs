using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using NOPings.Core;
using NuclearOption.UI;
using NuclearOption.UIStyleSystem;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace NOPings.Game
{
    // Phase 5 (Seb, 2026-12-20/21): the NO-Pings colours as their own section at the very bottom of the game's colour
    // settings (Settings > Accessibility; the menu is there in the main menu and in a mission). AccessibilityMenu
    // (0.35 IL): four sections (colorThemeTransform, hudThemeTransform, tacScreenThemeTransform, menuThemeTransform),
    // rows made from colorPickerPrefab by UpdateOrAddColorPickers, each filled with ColorPicker.SetValues(name, colour,
    // tooltip) and hooked to OnColorPickerChanged (the theme is edited, Save lights up) and the two hover methods (the
    // tooltip box). LoadColorPickers runs on opening, on every theme switch, after a delete and on the basic/advanced
    // switch, which hides the HUD, TAC and MENU sections in basic mode.
    // A postfix there adds, as the last children of the sections' common parent (the scroll content), a copy of the
    // game's category title ("NO-PINGS") and a section like colorThemeTransform with one game row per slot, or refreshes
    // them. The rows are the game's own, so the sliders, number fields, gradients, hex field and tooltip work as the
    // game's; the section shows in both modes (the switch hides only the game's three). Save (OnThemeGroupSave) reads
    // the rows into the colours; the game's own save (ThemeManager.SaveActiveThemeGroup) then writes NOPINGS.json too.
    // Whatever is not found or fails: no section, the colours still load from the files (logged once, "Colours: ...").
    internal static class ColourMenu
    {
        private sealed class Section
        {
            public GameObject Title, Box;
            public readonly List<(string id, ColorPicker picker)> Rows = new List<(string, ColorPicker)>();
        }

        private static readonly Dictionary<AccessibilityMenu, Section> sections = new Dictionary<AccessibilityMenu, Section>();
        private static readonly HashSet<string> logged = new HashSet<string>();
        private static bool dumped;

        private static AccessTools.FieldRef<AccessibilityMenu, F> Ref<F>(string name) where F : class
        {
            try { return AccessTools.FieldRefAccess<AccessibilityMenu, F>(name); }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("Colours: AccessibilityMenu." + name + " not found (" + e.Message + ").");
                return null;
            }
        }

        private static readonly AccessTools.FieldRef<AccessibilityMenu, Transform> colorTheme = Ref<Transform>("colorThemeTransform");
        private static readonly AccessTools.FieldRef<AccessibilityMenu, Transform> hudTheme = Ref<Transform>("hudThemeTransform");
        private static readonly AccessTools.FieldRef<AccessibilityMenu, Transform> tacTheme = Ref<Transform>("tacScreenThemeTransform");
        private static readonly AccessTools.FieldRef<AccessibilityMenu, Transform> menuTheme = Ref<Transform>("menuThemeTransform");
        private static readonly AccessTools.FieldRef<AccessibilityMenu, CategoryTitle> titlePrefab = Ref<CategoryTitle>("categoryTitlePrefab");
        private static readonly AccessTools.FieldRef<AccessibilityMenu, ColorPicker> pickerPrefab = Ref<ColorPicker>("colorPickerPrefab");
        private static readonly MethodInfo onChanged = AccessTools.Method(typeof(AccessibilityMenu), "OnColorPickerChanged");
        private static readonly MethodInfo onHoverIn = AccessTools.Method(typeof(AccessibilityMenu), "OnColorNameHoverIn");
        private static readonly MethodInfo onHoverOut = AccessTools.Method(typeof(AccessibilityMenu), "OnColorNameHoveredOut");

        private static T Read<T>(AccessTools.FieldRef<AccessibilityMenu, T> field, AccessibilityMenu menu) where T : class =>
            field != null && menu != null ? field(menu) : null;

        private static void Logged(string key, string text)
        {
            if (logged.Add(key)) Plugin.Log.LogInfo("Colours: " + text);
        }

        [HarmonyPatch(typeof(AccessibilityMenu), "LoadColorPickers")]
        internal static class LoadPatch
        {
            private static void Postfix(AccessibilityMenu __instance)
            {
                try
                {
                    ColourStore.EnsureLoaded();
                    ColourStore.UpdateHostile();
                    Show(__instance);
                }
                catch (Exception e)
                {
                    Logged("section failed", "the NO-PINGS section could not be built (" + e.Message + "); the colours still load from the themes.");
                    Drop(__instance);
                }
                if (!dumped && Plugin.PanelDump.Value)
                {
                    dumped = true;
                    Guard.Run("colour dump", () => RuntimeDump.WriteColourMenu(__instance, Read(colorTheme, __instance), CommonParent(__instance),
                        Read(titlePrefab, __instance), Read(pickerPrefab, __instance)));
                }
            }
        }

        [HarmonyPatch(typeof(AccessibilityMenu), "OnThemeGroupSave")]
        internal static class SavePatch
        {
            /// <summary>The rows into the colours before the game saves; its SaveActiveThemeGroup then writes our file.</summary>
            private static void Prefix(AccessibilityMenu __instance)
            {
                ColourStore.WriteAllowed = true;
                try
                {
                    if (sections.TryGetValue(__instance, out Section s) && s.Box != null)
                        foreach ((string id, ColorPicker picker) in s.Rows)
                            if (picker != null) ColourStore.Current.Set(id, "#" + ColorUtility.ToHtmlStringRGB(picker.Color));
                }
                catch (Exception e)
                {
                    Plugin.Log.LogWarning("Colours: reading the NO-PINGS rows failed: " + e.Message);
                }
            }

            private static void Postfix() => ColourStore.WriteAllowed = false;
        }

        [HarmonyPatch(typeof(AccessibilityMenu), "OnThemeGroupNew")]
        internal static class NewPatch
        {
            // New copies the active theme, switches to the copy and saves it: the colours of the theme copied from go along.
            private static void Prefix() => ColourStore.WriteAllowed = true;

            private static void Postfix() => ColourStore.WriteAllowed = false;
        }

        [HarmonyPatch(typeof(ThemeManager), "SaveActiveThemeGroup")]
        internal static class ThemeSavePatch
        {
            private static void Postfix() => ColourStore.Save();
        }

        /// <summary>The scroll content: the common parent of the four sections.</summary>
        private static Transform CommonParent(AccessibilityMenu menu)
        {
            var parts = new[] { Read(colorTheme, menu), Read(hudTheme, menu), Read(tacTheme, menu), Read(menuTheme, menu) }.Where(t => t != null).ToList();
            if (parts.Count == 0) return null;
            Transform common = parts[0].parent;
            while (common != null && !parts.All(t => t.IsChildOf(common))) common = common.parent;
            return common;
        }

        private static void Drop(AccessibilityMenu menu)
        {
            if (!sections.TryGetValue(menu, out Section s)) return;
            if (s.Title != null) Object.Destroy(s.Title);
            if (s.Box != null) Object.Destroy(s.Box);
            sections.Remove(menu);
        }

        private static void Show(AccessibilityMenu menu)
        {
            foreach (AccessibilityMenu gone in sections.Keys.Where(m => m == null).ToList()) sections.Remove(gone);
            Transform model = Read(colorTheme, menu);
            ColorPicker prefab = Read(pickerPrefab, menu);
            Transform content = CommonParent(menu);
            if (model == null || prefab == null || content == null || onChanged == null)
            {
                Logged("no section", "the colour menu's sections or row prefab were not found; no NO-PINGS section (the colours still load from the themes).");
                return;
            }
            if (!sections.TryGetValue(menu, out Section s) || s.Box == null) s = Build(menu, model, prefab, content);
            Fill(s);
            // Last in the menu, below MENU, whatever the game appended since.
            if (s.Title != null) s.Title.transform.SetAsLastSibling();
            s.Box.transform.SetAsLastSibling();
            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)s.Box.transform);
            if (content is RectTransform rt) LayoutRebuilder.ForceRebuildLayoutImmediate(rt);
        }

        private static Section Build(AccessibilityMenu menu, Transform model, ColorPicker prefab, Transform content)
        {
            var s = new Section();
            CategoryTitle title = Read(titlePrefab, menu);
            if (title != null)
            {
                CategoryTitle t = Object.Instantiate(title, content);
                t.name = "NO-Pings title";
                t.Text = "NO-PINGS";
                s.Title = t.gameObject;
            }
            else Logged("no title", "the category title prefab was not found; the NO-PINGS rows come without a title.");
            // A section like the game's colour section: its container (layout, size), without the game's rows.
            s.Box = GameLook.Clone(model.gameObject, content, "NO-Pings colours");
            for (int i = s.Box.transform.childCount - 1; i >= 0; i--) Object.DestroyImmediate(s.Box.transform.GetChild(i).gameObject);
            if (!s.Box.activeSelf) s.Box.SetActive(true);
            var changed = (Action<Color>)Delegate.CreateDelegate(typeof(Action<Color>), menu, onChanged);
            Action<string> hoverIn = onHoverIn != null ? (Action<string>)Delegate.CreateDelegate(typeof(Action<string>), menu, onHoverIn) : null;
            Action<string> hoverOut = onHoverOut != null ? (Action<string>)Delegate.CreateDelegate(typeof(Action<string>), menu, onHoverOut) : null;
            foreach (ColourSlot slot in ColourSlots.All)
            {
                // The game's own row, made as UpdateOrAddColorPickers makes its rows.
                ColorPicker picker = Object.Instantiate(prefab, s.Box.transform);
                picker.name = "NO-Pings " + slot.Id;
                picker.OnColorChanged += changed;
                if (hoverIn != null) picker.OnColorNameHoverIn += hoverIn;
                if (hoverOut != null) picker.OnColorNameHoverOut += hoverOut;
                s.Rows.Add((slot.Id, picker));
            }
            sections[menu] = s;
            Logged("section", "the NO-PINGS section is in the colour menu (" + s.Rows.Count + " rows from colorPickerPrefab, a copy of " + model.name +
                              (s.Title != null ? ", the category title" : "") + ", under " + content.name + ").");
            return s;
        }

        /// <summary>The rows from the active theme's colours (a derived default shows its derived value).</summary>
        private static void Fill(Section s)
        {
            foreach ((string id, ColorPicker picker) in s.Rows)
            {
                ColourSlot slot = ColourSlots.Get(id);
                if (picker == null || slot == null) continue;
                picker.SetValues(slot.Name, ColourStore.ToColor(ColourStore.Current.Get(id)), slot.Tooltip);
            }
        }
    }
}
