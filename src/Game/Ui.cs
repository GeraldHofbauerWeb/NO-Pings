using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NOPings.Game
{
    // Shared look: the marker shapes, drawn at run time as white sprites to be tinted (no emoji or font symbols as
    // icons), the colours, and text in the game's own font.
    internal static class Ui
    {

        private static Sprite ring, hudRing, diamond, dot, arrow, cross, box, boxChecked, swatch, frame;
        private static TMP_FontAsset font;
        private static Material fontMaterial;

        internal static Sprite Ring => ring ? ring : ring = Make("NOPings.Ring", 64, (x, y) => Band(Mathf.Sqrt(x * x + y * y), 25f, 30f));
        /// <summary>
        /// The ground ping on the HUD (0.18.1, Seb): the ring's size with half its line, as thin as the game's waypoint circle.
        /// Drawn at about its size on screen, because a thin line in a larger texture without mipmaps would break up.
        /// </summary>
        internal static Sprite HudRing => hudRing ? hudRing : hudRing = Make("NOPings.HudRing", 32, (x, y) => Band(Mathf.Sqrt(x * x + y * y), 13.75f, 15f));
        internal static Sprite Diamond => diamond ? diamond : diamond = Make("NOPings.Diamond", 64, (x, y) => Band(Mathf.Abs(x) + Mathf.Abs(y), 24f, 30f));
        internal static Sprite Dot => dot ? dot : dot = Make("NOPings.Dot", 32, (x, y) => Fill(Mathf.Sqrt(x * x + y * y), 6f));
        /// <summary>A chevron pointing right, for pings off screen.</summary>
        internal static Sprite Arrow => arrow ? arrow : arrow = Make("NOPings.Arrow", 32, (x, y) =>
        {
            // Two strokes from the tip (12, 0) back to (-6, +-12), 3.5 px wide.
            float a = Segment(x, y, 12, 0, -6, 12), b = Segment(x, y, 12, 0, -6, -12);
            return Fill(Mathf.Min(a, b), 1.75f);
        });

        /// <summary>A cross of two strokes, for "remove".</summary>
        internal static Sprite Cross => cross ? cross : cross = Make("NOPings.Cross", 32, (x, y) =>
            Fill(Mathf.Min(Segment(x, y, -9, -9, 9, 9), Segment(x, y, -9, 9, 9, -9)), 1.75f));

        /// <summary>An empty check box (a square outline), for the WP tab's lists like the target tab's.</summary>
        internal static Sprite Box => box ? box : box = Make("NOPings.Box", 32, (x, y) => Band(Mathf.Max(Mathf.Abs(x), Mathf.Abs(y)), 10f, 12.5f));

        /// <summary>A ticked check box: the outline with a filled square inside.</summary>
        internal static Sprite BoxChecked => boxChecked ? boxChecked : boxChecked = Make("NOPings.BoxChecked", 32, (x, y) =>
        {
            float d = Mathf.Max(Mathf.Abs(x), Mathf.Abs(y));
            return Mathf.Max(Band(d, 10f, 12.5f), Fill(d, 6.5f));
        });

        /// <summary>A filled square, a wingman's colour.</summary>
        internal static Sprite Swatch => swatch ? swatch : swatch = Make("NOPings.Swatch", 32, (x, y) => Fill(Mathf.Max(Mathf.Abs(x), Mathf.Abs(y)), 11f));

        internal static Sprite ShapeFor(NOPings.Core.PingKind kind) => kind == NOPings.Core.PingKind.Target ? Diamond : Ring;

        /// <summary>
        /// The thick frame of a unit ping (phase 11, Seb: "a thick border"): a square outline about a sixth of the size
        /// wide, with rounded corners, drawn around the unit's NATO icon in the frame colour.
        /// </summary>
        internal static Sprite Frame => frame ? frame : frame = Make("NOPings.Frame", 64, (x, y) =>
        {
            float ax = Mathf.Max(0, Mathf.Abs(x) - 22f), ay = Mathf.Max(0, Mathf.Abs(y) - 22f);
            float d = Mathf.Sqrt(ax * ax + ay * ay) + 22f;
            return Band(d, 25f, 31f);
        });


        /// <summary>A text in the game's font (taken from one of its TMP texts), not a raycast target.</summary>
        internal static TextMeshProUGUI Text(Transform parent, string name, float size, TextAlignmentOptions align, bool outline = true)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var text = go.AddComponent<TextMeshProUGUI>();
            if (TryGameFont(out TMP_FontAsset f, out Material m))
            {
                text.font = f;
                if (m != null) text.fontSharedMaterial = m;
            }
            text.fontSize = size;
            text.alignment = align;
            text.raycastTarget = false;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Overflow;
            // The outline lives in a material instance. A text under an inactive parent has none yet (TMP's Awake has
            // not run), and the setter throws there (seen 2026-12-20 when the settings tab was built under its inactive
            // holder). Panel texts need no outline; map and cockpit labels are made active and get one.
            if (outline && go.activeInHierarchy && text.fontSharedMaterial != null)
            {
                // A white face, so the label's own colour is not dimmed by the panel font's face colour.
                text.faceColor = Color.white;
                text.outlineWidth = 0.2f;
                text.outlineColor = new Color32(0, 0, 0, 200);
            }
            return text;
        }

        internal static Image Image(Transform parent, string name, Sprite sprite, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var image = go.AddComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = false;
            ((RectTransform)go.transform).sizeDelta = size;
            return image;
        }

        /// <summary>
        /// The font of the map's side panel buttons (VirtualMFD), the game's plain UI font. Until the panel exists, TMP's
        /// default font, which is not cached, so later texts get the game's one.
        /// </summary>
        private static bool TryGameFont(out TMP_FontAsset f, out Material m)
        {
            if (font == null)
            {
                VirtualMFD mfd = UnityEngine.Object.FindObjectOfType<VirtualMFD>();
                TextMeshProUGUI sample = mfd != null ? mfd.GetComponentInChildren<TextMeshProUGUI>(true) : null;
                if (sample != null && sample.font != null)
                {
                    font = sample.font;
                    fontMaterial = sample.font.material;
                }
            }
            f = font != null ? font : TMP_Settings.defaultFontAsset;
            m = font != null ? fontMaterial : null;
            return f != null;
        }

        /// <summary>Coverage of a band between two distances, with a one-pixel soft edge.</summary>
        private static float Band(float d, float inner, float outer) => Mathf.Clamp01(Mathf.Min(d - inner + 0.5f, outer - d + 0.5f));

        private static float Fill(float d, float radius) => Mathf.Clamp01(radius - d + 0.5f);

        private static float Segment(float px, float py, float ax, float ay, float bx, float by)
        {
            float vx = bx - ax, vy = by - ay, wx = px - ax, wy = py - ay;
            float t = Mathf.Clamp01((wx * vx + wy * vy) / (vx * vx + vy * vy));
            float dx = wx - t * vx, dy = wy - t * vy;
            return Mathf.Sqrt(dx * dx + dy * dy);
        }

        /// <summary>A white sprite with the coverage function as alpha; (x, y) are pixel offsets from the centre.</summary>
        private static Sprite Make(string name, int size, Func<float, float, float> coverage)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = name,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave,
            };
            var pixels = new Color32[size * size];
            float c = (size - 1) / 2f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(255 * coverage(x - c, y - c)));
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            Sprite sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            sprite.name = name;
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }
    }
}
