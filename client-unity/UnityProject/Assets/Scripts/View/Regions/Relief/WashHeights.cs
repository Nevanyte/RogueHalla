using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>The heights painted into the alpha of the landscape sheets, read where the ground shader reads the drawing:
    /// a drawn crest, its shaded side and its ripples and the hill under them are one thing. <see cref="Drawn"/> repeats
    /// DrawnHill of Landscape.shader number for number; change both together.</summary>
    public sealed class WashHeights
    {
        /// <summary>Sheets of the snow and of the sand in the wash book.</summary>
        public const int Snow = 6, Sand = 8;
        /// <summary>Sheets to a tile: one drawing covers about seventeen tiles.</summary>
        public const float SandScale = .0571f, SnowScaleX = .0606f, SnowScaleY = .0728f;
        const int Hill = 4, Choice = 5;    // mip levels: the shape of a hill, and what decides between two copies

        readonly int _side; readonly float[][] _hill = new float[2][], _choice = new float[2][];

        /// <param name="book">The wash book as loaded, header included.</param>
        public WashHeights(byte[] book, int header, int side)
        {
            _side = side;
            for (int k = 0; k < 2; k++)
            {
                int at = header + side * side * 4 * (k == 0 ? Snow : Sand);
                var level = new float[side * side];
                for (int i = 0; i < level.Length; i++) level[i] = book[at + i * 4 + 3] / 255f;
                for (int mip = 1, size = side / 2; mip <= Choice; mip++, size /= 2)
                {
                    var half = new float[size * size];
                    for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        int i = y * 2 * size * 2 + x * 2;
                        half[y * size + x] = .25f * (level[i] + level[i + 1] + level[i + size * 2] + level[i + size * 2 + 1]);
                    }
                    level = half;
                    if (mip == Hill) _hill[k] = level; else if (mip == Choice) _choice[k] = level;
                }
            }
        }

        float Read(float[] level, int mip, Vector2 uv)
        {
            int size = _side >> mip;
            // The offset keeps the cast a floor; the mask takes it out again.
            float x = uv.x * size - .5f, y = uv.y * size - .5f;
            int ix = (int)(x + 65536f) - 65536, iy = (int)(y + 65536f) - 65536; float fx = x - ix, fy = y - iy; int wrap = size - 1;
            int r0 = (iy & wrap) * size, r1 = (iy + 1 & wrap) * size, c0 = ix & wrap, c1 = ix + 1 & wrap;
            // Mathf.Lerp written out: the bake reads hundreds of thousands of times.
            float top = level[r0 + c0] + (level[r0 + c1] - level[r0 + c0]) * fx;
            return top + (level[r1 + c0] + (level[r1 + c1] - level[r1 + c0]) * fx - top) * fy;
        }

        static Vector2 Turn(Vector2 p, float c, float s) => new Vector2(p.x * c - p.y * s, p.x * s + p.y * c);

        /// <summary>Height of the drawn hill at a place, 0 in the hollows and 1 on the crests.</summary>
        public float Drawn(int sheet, float x, float y) => Drawn(sheet, x, y, Vector2.zero, out _);

        /// <summary>The same, and how much higher the hill stands a step toward the sun: over 0 the ground falls away from it.</summary>
        internal float Drawn(int sheet, float x, float y, Vector2 step, out float over)
        {
            int k = sheet == Snow ? 0 : 1;
            var q = new Vector2(x + 1.3f * Mathf.Sin(y * .13f + .7f * Mathf.Sin(x * .071f)), y + 1.3f * Mathf.Sin(x * .11f + 1.9f + .6f * Mathf.Sin(y * .063f)));
            var a = Uv(k, q); var b = Other(a);
            float lean = .5f * Mathf.Sin(x * .17f + 1.3f * Mathf.Sin(y * .11f)) + .5f * Mathf.Sin(y * .19f - 1.1f * Mathf.Sin(x * .083f) + 2f);
            float win = Mathf.Clamp01((Read(_choice[k], Choice, b) - Read(_choice[k], Choice, a) + .30f * lean + .02f) / .04f);
            win = win * win * (3 - 2 * win);
            float h = Mix(k, a, b, win); over = 0;
            if (step != Vector2.zero) { a = Uv(k, q + step); over = Mix(k, a, Other(a), win) - h; }
            return k == 0 ? Mathf.Clamp01((h - .38f) / .28f) : Mathf.Clamp01((h - .43f) / .24f);
        }

        static Vector2 Uv(int k, Vector2 q) => k == 0 ? Vector2.Scale(Turn(q, .9877f, -.1564f), new Vector2(SnowScaleX, SnowScaleY)) : q * SandScale;
        static Vector2 Other(Vector2 a) => Turn(a, .758f, -.652f) * .713f + new Vector2(.17f, .35f);
        float Mix(int k, Vector2 a, Vector2 b, float win) => win <= 0 ? Read(_hill[k], Hill, a) : win >= 1 ? Read(_hill[k], Hill, b) : Mathf.Lerp(Read(_hill[k], Hill, a), Read(_hill[k], Hill, b), win);
    }
}
