using Roguehalla.Net.Protocol;
using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Turns the square cells of the map into shores and borders that wander. A cell says what the ground is; the
    /// painted edge between two kinds of ground bends within a third of a tile of the real one, and the middle of every
    /// cell always shows its own kind. Borders between regions decide nothing, so they wander for several tiles.
    /// Presentation only: the server decides by the cells.</summary>
    public static class GroundEdges
    {
        /// <summary>Furthest a painted shore is pushed sideways, in tiles, before its corners are rounded.</summary>
        internal const float Drift = .28f;
        /// <summary>Texels along a tile for the shores of the shallow pools.</summary>
        internal const int BankTexels = 4;
        const float Steep = 1.3f, Middle = .40f;    // Middle: where the ground shader changes from one paint to the next
        const int Kinds = 8;

        static float Wave(float x, float y, int seed) => RegionNoise.Periodic(x + 64, y + 64, 1024, seed) - .5f;

        /// <summary>Sideways push of an edge at a point: a slow bend and a short bite.</summary>
        internal static Vector2 Wander(float x, float y) => Vector2.ClampMagnitude(new Vector2(
            Wave(x * .37f, y * .37f, 211) * .78f + Wave(x * 1.15f, y * 1.15f, 223) * .44f,
            Wave(x * .37f, y * .37f, 227) * .78f + Wave(x * 1.15f, y * 1.15f, 229) * .44f), Drift);

        /// <summary>The longer bends of a border between two regions.</summary>
        internal static Vector2 Meander(float x, float y) => new Vector2(
            Wave(x * .11f, y * .11f, 307) * 5.2f + Wave(x * .33f, y * .33f, 311) * 2.1f,
            Wave(x * .11f, y * .11f, 313) * 5.2f + Wave(x * .33f, y * .33f, 317) * 2.1f);

        /// <summary>How built a place is, 0..1. Arena and temple keep their straight edges.</summary>
        internal static float[] Built(byte[] regions, int w, int h, TempleLayout temple)
        {
            var built = new float[w * h];
            bool house = temple != null && temple.Found;
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                bool here = regions[y * w + x] == (byte)RegionId.Coliseum || house && temple.WeightAt(x + .5f, y + .5f) > .02f;
                if (!here) continue;
                for (int j = Mathf.Max(0, y - 3); j <= Mathf.Min(h - 1, y + 3); j++)
                for (int i = Mathf.Max(0, x - 3); i <= Mathf.Min(w - 1, x + 3); i++)
                {
                    float near = 1 - Mathf.Clamp01((Mathf.Max(Mathf.Abs(i - x), Mathf.Abs(j - y)) - 1) / 3f);
                    if (near > built[j * w + i]) built[j * w + i] = near;
                }
            }
            return built;
        }

        static float Bell(float at, int step) => step == 0 ? .75f - at * at : .5f * (.5f + step * at) * (.5f + step * at);

        // Share of each kind around a point. A tent and a wider bell: a lone cell stays whole, a staircase becomes a slope.
        static void Shares(byte[] kinds, int w, int h, float x, float y, float[] into)
        {
            System.Array.Clear(into, 0, into.Length);
            int cx = Mathf.FloorToInt(x), cy = Mathf.FloorToInt(y);
            float fx = x - cx - .5f, fy = y - cy - .5f;
            for (int j = -1; j <= 1; j++)
            for (int i = -1; i <= 1; i++)
            {
                float near = Mathf.Max(0, 1 - Mathf.Abs(fx - i)) * Mathf.Max(0, 1 - Mathf.Abs(fy - j));
                int at = Mathf.Clamp(cy + j, 0, h - 1) * w + Mathf.Clamp(cx + i, 0, w - 1);
                into[kinds[at] < Kinds ? kinds[at] : 0] += .5f * near + .5f * Bell(fx, i) * Bell(fy, j);
            }
        }

        // Cells whose surroundings are all of one kind need no edge.
        static bool[] Mixed(byte[] kinds, int w, int h)
        {
            var mixed = new bool[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                byte own = kinds[y * w + x];
                if ((x + 1 == w || kinds[y * w + x + 1] == own) && (y + 1 == h || kinds[(y + 1) * w + x] == own)) continue;
                for (int j = Mathf.Max(0, y - 1); j <= Mathf.Min(h - 1, y + 2); j++)
                for (int i = Mathf.Max(0, x - 1); i <= Mathf.Min(w - 1, x + 2); i++) mixed[j * w + i] = true;
            }
            return mixed;
        }

        // What hurts or slows is never painted smaller than it is.
        static float Threshold(int kind) => kind == (int)TerrainKind.Lava || kind == (int)TerrainKind.Crevasse ||
            kind == (int)TerrainKind.Bog || kind == (int)TerrainKind.Ember ? .46f : .5f;

        /// <summary>Cover of lava, ice, bog and ember, and of light and crevasse, for the ground shader.</summary>
        public static void Terrain(byte[] kinds, int w, int h, int texels, float[] built, Color32[] a, Color32[] b)
        {
            if (kinds == null) return;
            var mixed = Mixed(kinds, w, h);
            var share = new float[Kinds]; var cover = new float[Kinds];
            for (int y = 0; y < h * texels; y++)
            for (int x = 0; x < w * texels; x++)
            {
                int cell = y / texels * w + x / texels, at = y * w * texels + x;
                System.Array.Clear(cover, 0, Kinds);
                if (!mixed[cell]) { if (kinds[cell] == 0) continue; if (kinds[cell] < Kinds) cover[kinds[cell]] = 1; }
                else
                {
                    float px = (x + .5f) / texels, py = (y + .5f) / texels;
                    var push = Wander(px, py) * (1 - built[cell]);
                    Shares(kinds, w, h, px + push.x, py + push.y, share);
                    for (int k = 1; k < Kinds; k++) cover[k] = share[k] <= 0 ? 0 : Mathf.Clamp01(Middle + Steep * (share[k] - Threshold(k)));
                    // The scorched rim never paints over the lava it warns of.
                    cover[(int)TerrainKind.Ember] *= 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.30f, .62f, cover[(int)TerrainKind.Lava]));
                }
                a[at] = new Color(cover[(int)TerrainKind.Lava], cover[(int)TerrainKind.Ice], cover[(int)TerrainKind.Bog], cover[(int)TerrainKind.Ember]);
                b[at] = new Color(cover[(int)TerrainKind.Light], cover[(int)TerrainKind.Crevasse], 0, 0);
            }
        }

        /// <summary>Shallow water and grass of the wetlands: r and g a wide wash, b and a the shore itself.</summary>
        internal static Color32[] Banks(PlagueGround fen)
        {
            int w = fen.W, h = fen.H;
            var kinds = new byte[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                if (fen.TryGet(x, y, RegionId.Plague, out var kind))
                    kinds[y * w + x] = (byte)(kind == SurfaceKind.ShallowWater ? 3 : kind == SurfaceKind.Grass ? 2 : 1);
            var paint = new Color32[w * h * BankTexels * BankTexels];
            var mixed = Mixed(kinds, w, h);
            var share = new float[Kinds];
            for (int y = 0; y < h * BankTexels; y++)
            for (int x = 0; x < w * BankTexels; x++)
            {
                int cell = y / BankTexels * w + x / BankTexels, at = y * w * BankTexels + x;
                if (!mixed[cell])
                {
                    if (kinds[cell] == 3) paint[at] = new Color32(255, 0, 255, 0);
                    else if (kinds[cell] == 2) paint[at] = new Color32(0, 255, 0, 255);
                    continue;
                }
                float px = (x + .5f) / BankTexels, py = (y + .5f) / BankTexels;
                var push = Wander(px, py);
                Shares(kinds, w, h, px + push.x, py + push.y, share);
                paint[at] = new Color(share[3], share[2], Mathf.Clamp01(.5f + Steep * (share[3] - .5f)), Mathf.Clamp01(.5f + Steep * (share[2] - .5f)));
            }
            return paint;
        }
    }
}
