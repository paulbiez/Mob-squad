// Sprites drawn in code at start-up: no image files needed for the enemies,
// the lane, gates, pads, tubes and particles. Only the chick comes from art-source.
using System;
using UnityEngine;

namespace MobSquad.Game
{
    public static class Shapes
    {
        public static Sprite White { get; private set; }     // 4x4 white square (tinted rectangles)
        public static Sprite Circle { get; private set; }    // anti-aliased white disc
        public static Sprite Shadow { get; private set; }    // soft dark ellipse for drop shadows
        public static Sprite Rounded { get; private set; }   // white rounded rectangle (gates, pads)
        public static Sprite Flame { get; private set; }     // red enemy with eyes
        public static Sprite Boss { get; private set; }      // yellow brute with horns
        public static Sprite LaneGradient { get; private set; }
        public static Sprite Coin { get; private set; }

        private static bool built;

        public static void Build()
        {
            if (built) return;
            built = true;
            White = Make(4, 4, (x, y) => Color.white);
            Circle = Make(64, 64, (x, y) => Disc(x, y, 0.5f, 0.5f, 0.48f, 64) * Color.white);
            Shadow = Make(64, 32, (x, y) =>
            {
                float dx = (x - 0.5f) / 0.5f, dy = (y - 0.5f) / 0.5f;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                return new Color(0, 0, 0, Mathf.Clamp01(1 - d) * 0.8f);
            });
            Rounded = Make(64, 32, (x, y) => new Color(1, 1, 1, RoundRect(x * 64, y * 32, 64, 32, 10)));
            Flame = Make(48, 60, FlamePixel);
            Boss = Make(128, 128, BossPixel);
            LaneGradient = Make(4, 128, (x, y) => Color.Lerp(Hex(0x7d9bc9), Hex(0x2f3f63), y));
            Coin = Make(32, 32, (x, y) =>
            {
                float a = Disc(x, y, 0.5f, 0.5f, 0.46f, 32);
                float inner = Disc(x, y, 0.5f, 0.5f, 0.32f, 32);
                var c = Color.Lerp(Hex(0xd99a00), Hex(0xffe066), inner);
                c.a = a;
                return c;
            });
        }

        // ---------- Pixel functions (x, y in 0..1, y up) ----------

        private static Color FlamePixel(float x, float y)
        {
            // A teardrop: round bottom, wavy flame tips on top
            float cx = 0.5f, cy = 0.36f, r = 0.32f;
            float dx = x - cx, dy = y - cy;
            float inside;
            if (dy <= 0) inside = r - Mathf.Sqrt(dx * dx + dy * dy);
            else
            {
                float t = Mathf.Clamp01(dy / 0.6f);
                float half = r * Mathf.Pow(1 - t, 1.2f) * (1 + 0.18f * Mathf.Sin(t * 14f + x * 6f));
                inside = Mathf.Min(half - Mathf.Abs(dx), 0.6f - dy);
            }
            float a = Mathf.Clamp01(inside * 60f);
            if (a <= 0) return Color.clear;
            // Hot core lower down, dark red edges
            float core = Mathf.Clamp01(1 - Mathf.Sqrt(dx * dx * 4 + (y - 0.3f) * (y - 0.3f) * 3) * 1.6f);
            var c = Color.Lerp(Hex(0xc81e1e), Hex(0xff6a3d), core);
            // Eyes
            c = Eye(c, x, y, 0.38f, 0.38f, 0.075f, 0.035f);
            c = Eye(c, x, y, 0.62f, 0.38f, 0.075f, 0.035f);
            c.a = a;
            return c;
        }

        private static Color BossPixel(float x, float y)
        {
            float a = Disc(x, y, 0.5f, 0.44f, 0.4f, 128);
            // Horns
            a = Mathf.Max(a, Horn(x, y, 0.27f));
            a = Mathf.Max(a, Horn(1 - x, y, 0.27f));
            if (a <= 0) return Color.clear;
            float shade = Mathf.Clamp01(1 - Vector2.Distance(new Vector2(x, y), new Vector2(0.42f, 0.58f)) * 1.6f);
            var c = Color.Lerp(Hex(0xd18a00), Hex(0xffd84a), shade);
            if (Horn(x, y, 0.27f) > 0.5f || Horn(1 - x, y, 0.27f) > 0.5f) c = Hex(0xf2efe6);
            // Angry eyes and brows
            c = Eye(c, x, y, 0.38f, 0.52f, 0.07f, 0.035f);
            c = Eye(c, x, y, 0.62f, 0.52f, 0.07f, 0.035f);
            if (Mathf.Abs((y - 0.65f) - (x < 0.5f ? (x - 0.3f) * -0.5f : (x - 0.7f) * 0.5f)) < 0.018f && Mathf.Abs(x - 0.5f) > 0.06f && Mathf.Abs(x - 0.5f) < 0.22f)
                c = Hex(0x3a1d00);
            // Mouth
            if (y > 0.25f && y < 0.33f && Mathf.Abs(x - 0.5f) < 0.16f - (y - 0.25f)) c = Hex(0x5a1010);
            c.a = a;
            return c;
        }

        private static float Horn(float x, float y, float baseX)
        {
            // A small triangle pointing up-outwards from the top of the head
            float t = (y - 0.72f) / 0.22f;
            if (t < 0 || t > 1) return 0;
            float centre = baseX - t * 0.08f;
            float half = 0.06f * (1 - t);
            return Mathf.Abs(x - centre) < half ? 1 : 0;
        }

        private static Color Eye(Color c, float x, float y, float ex, float ey, float r, float pupil)
        {
            float d = Vector2.Distance(new Vector2(x, y), new Vector2(ex, ey));
            if (d < pupil) return Hex(0x111111);
            if (d < r) return Color.white;
            return c;
        }

        private static float Disc(float x, float y, float cx, float cy, float r, int size)
        {
            float d = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
            return Mathf.Clamp01((r - d) * size);
        }

        private static float RoundRect(float x, float y, float w, float h, float r)
        {
            float qx = Mathf.Max(Mathf.Abs(x - w / 2) - (w / 2 - r), 0);
            float qy = Mathf.Max(Mathf.Abs(y - h / 2) - (h / 2 - r), 0);
            return Mathf.Clamp01(r - Mathf.Sqrt(qx * qx + qy * qy));
        }

        // ---------- Helpers ----------

        private static Sprite Make(int w, int h, Func<float, float, Color> pixel)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                px[y * w + x] = pixel((x + 0.5f) / w, (y + 0.5f) / h);
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
        }

        public static Color Hex(int rgb) =>
            new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, 1);

        public static Color WithAlpha(Color c, float a)
        {
            c.a = a;
            return c;
        }
    }
}
