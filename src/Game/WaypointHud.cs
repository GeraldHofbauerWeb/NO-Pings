using System;
using System.Collections.Generic;
using HarmonyLib;
using NOPings.Core;
using NuclearOption.PhysicalHUD;
using TMPro;
using UnityEngine;
using Ping = NOPings.Core.Ping;

namespace NOPings.Game
{
    // The current waypoint on the HUD, through the game's own objective markers (Gerry 2026-12-20: reuse the vanilla
    // waypoint system). Both HUD modes build their marker list in GetAllPositions (ObjectiveOverlayManager for the
    // classic HUD, PhysicalObjectiveOverlay for the physical one, 0.35 IL): the mission's active objectives as
    // MissionPosition.PositionResult, one marker each, with the game's off-screen pointer. A postfix appends one result
    // per route: its current waypoint (MissionPosition.ResultForPosition, no objective). The game draws a result without an objective as "Waypoint 2.1nm"; the text postfixes
    // rename the mod's to "WP1 - 2.1nm" ("WP2 Seb - 2.1nm" for a wingman's) with the game's own distance reading.
    // Only the HUD's local lists change: the mission's objectives, their order and the server stay as they are.
    // When the game's overlay does not run (no mission runner, HUD off), CockpitOverlay draws these itself.
    internal static class WaypointHud
    {
        private static readonly AccessTools.FieldRef<ObjectiveOverlayManager, Aircraft> legacyAircraft =
            AccessTools.FieldRefAccess<ObjectiveOverlayManager, Aircraft>("aircraft");
        private static readonly AccessTools.FieldRef<ObjectiveOverlay, TextMeshProUGUI> legacyText =
            AccessTools.FieldRefAccess<ObjectiveOverlay, TextMeshProUGUI>("objectiveInfo");
        private static readonly AccessTools.FieldRef<PhysicalObjectiveOverlayItem, TextMeshPro> physicalText =
            AccessTools.FieldRefAccess<PhysicalObjectiveOverlayItem, TextMeshPro>("objectiveInfo");
        private static readonly AccessTools.FieldRef<PhysicalObjectiveOverlayItem, MeshRenderer>[] physicalMeshes =
        {
            AccessTools.FieldRefAccess<PhysicalObjectiveOverlayItem, MeshRenderer>("objectiveDot"),
            AccessTools.FieldRefAccess<PhysicalObjectiveOverlayItem, MeshRenderer>("objectivePointer"),
            AccessTools.FieldRefAccess<PhysicalObjectiveOverlayItem, MeshRenderer>("sizeIndicator"),
        };
        private static readonly AccessTools.FieldRef<PhysicalObjectiveOverlayItem, float> physicalBucket =
            AccessTools.FieldRefAccess<PhysicalObjectiveOverlayItem, float>("lastDistanceBucket");

        private static int targetsFrame = -1;
        private static readonly List<Ping> targets = new List<Ping>();
        /// <summary>The positions appended this frame, to know the mod's results among the game's.</summary>
        private static readonly List<(GlobalPosition at, Ping ping)> appended = new List<(GlobalPosition, Ping)>();
        private static int appendedFrame = -1;
        private static float lastVanilla = -10f;
        private static readonly HashSet<PhysicalObjectiveOverlayItem> ownedItems = new HashSet<PhysicalObjectiveOverlayItem>();
        private static readonly Dictionary<(ulong, uint), (int bucket, string text)> labels = new Dictionary<(ulong, uint), (int, string)>();
        /// <summary>The game's own colour of a marker the mod tinted, to give back when it shows an objective again.</summary>
        private static readonly Dictionary<ObjectiveOverlay, Color> legacyColours = new Dictionary<ObjectiveOverlay, Color>();
        private static readonly Dictionary<PhysicalObjectiveOverlayItem, Color> physicalColours = new Dictionary<PhysicalObjectiveOverlayItem, Color>();
        /// <summary>The meshes in a player's colour: the colour painted and the game's own one, to give back.</summary>
        private static readonly Dictionary<MeshRenderer, (Color painted, Color original)> paintedMeshes = new Dictionary<MeshRenderer, (Color, Color)>();
        private static readonly int glowColorId = Shader.PropertyToID("_GlowColor");
        private static bool warned;

        /// <summary>Whether the game's objective overlay took the waypoints in the last moment.</summary>
        internal static bool VanillaActive => Time.unscaledTime - lastVanilla < 1f;

