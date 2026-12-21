using System;
using System.Collections.Generic;
using HarmonyLib;
using NOPings.Core;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace NOPings.Game
{
    // Phase 16 (Seb, 2026-12-21: "our square identical in size to the game's lock square"): a unit ping's box on the map
    // is a copy of the game's lock box, DynamicMap.targetMarker (a TargetMarker; 0.35 IL):
    // - UnitMapIcon.OnSelectIcon instantiates it in DynamicMap.infoLayer; TargetMarker.Update sets its localPosition to
    //   the unit icon's, its rotation to zero and its localScale to one times 1 (maximized) or 0.5 (minimap) over the map
    //   image's scale; its texts infoName (the unit's code), infoPlayer, infoSpeed, infoAlt, infoHeading and infoRange
    //   ("RNG " + DistanceReading(the 3D distance)).
    // - The square (MapMarker.markerImg) is GameAssets.targetUnitSprite, or targetUnitSpriteFriendly (an X) for a unit
    //   of the player's side (ExtraSetup). A ping box always takes the square: never the friendly X (phase 14).
    // The copy keeps the square and the infoName and infoRange texts (place, font, size); the other texts are off. It
    // lives in a container of our own in infoLayer, so it sits and scales exactly like the game's box; the game's own
    // list of map markers (DynamicMap.mapMarkers, its masking) does not know it.
    internal static class PingBoxes
    {
        private static readonly AccessTools.FieldRef<UnitMapIcon, TargetMarker> iconTarget = Ref<UnitMapIcon, TargetMarker>("targetMarker");
        private static readonly AccessTools.FieldRef<TargetMarker, Text> infoName = Ref<TargetMarker, Text>("infoName");
        private static readonly AccessTools.FieldRef<TargetMarker, Text> infoRange = Ref<TargetMarker, Text>("infoRange");

        internal sealed class Box
        {
            internal GameObject Go;
            internal RectTransform Rect;
            internal Image Square;
            internal Text Name, Range;
            /// <summary>Phase 17: the ping's top line ("TGT" / "PNG") above the code, a copy of the name text one line up.</summary>
            internal Text Top;
            /// <summary>Phase 19: what the copy is for (a unit ping's box, or only the texts of a ground ping or a waypoint).</summary>
            internal MapTextKind Kind = MapTextKind.UnitBox;
        }

        private static GameObject root;
        private static DynamicMap boundMap;
        private static bool failed;

        private static AccessTools.FieldRef<T, F> Ref<T, F>(string name) where F : class
        {
            try { return AccessTools.FieldRefAccess<T, F>(name); }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("Ping boxes: " + typeof(T).Name + "." + name + " not found (" + e.Message + "); the map keeps the 0.11 frames.");
                return null;
            }
        }

        /// <summary>The game's lock box prefab, or null (then the map keeps its own frames).</summary>
        private static TargetMarker Template(DynamicMap map)
        {
            if (failed || map == null || map.targetMarker == null || infoName == null || infoRange == null) return null;
            return map.targetMarker.GetComponent<TargetMarker>();
        }

        /// <summary>Whether ping boxes can be made on this map.</summary>
        internal static bool Ready(DynamicMap map)
        {
            if (Template(map) == null || map.infoLayer == null) return false;
            if (root == null || boundMap != map || root.transform.parent != map.infoLayer.transform)
            {
                if (root != null) Object.Destroy(root);
                boundMap = map;
                root = new GameObject("NO-Pings ping boxes", typeof(RectTransform));
                root.transform.SetParent(map.infoLayer.transform, false);
                var rt = (RectTransform)root.transform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = Vector2.zero;
                rt.localPosition = Vector3.zero;
                rt.localRotation = Quaternion.identity;
                rt.localScale = Vector3.one;
            }
            return true;
        }

        /// <summary>A copy of the lock box: the square and its name and range texts; null if copying fails.</summary>
        internal static Box Make(DynamicMap map, string name)
        {
            TargetMarker t = Template(map);
            if (t == null || root == null) return null;
            try
            {
                GameObject copy = GameLook.Clone(t.gameObject, root.transform, name);
                Image square = GameLook.Same<Image>(t.gameObject, t.markerImg, copy);
                Text nameText = GameLook.Same<Text>(t.gameObject, infoName(t), copy);
                Text rangeText = GameLook.Same<Text>(t.gameObject, infoRange(t), copy);
                if (square == null || nameText == null || rangeText == null) throw new InvalidOperationException("the copy lacks its square or texts");
                foreach (Text other in copy.GetComponentsInChildren<Text>(true))
                    if (other != nameText && other != rangeText) other.enabled = false;
                foreach (Graphic g in copy.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false;
                GameAssets assets = GameAssets.i;
                if (assets != null && assets.targetUnitSprite != null) square.sprite = assets.targetUnitSprite;
                square.enabled = true;
                nameText.text = "";
                rangeText.text = "";
                // Phase 17: the top line, the name text's copy one of its lines higher (same font, size and alignment).
                GameObject topGo = Object.Instantiate(nameText.gameObject, nameText.transform.parent, false);
                topGo.name = "Top line";
                Text top = topGo.GetComponent<Text>();
                var tr = (RectTransform)topGo.transform;
                tr.anchoredPosition = nameText.rectTransform.anchoredPosition + new Vector2(0, LineHeight(nameText));
                top.text = "";
                GameLook.Logged("ping boxes", "copies of the game's lock box " + t.name + ": square " + Size(square.rectTransform) + " (" +
                                              (square.sprite != null ? square.sprite.name : "no sprite") + ", " + square.type + "), name " +
                                              Describe(nameText) + ", range " + Describe(rangeText));
                return new Box { Go = copy, Rect = (RectTransform)copy.transform, Square = square, Name = nameText, Range = rangeText, Top = top };
            }
            catch (Exception e)
            {
                failed = true;
                Plugin.Log.LogWarning("Ping boxes: copying the game's lock box failed (" + e.Message + "); the map keeps the 0.11 frames.");
                return null;
            }
        }

        /// <summary>
        /// Phase 19 (Seb: one text style on the map): the lock box's texts without its square, for a ground ping (name and
        /// range) or a waypoint (name only), placed and scaled like the lock box (<see cref="Place"/>); null without the prefab.
        /// </summary>
        internal static Box MakeTexts(DynamicMap map, string name, MapTextKind kind)
        {
            Box b = Make(map, name);
            if (b == null) return null;
            b.Kind = kind;
            b.Square.enabled = MapTextSpec.Square(kind);
            b.Top.enabled = false;
            b.Range.enabled = false;
            return b;
        }

        /// <summary>One line of a UI text: the font's line height at the text's size and line spacing.</summary>
        private static float LineHeight(Text t)
        {
            float h = t.fontSize * 1.15f;
            Font f = t.font;
            if (f != null && f.fontSize > 0 && f.lineHeight > 0) h = f.lineHeight * t.fontSize / f.fontSize;
            return h * (t.lineSpacing > 0 ? t.lineSpacing : 1);
        }

        private static string Size(RectTransform rt) => rt.rect.width.ToString("0.#") + "x" + rt.rect.height.ToString("0.#");

        private static string Describe(Text t) =>
            (t.font != null ? t.font.name : "no font") + " " + t.fontSize + " at " + t.rectTransform.anchoredPosition + ", " + Size(t.rectTransform);

        /// <summary>
        /// Phase 18: what the game's lock box shows: its texts (off after TargetMarker.Show(false): no target info, the
        /// minimap) and whether it is masked (TargetMarker.Mask turns infoRange off).
        /// </summary>
        internal static (bool texts, bool masked) LockBoxState(TargetMarker box)
        {
            if (box == null || infoName == null || infoRange == null) return (false, false);
            Text name = infoName(box), range = infoRange(box);
            bool texts = name != null && name.enabled && name.gameObject.activeInHierarchy;
            return (texts, texts && range != null && !range.enabled);
        }

        /// <summary>The game's own lock box of the unit's icon (UnitMapIcon.targetMarker), or null.</summary>
        internal static TargetMarker LockBox(UnitMapIcon icon) => icon != null && iconTarget != null ? iconTarget(icon) : null;

        /// <summary>The game's lock boxes on the map (DynamicMap.mapMarkers' TargetMarkers), world positions.</summary>
        internal static void LockBoxes(DynamicMap map, List<(double x, double y)> into)
        {
            into.Clear();
            try
            {
                List<MapMarker> list = map != null ? map.mapMarkers : null;
                if (list == null) return;
                foreach (MapMarker mm in list)
                {
                    if (!(mm is TargetMarker) || mm == null || !mm.gameObject.activeInHierarchy) continue;
                    Vector3 p = mm.transform.position;
                    into.Add((p.x, p.y));
                }
            }
            catch
            {
                into.Clear();
            }
        }

        /// <summary>The map's "show target info" option (MapOptions.showTargetInfo; on when the options are not there).</summary>
        internal static bool ShowTargetInfo
        {
            get
            {
                try
                {
                    MapOptions options = MapOptions.i;
                    return options == null || options.showTargetInfo;
                }
                catch
                {
                    return true;
                }
            }
        }

        /// <summary>Where the game would put its lock box: the icon's localPosition, else the ping's map point.</summary>
        internal static void Place(Box b, UnitMapIcon icon, GlobalPosition at, DynamicMap map, bool maximized)
        {
            b.Rect.localPosition = icon != null ? icon.transform.localPosition : new Vector3(at.x, at.z, 0) * map.mapDisplayFactor;
            b.Rect.eulerAngles = Vector3.zero;
            float scale = (float)MapBoxRules.Scale(maximized, map.mapImage.transform.localScale.x);
            b.Rect.localScale = Vector3.one * scale;
        }
    }
}
