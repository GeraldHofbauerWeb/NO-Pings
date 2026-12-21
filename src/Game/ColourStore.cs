using System;
using System.Collections.Generic;
using System.IO;
using BepInEx;
using NOPings.Core;
using NuclearOption.UIStyleSystem;
using UnityEngine;

namespace NOPings.Game
{
    // Phase 5 (Seb, 2026-12-20/21): the NO-Pings colours per theme group, in persistentDataPath/themes/<theme name>/
    // NOPINGS.json next to the game's COLOR.json, HUD.json, TAC.json and MENU.json (ColorTheme.SaveToJson, 0.35 IL: the
    // folder is the theme group's name, not its id). The game moves that folder on Rename and deletes it on Delete, so
    // the file follows by itself; New copies the active theme, switches to the copy and saves it at once, and the save
    // postfix writes the colours of the theme copied from into the new folder before anything reloads. Built-in themes
    // (vanilla, premade: Origin Scriptable_Object) cannot be saved in the game and get the defaults.
    // Under every theme the install-wide defaults apply first (BepInEx/config/NO-Pings-colours.json: the wingman colour
    // moved from Display.WingmanColour of 0.5-0.8).
    // One place hands the colours out (Core.PingColours.Current: the palette through PlayerColourBook, the wingman colour,
    // the outdated override, the frames, the commander markers) and repaints at once: Signature makes the map layer and
    // the cockpit overlay rebuild their markers, the map icons and HUD markers go through their repaint paths.
    internal static class ColourStore
    {
        private static ThemeGroup loadedFor;
        private static string loadedName;
        private static bool installLoaded;
        private static float nextHostile;
        private static int revision;
        private static readonly HashSet<string> logged = new HashSet<string>();

        /// <summary>Changes with every applied colour change and every player colour pick: markers rebuild on it.</summary>
        internal static int Signature => Wingmen.Colours.Revision * 7919 + revision;

        /// <summary>Set while the menu's Save or New runs: only then the save postfix writes a file.</summary>
        internal static bool WriteAllowed;

        internal static PingColourSet Current => PingColours.Current;

        private static void Logged(string key, string text)
        {
            if (logged.Add(key)) Plugin.Log.LogInfo("Colours: " + text);
        }

        internal static void Tick()
        {
            EnsureLoaded();
            if (Time.unscaledTime < nextHostile) return;
            nextHostile = Time.unscaledTime + 1f;
            UpdateHostile();
        }

        /// <summary>The active theme's Map Icon Hostile, for the derived outdated default.</summary>
        internal static void UpdateHostile()
        {
            try
            {
                ColorTheme t = ThemeManager.Active != null ? ThemeManager.Active.ColorTheme : null;
                if (t != null) Current.ThemeHostile = "#" + ColorUtility.ToHtmlStringRGB(t.MapIconHostile);
            }
            catch
            {
                // No theme yet.
            }
        }

        /// <summary>Loads the active theme group's colours when it changed (switch, rename, new copy).</summary>
        internal static void EnsureLoaded()
        {
            LoadInstallDefaults();
            ThemeGroup active;
            try { active = ThemeManager.Active; }
            catch { return; }
            if (active == null) return;
            if (active == loadedFor && active.name == loadedName) return;
            Load(active);
        }

        private static bool IsJson(ThemeGroup g) => g != null && g.Origin == ThemeGroup.ThemeOrigin.JSON;

        private static void Load(ThemeGroup active)
        {
            loadedFor = active;
            loadedName = active.name;
            UpdateHostile();
            Current.Clear();
            string where = "built-in theme, the defaults";
            try
            {
                if (IsJson(active))
                {
                    string path = PingColours.FilePath(Application.persistentDataPath, active.name);
                    if (File.Exists(path))
                    {
                        int n = Current.Load(File.ReadAllText(path), out List<string> skipped);
                        where = n + " colour(s) from NOPINGS.json" + (skipped.Count > 0 ? ", skipped " + string.Join(", ", skipped) : "");
                    }
                    else where = "no NOPINGS.json, the defaults";
                }
            }
            catch (Exception e)
            {
                Current.Clear();
                where = "reading NOPINGS.json failed (" + e.Message + "), the defaults";
            }
            Logged("load " + active.name + " " + where, "theme \"" + active.name + "\": " + where + ".");
            Apply();
        }

        /// <summary>The save postfix: the colours into the active theme's folder (a JSON theme, while the menu saves).</summary>
        internal static void Save()
        {
            if (!WriteAllowed) return;
            ThemeGroup active = ThemeManager.Active;
            if (active == null || !PingColours.Writes(IsJson(active))) return;
            try
            {
                string path = PingColours.FilePath(Application.persistentDataPath, active.name);
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(path, Current.ToJson());
                loadedFor = active;
                loadedName = active.name;
                Plugin.Log.LogInfo("Colours: saved " + Current.Stored.Count + " colour(s) to themes/" + active.name + "/" + PingColours.FileName + ".");
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("Colours: could not save NOPINGS.json for \"" + active.name + "\": " + e.Message);
            }
            Apply();
        }

        /// <summary>Hands a change to everything that draws: markers rebuild, map icons and HUD markers repaint.</summary>
        internal static void Apply()
        {
            revision++;
            try
            {
                WingmanUnits.ColourChanged();
                StaleColours.RepaintAll();
            }
            catch (Exception e)
            {
                Plugin.Debug("colours: repaint failed: " + e.Message);
            }
        }

        private static string InstallPath => Path.Combine(Paths.ConfigPath, PingColours.InstallFileName);

        private static void LoadInstallDefaults()
        {
            if (installLoaded) return;
            installLoaded = true;
            var defaults = new Dictionary<string, string>();
            try
            {
                if (File.Exists(InstallPath))
                    foreach (KeyValuePair<string, string> kv in PingColours.ParsePairs(File.ReadAllText(InstallPath)))
                        if (ColourSlots.Get(kv.Key) != null && PingColours.TryHex(kv.Value, out string hex)) defaults[kv.Key] = hex;
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("Colours: could not read " + PingColours.InstallFileName + ": " + e.Message);
            }
            Current.InstallDefaults = defaults;
        }

        /// <summary>
        /// 0.9.0: Display.WingmanColour goes; a colour set there becomes the install-wide wingman default (under every theme
        /// that does not set its own).
        /// </summary>
        internal static void MigrateWingman(string configValue)
        {
            LoadInstallDefaults();
            string hex = PingColours.MigrateWingman(configValue);
            if (hex == null || Current.InstallDefaults.ContainsKey(ColourSlots.Wingman)) return;
            Current.InstallDefaults[ColourSlots.Wingman] = hex;
            try
            {
                File.WriteAllText(InstallPath, PingColours.ToJson(Current.InstallDefaults));
                Plugin.Log.LogInfo("Colours: the wingman colour " + hex + " of Display.WingmanColour is the default under every theme now (" +
                                   PingColours.InstallFileName + ").");
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("Colours: could not write " + PingColours.InstallFileName + ": " + e.Message);
            }
            Apply();
        }

        internal static Color ToColor(string hex) =>
            PlayerColours.TryParse(hex, out (byte r, byte g, byte b) c) ? new Color32(c.r, c.g, c.b, 255) : Color.white;
    }
}