        /// <summary>What the HUD shows: the one active waypoint, phase 26 (the wingmen's follow markers are retired in 0.7.0).</summary>
        internal static List<Ping> Targets()
        {
            if (targetsFrame == Time.frameCount) return targets;
            targetsFrame = Time.frameCount;
            targets.Clear();
            if (!GameContext.InMatch) return targets;
            Ping active = Waypoints.Active(Waypoints.Listed());
            if (active != null) targets.Add(active);
            return targets;
        }

        private static void Append(List<MissionPosition.PositionResult> results, Unit from)
        {
            if (results == null || from == null) return;
            try
            {
                if (appendedFrame != Time.frameCount)
                {
                    appendedFrame = Time.frameCount;
                    appended.Clear();
                }
                lastVanilla = Time.unscaledTime;
                GlobalPosition origin = from.GlobalPosition();
                foreach (Ping p in Targets())
                {
                    GlobalPosition at = PingPositions.World(p);
                    results.Add(MissionPosition.ResultForPosition(at, origin, null));
                    appended.Add((at, p));
                }
            }
            catch (Exception e)
            {
                if (warned) return;
                warned = true;
                Plugin.Log.LogWarning("Waypoints on the HUD: could not add them to the game's objective markers: " + e.Message);
            }
        }

        private static Ping Match(MissionPosition.PositionResult result)
        {
            if (result.Objective != null || appendedFrame != Time.frameCount) return null;
            foreach ((GlobalPosition at, Ping ping) in appended)
                if (at.x == result.Position.x && at.y == result.Position.y && at.z == result.Position.z) return ping;
            return null;
        }

        /// <summary>"WP1 - 2.1nm", rebuilt when the shown distance changes (100 m steps, as the game does).</summary>
        private static string Label(Ping p, float distance)
        {
            int bucket = (int)(distance / 100);
            var key = (p.Sender, p.Id);
            if (labels.TryGetValue(key, out (int bucket, string text) cached) && cached.bucket == bucket) return cached.text;
            if (labels.Count > 64) labels.Clear();
            string text = Waypoints.Title(p) + " - " + TabUi.DistanceText(distance);
            labels[key] = (bucket, text);
            return text;
        }

        internal static void ClearLabels() => labels.Clear();

        private static void Warn(Exception e)
        {
            if (warned) return;
            warned = true;
            Plugin.Log.LogWarning("Waypoints on the HUD: " + e.Message);
        }

        [HarmonyPatch(typeof(ObjectiveOverlayManager), "GetAllPositions")]
        internal static class LegacyPositions
        {
            private static void Postfix(ObjectiveOverlayManager __instance, List<MissionPosition.PositionResult> __result) =>
                Append(__result, legacyAircraft(__instance));
        }

        [HarmonyPatch(typeof(PhysicalObjectiveOverlay), "GetAllPositions")]
        internal static class PhysicalPositions
        {
            private static void Postfix(Aircraft aircraft, List<MissionPosition.PositionResult> __result) => Append(__result, aircraft);
        }

        [HarmonyPatch(typeof(ObjectiveOverlay), nameof(ObjectiveOverlay.UpdateOverlay))]
        internal static class LegacyText
        {
            private static void Postfix(ObjectiveOverlay __instance, MissionPosition.PositionResult result)
            {
                try
                {
                    Ping p = Match(result);
                    TextMeshProUGUI text = legacyText(__instance);
                    if (p == null)
                    {
                        // Showing an objective again: the game's colour back.
                        if (legacyColours.TryGetValue(__instance, out Color original))
                        {
                            legacyColours.Remove(__instance);
                            __instance.SetColor(original);
                        }
                        return;
                    }
                    if (text == null) return;
                    text.text = Label(p, result.Distance);
                    // The player's colour (0.3.6), through the game's own ObjectiveOverlay.SetColor.
                    if (!legacyColours.ContainsKey(__instance)) legacyColours[__instance] = text.color;
                    Color c = Wingmen.ColourOf(p.Sender);
                    if (text.color != c) __instance.SetColor(c);
                }
                catch (Exception e)
                {
                    Warn(e);
                }
            }
        }

