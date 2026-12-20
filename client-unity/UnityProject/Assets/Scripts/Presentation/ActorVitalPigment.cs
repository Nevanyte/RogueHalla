using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>One shared, unit-square stamp sheet for the sculpted overhead bars.</summary>
    internal static class ActorVitalPigment
    {
        const int Cell = 128;
        static Sprite _track, _fill;

        internal static Sprite Track => Get(true);
        internal static Sprite Fill => Get(false);

        static Sprite Get(bool track)
        {
            if (_track == null || _fill == null) Build();
            return track ? _track : _fill;
        }

        static void Build()
        {
            var tex = new Texture2D(Cell * 2, Cell, TextureFormat.RGBA32, false)
            {
                name = "Actor vital ink / shared pigment",
                hideFlags = HideFlags.HideAndDontSave,
                wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
            };
            var pixels = new Color32[Cell * 2 * Cell];
            for (int y = 0; y < Cell; y++)
            for (int x = 0; x < Cell; x++)
            {
                int index = y * Cell * 2 + x;
                pixels[index] = Pixel(0, x, y);
                // Same sprite and silhouette. The warm health tints bring out
                // the long red-channel strokes, jade picks up short blue glints.
                Color32 warm = Pixel(1, x, y), cool = Pixel(2, x, y);
                pixels[index + Cell] = new Color32(warm.r, (byte)((3 * warm.g + cool.g) / 4), cool.b, warm.a);
            }
            tex.SetPixels32(pixels); tex.Apply(false, true);
            _track = Cut(tex, 0, "trough");
            _fill = Cut(tex, 1, "pigment");
        }

        static Sprite Cut(Texture2D tex, int cell, string label)
        {
            var sprite = Sprite.Create(tex, new Rect(cell * Cell, 0, Cell, Cell),
                new Vector2(.5f, .5f), Cell, 0, SpriteMeshType.FullRect);
            sprite.name = "Actor ink / " + label;
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }

        // Design coordinates are 64 by 8, the approximate shallow screen footprint.
        // The square source keeps the presenter's unit-square transform contract.
        internal static Color32 Pixel(int cell, int x, int y)
        {
            float u = (x + .5f) * .5f, v = (y + .5f) / 16f;
            float dx = Mathf.Min(u, 64f - u), dy = Mathf.Min(v, 8f - v);
            if (cell < 0 || cell > 2 || dx + dy * .75f < .95f) return new Color32(0, 0, 0, 0);
            if (cell == 0)
            {
                // Bronze ink peeks through the dark trough in unequal dry strokes.
                if (v > 6.9f && ((u > 2 && u < 21) || (u > 25 && u < 43) || (u > 49 && u < 62)))
                    return v > 7.55f && u < 18 ? new Color32(232, 205, 145, 255) : new Color32(166, 133, 75, 255);
                if (v < .9f && u > 34 && u < 60) return new Color32(93, 77, 53, 255);
                if (dx < .8f || dy < .9f) return new Color32(13, 18, 30, 255);
                return new Color32(28, 33, 47, 255);
            }

            // The transparent lip exposes the ground underneath, even at full health.
            if (v < 1f || v > 7f) return new Color32(0, 0, 0, 0);
            int value;
            if (v < 1.85f || v > 6.35f) value = 68;
            else
            {
                value = cell == 1 ? 222 : 215;
                if (v > 5.25f && ((u > 2 && u < 24) || (u > 31 && u < 54))) value = 255;
                if (cell == 1)
                {
                    // Long, broken slips of pigment.
                    float line = 3.0f + u * .035f;
                    if (v > line && v < line + .9f && ((u > 7 && u < 20) || (u > 37 && u < 50))) value = 156;
                    if (u > 24 && u < 28 && v > 2.2f + (u - 24) * .6f && v < 3.3f + (u - 24) * .6f) value = 248;
                }
                else
                {
                    // A single slanted glint brightens the cool channel of the barrier.
                    float line = 2.4f + (u % 16f) * .20f;
                    if (v > line && v < line + 1.1f) value = 252;
                    else if (v < 3f) value = 164;
                }
            }
            byte shade = (byte)value;
            return new Color32(shade, shade, shade, 255);
        }
    }
}
