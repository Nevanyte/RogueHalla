// Four ink shapes on a 96 by 48 grid. Only the sculpted HUD requests these marks.
using UnityEngine;
using UnityEngine.UI;

namespace Roguehalla.Client
{
    /// <summary>Static decorative brush marks. No input, state or timing.</summary>
    internal static class UiBrushAccents
    {
        internal enum Kind { WishReady, DealReveal, Receipt, Dismiss }
        const int Width = 96, Height = 48;
        struct Deposit
        {
            internal readonly int Tone;
            internal readonly int[] XY;
            internal Deposit(int tone, int[] xy) { Tone = tone; XY = xy; }
        }
        static readonly Color32[] Colors = { new Color32(13, 17, 27, 255), new Color32(168, 144, 68, 255), new Color32(244, 213, 118, 255), new Color32(242, 238, 227, 255), new Color32(196, 71, 49, 255), new Color32(237, 120, 84, 255) };
        static readonly Deposit[][] Marks = {
            new Deposit[] { // WishReady
                new Deposit(0, new int[] { 3, 37, 9, 24, 22, 18, 46, 17, 72, 9, 91, 2, 83, 19, 59, 35, 42, 39, 20, 44, 14, 42 }),
                new Deposit(1, new int[] { 6, 34, 11, 26, 37, 23, 61, 17, 84, 9, 64, 25, 37, 34, 14, 39 }),
                new Deposit(2, new int[] { 10, 31, 26, 24, 44, 23, 69, 15, 86, 6, 75, 17, 63, 24, 38, 32, 16, 36 }),
                new Deposit(3, new int[] { 20, 30, 33, 25, 48, 24, 64, 18, 53, 25, 35, 31, 25, 32 }),
                new Deposit(0, new int[] { 43, 42, 62, 34, 70, 28, 64, 37, 53, 41 }),
                new Deposit(2, new int[] { 49, 39, 63, 33, 60, 36 }),
                new Deposit(0, new int[] { 11, 17, 19, 11, 23, 3, 29, 11, 40, 14, 29, 20, 23, 30, 19, 20 }),
                new Deposit(3, new int[] { 14, 16, 21, 13, 23, 7, 26, 12, 35, 15, 28, 18, 24, 25, 21, 19 }),
                new Deposit(2, new int[] { 68, 12, 78, 6, 79, 9 }),
                new Deposit(2, new int[] { 84, 24, 91, 17, 90, 22, 87, 25 }),
            },
            new Deposit[] { // DealReveal
                new Deposit(0, new int[] { 5, 28, 30, 15, 59, 14, 87, 19, 93, 24, 68, 28, 37, 34, 16, 34 }),
                new Deposit(1, new int[] { 7, 27, 34, 18, 72, 15, 90, 19, 79, 23, 42, 29, 17, 33 }),
                new Deposit(2, new int[] { 6, 27, 40, 17, 60, 17, 84, 15, 63, 23, 32, 28, 16, 29 }),
                new Deposit(3, new int[] { 21, 25, 35, 19, 62, 19, 40, 24 }),
                new Deposit(2, new int[] { 43, 34, 57, 28, 69, 27, 56, 31 }),
                new Deposit(3, new int[] { 52, 22, 61, 17, 66, 10, 69, 16, 77, 20, 67, 25, 63, 30, 60, 24 }),
                new Deposit(1, new int[] { 10, 21, 17, 16, 23, 16, 21, 19 }),
            },
            new Deposit[] { // Receipt
                new Deposit(0, new int[] { 12, 10, 31, 8, 71, 3, 76, 8, 78, 37, 68, 44, 23, 47, 16, 40 }),
                new Deposit(1, new int[] { 15, 8, 34, 6, 66, 1, 74, 6, 76, 37, 65, 43, 24, 45, 18, 41 }),
                new Deposit(4, new int[] { 17, 10, 33, 9, 40, 6, 48, 8, 69, 3, 73, 32, 70, 39, 36, 42, 20, 41 }),
                new Deposit(5, new int[] { 18, 11, 43, 8, 63, 6, 55, 11, 25, 15, 24, 33, 20, 34 }),
                new Deposit(0, new int[] { 27, 25, 33, 20, 41, 25, 57, 13, 67, 10, 57, 24, 42, 38, 36, 34 }),
                new Deposit(3, new int[] { 26, 23, 31, 18, 41, 24, 54, 13, 68, 8, 55, 21, 42, 35, 37, 32 }),
                new Deposit(2, new int[] { 45, 31, 57, 19, 64, 16, 55, 24 }),
                new Deposit(4, new int[] { 79, 31, 86, 27, 85, 35, 80, 37 }),
                new Deposit(5, new int[] { 11, 27, 13, 20, 16, 26, 13, 33 }),
            },
            new Deposit[] { // Dismiss
                new Deposit(0, new int[] { 11, 6, 30, 8, 51, 20, 78, 31, 88, 39, 65, 38, 36, 28, 9, 14 }),
                new Deposit(4, new int[] { 8, 5, 29, 8, 54, 18, 77, 31, 90, 37, 72, 37, 45, 27, 27, 20, 15, 10 }),
                new Deposit(5, new int[] { 15, 7, 24, 6, 61, 22, 77, 31, 57, 25, 28, 13 }),
                new Deposit(3, new int[] { 11, 5, 27, 6, 53, 18, 48, 20, 24, 10 }),
                new Deposit(2, new int[] { 20, 22, 45, 31, 52, 36, 32, 30 }),
                new Deposit(4, new int[] { 68, 21, 76, 22, 86, 30, 74, 26 }),
                new Deposit(5, new int[] { 49, 36, 62, 38, 65, 42, 55, 40 }),
            },
        };
        static readonly Sprite[] Cache = new Sprite[4];