        // The physical HUD's circle, off-screen arrow and size indicator are meshes with a colour each in their property block
        // (0.18.1, Seb: they stayed green). The game sets it at start and on a theme change only, and the size indicator's
        // alpha every frame, so the alpha stays the game's. The circle's material also has a glow colour of its own.
        [HarmonyPatch(typeof(PhysicalObjectiveOverlayItem), nameof(PhysicalObjectiveOverlayItem.UpdateOverlay))]
        internal static class PhysicalMeshes
        {
            private static void Postfix(PhysicalObjectiveOverlayItem __instance, MissionPosition.PositionResult result)
            {
                try
                {
                    Ping p = Match(result);
                    if (p == null && paintedMeshes.Count == 0) return;
                    foreach (AccessTools.FieldRef<PhysicalObjectiveOverlayItem, MeshRenderer> mesh in physicalMeshes)
                    {
                        MeshRenderer r = mesh(__instance);
                        if (r == null) continue;
                        if (p != null) Paint(r, Wingmen.ColourOf(p.Sender));
                        else Unpaint(r);
                    }
                }
                catch (Exception e)
                {
                    Warn(e);
                }
            }

            private static void Paint(MeshRenderer r, Color c)
            {
                Color now = HUDMeshRendererHelper.GetColor(r);
                bool ours = paintedMeshes.TryGetValue(r, out (Color painted, Color original) was);
                if (ours && SameRgb(now, c)) return;
                // Not what the mod painted last: the game's colour, at first or after a theme change.
                Color original = ours && SameRgb(now, was.painted) ? was.original : now;
                paintedMeshes[r] = (c, original);
                HUDMeshRendererHelper.SetColor(r, new Color(c.r, c.g, c.b, now.a));
                if (HasGlow(r, out Color glow)) HUDMeshRendererHelper.SetColor(r, glowColorId, new Color(c.r, c.g, c.b, glow.a));
            }

            private static void Unpaint(MeshRenderer r)
            {
                if (!paintedMeshes.TryGetValue(r, out (Color painted, Color original) was)) return;
                paintedMeshes.Remove(r);
                Color now = HUDMeshRendererHelper.GetColor(r);
                if (SameRgb(now, was.painted)) HUDMeshRendererHelper.SetColor(r, new Color(was.original.r, was.original.g, was.original.b, now.a));
                if (HasGlow(r, out Color glow)) HUDMeshRendererHelper.SetColor(r, glowColorId, glow);
            }

            private static bool HasGlow(MeshRenderer r, out Color glow)
            {
                Material m = r.sharedMaterial;
                bool has = m != null && m.HasProperty(glowColorId);
                glow = has ? m.GetColor(glowColorId) : default;
                return has;
            }

            private static bool SameRgb(Color a, Color b) =>
                Mathf.Abs(a.r - b.r) < 0.002f && Mathf.Abs(a.g - b.g) < 0.002f && Mathf.Abs(a.b - b.b) < 0.002f;
        }

        // PhysicalObjectiveOverlayItem.UpdateText writes only when the distance changes by 100 m; an item that showed a
        // mod waypoint and now shows an objective must be rewritten even in the same 100 m step.
        [HarmonyPatch(typeof(PhysicalObjectiveOverlayItem), "UpdateText")]
        internal static class PhysicalText
        {
            private static bool Prefix(PhysicalObjectiveOverlayItem __instance, MissionPosition.PositionResult result)
            {
                try
                {
                    return Rename(__instance, result);
                }
                catch (Exception e)
                {
                    Warn(e);
                    return true;
                }
            }

            private static bool Rename(PhysicalObjectiveOverlayItem __instance, MissionPosition.PositionResult result)
            {
                Ping p = Match(result);
                TextMeshPro text = physicalText(__instance);
                if (p == null)
                {
                    if (ownedItems.Remove(__instance)) physicalBucket(__instance) = -1f;
                    if (text != null && physicalColours.TryGetValue(__instance, out Color original))
                    {
                        physicalColours.Remove(__instance);
                        text.color = original;
                    }
                    return true;
                }
                if (text == null) return true;
                // The text takes the player's colour (0.3.6); the marker's meshes do in PhysicalMeshes.
                if (!physicalColours.ContainsKey(__instance)) physicalColours[__instance] = text.color;
                Color c = Wingmen.ColourOf(p.Sender);
                if (text.color != c) text.color = c;
                text.enabled = true;
                if (!PhysicalHUDRoot.CanUpdateText) return false;
                ownedItems.Add(__instance);
                string label = Label(p, result.Distance);
                if (text.text != label) text.text = label;
                physicalBucket(__instance) = -1f;
                return false;
            }
        }
    }
}
