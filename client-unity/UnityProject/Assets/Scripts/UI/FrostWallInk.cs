using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Small painted wall mark for the publicly delivered Frost Wall variant.</summary>
    internal static class FrostWallInk
    {
        static Sprite _sprite;
        static Texture2D _texture;

        internal static bool IsWall(AbilityId ability, WireHudContent hud)
        {
            return ability == AbilityId.Freeze && hud != null && hud.FrostWish == FrostWishKind.Wall;
        }

        // Coordinates use a 64-unit, top-left design grid.
        struct Wash
        {
            public Color32 Colour;
            public int[] Points;
            public Wash(uint rgb, params int[] points)
            {
                Colour = new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
                Points = points;
            }
        }

        static readonly Wash[] Paint =
        {
            // Dark broken outline joins the three uprights at their feet.
            new Wash(0x252b49, 6,48, 7,42, 8,29, 14,21, 23,25, 26,14, 35,6, 42,17,
                42,26, 48,20, 56,24, 58,39, 59,46, 58,53, 46,57, 17,56, 6,53),
            new Wash(0x39679b, 7,47, 11,31, 16,25, 22,29, 25,43, 19,50),
            new Wash(0x88cce5, 11,34, 16,25, 22,29, 18,36, 10,44),
            new Wash(0x517fae, 18,36, 22,29, 25,43, 19,50, 17,43),
            new Wash(0x467eb0, 23,42, 27,19, 35,10, 40,19, 41,41, 35,51, 25,49),
            new Wash(0xb2e5f4, 27,21, 35,10, 35,24, 29,39, 24,43),
            new Wash(0x72b9dc, 35,24, 35,10, 40,19, 41,38, 34,47, 30,42),
            new Wash(0x315886, 35,25, 32,33, 35,36, 31,43, 32,35, 29,33),
            new Wash(0x477eab, 41,43, 45,29, 49,24, 55,28, 57,41, 53,49, 43,50),
            new Wash(0xa0ddef, 45,31, 49,24, 55,28, 49,34, 42,43),
            new Wash(0x629bc4, 49,34, 55,28, 57,41, 53,49, 48,44),
            // A broad lower shelf makes the silhouette read as a barrier.
            new Wash(0x335d91, 7,47, 19,45, 28,48, 36,45, 47,48, 57,44, 59,50, 47,54, 18,53, 6,51),
            new Wash(0x9cdbec, 8,46, 18,44, 27,47, 35,44, 44,47, 36,49, 27,50, 18,47, 8,49),
            new Wash(0xd2edf1, 28,20, 34,12, 32,20, 27,29),
            new Wash(0xc5e9ef, 12,33, 16,27, 19,29, 15,31),
            new Wash(0x8dcbdc, 46,33, 49,26, 52,28, 48,30)
        };

        static bool Inside(int[] p, float x, float y)
        {
            bool inside = false;
            for (int i = 0, j = p.Length - 2; i < p.Length; j = i, i += 2)
                if ((p[i + 1] > y) != (p[j + 1] > y) &&
                    x < (p[j] - p[i]) * (y - p[i + 1]) / (p[j + 1] - p[i + 1]) + p[i])
                    inside = !inside;
            return inside;
        }

        static Color32 Sample(float x, float y)
        {
            for (int i = Paint.Length - 1; i >= 0; i--)
            {
                if (!Inside(Paint[i].Points, x, y)) continue;
                var c = Paint[i].Colour;
                // Broad pigment flow and a sparse dry edge, kept quiet at icon size.
                int wash = Mathf.RoundToInt(5 * Mathf.Sin(x * .24f + y * .13f) +
                    3 * Mathf.Sin(x * .51f - y * .29f));
                c.r = (byte)Mathf.Clamp(c.r + wash, 0, 255);
                c.g = (byte)Mathf.Clamp(c.g + wash, 0, 255);
                c.b = (byte)Mathf.Clamp(c.b + wash, 0, 255);
                return c;
            }
            return new Color32(0, 0, 0, 0);
        }

        internal static Sprite Get()
        {
            var mark = SpellMarks.Wall();
            return mark != null ? mark : Painted();
        }

        internal static Sprite Portrait()
        {
            var face = SpellMarks.WallPortrait();
            return face != null ? face : Painted();
        }

        static Sprite Painted()
        {
            if (_sprite != null) return _sprite;
            const int size = 64;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                int r = 0, g = 0, b = 0, n = 0;
                for (int sy = 0; sy < 2; sy++)
                for (int sx = 0; sx < 2; sx++)
                {
                    var c = Sample(x + (sx + .5f) / 2, size - y - (sy + .5f) / 2);
                    if (c.a == 0) continue;
                    r += c.r; g += c.g; b += c.b; n++;
                }
                pixels[y * size + x] = n == 0 ? new Color32(0, 0, 0, 0) :
                    new Color32((byte)(r / n), (byte)(g / n), (byte)(b / n), (byte)(255 * n / 4));
            }
            _texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Frost Wall / painted ice",
                hideFlags = HideFlags.HideAndDontSave,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            _texture.SetPixels32(pixels);
            _texture.Apply(false, true);
            _sprite = Sprite.Create(_texture, new Rect(0, 0, size, size), new Vector2(.5f, .5f), size);
            _sprite.name = "Frost Wall";
            _sprite.hideFlags = HideFlags.HideAndDontSave;
            return _sprite;
        }
    }
}