        static bool Contains(int[] xy, float x, float y)
        {
            bool hit = false;
            int j = xy.Length - 2;
            for (int i = 0; i < xy.Length; i += 2)
            {
                float xi = xy[i], yi = xy[i + 1], xj = xy[j], yj = xy[j + 1];
                if ((yi > y) != (yj > y) && x < (xj - xi) * (y - yi) / (yj - yi) + xi) hit = !hit;
                j = i;
            }
            return hit;
        }

        // Four coverage samples per pixel, averaging only covered colours.
        static Color32 Pixel(Deposit[] marks, int x, int y)
        {
            int r = 0, g = 0, b = 0, n = 0;
            for (int sy = 0; sy < 2; sy++)
            for (int sx = 0; sx < 2; sx++)
            {
                float px = x + .25f + .5f * sx, py = y + .25f + .5f * sy;
                for (int k = marks.Length - 1; k >= 0; k--)
                {
                    if (!Contains(marks[k].XY, px, py)) continue;
                    Color32 c = Colors[marks[k].Tone];
                    r += c.r; g += c.g; b += c.b; n++; break;
                }
            }
            return n == 0 ? new Color32(0, 0, 0, 0) :
                new Color32((byte)(r / n), (byte)(g / n), (byte)(b / n), (byte)(255 * n / 4));
        }

        /// <summary>Returns a cached sprite, or null for a disabled sculpture or invalid kind.</summary>
        internal static Sprite Get(Kind kind)
        {
            int i = (int)kind;
            if (!Bootstrap.UseSculpture || (uint)i >= Marks.Length) return null;
            if (Cache[i] != null) return Cache[i];
            var texture = new Texture2D(Width, Height, TextureFormat.RGBA32, true, false);
            texture.name = "UI brush " + kind;
            texture.hideFlags = HideFlags.HideAndDontSave;
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Trilinear;
            var pixels = new Color32[Width * Height];
            for (int y = 0; y < Height; y++)
            for (int x = 0; x < Width; x++)
                pixels[(Height - 1 - y) * Width + x] = Pixel(Marks[i], x, y);
            // Bleed RGB into adjacent transparent texels for straight-alpha bilinear filtering.
            // Read from the original coverage so the dilation stays one pixel wide.
            var covered = (Color32[])pixels.Clone();
            for (int y = 1; y < Height - 1; y++)
            for (int x = 1; x < Width - 1; x++)
            {
                int at = y * Width + x;
                if (covered[at].a != 0) continue;
                int best = -1;
                for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    int j = (y + dy) * Width + x + dx;
                    if (covered[j].a != 0 && (best < 0 || covered[j].a > covered[best].a)) best = j;
                }
                if (best >= 0)
                {
                    Color32 c = covered[best];
                    pixels[at] = new Color32(c.r, c.g, c.b, 0);
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(true, true);
            var sprite = Sprite.Create(texture, new Rect(0, 0, Width, Height), new Vector2(.5f, .5f), 100f);
            sprite.name = texture.name;
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return Cache[i] = sprite;
        }

        /// <summary>Paint a dedicated decorative Image only. Leaves fallback untouched on failure.</summary>
        internal static bool TryPaint(Image image, Kind kind)
        {
            if (image == null) return false;
            var sprite = Get(kind);
            if (sprite == null) return false;
            image.sprite = sprite;
            image.type = Image.Type.Simple;
            image.color = Color.white;
            image.preserveAspect = true;
            image.raycastTarget = false;
            return true;
        }
    }
}
