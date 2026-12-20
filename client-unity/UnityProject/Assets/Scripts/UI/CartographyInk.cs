using Roguehalla.Net.Protocol;
using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Deterministic, low-contrast pigment for the shared public map raster.</summary>
    internal static class CartographyInk
    {
        // Periodic paper grain. All map sizes share 128 KiB, with no per-frame recolouring.
        static readonly Color32[] Paper = MakePaper();

        static Color32[] MakePaper()
        {
            var paper = new Color32[256 * 128];
            for (int y = 0; y < 128; y++)
                for (int x = 0; x < 256; x++)
                {
                    int u = x + y * 2;
                    float wash = Wash(u, y, 32, 8, 7, 15);
                    float fine = Wash(x, y, 8, 2, 31, 63);
                    float tone = (wash - .5f) * .105f + (fine - .5f) * .035f;
                    float stroke = Wash(x, y, 16, 8, 15, 15);
                    paper[(y << 8) | x] = new Color32((byte)(wash * 255), (byte)(128 + tone * 1750),
                        (byte)(stroke * 255), 255);
                }
            return paper;
        }

        // Integer hashing keeps the wash fixed across full and incremental builds.
        static float Grain(int x, int y)
        {
            unchecked
            {
                uint n = (uint)x * 0x8da6b343u ^ (uint)y * 0xd8163841u;
                n ^= n >> 13;
                n *= 0x85ebca6bu;
                n ^= n >> 16;
                return (n & 65535u) / 65535f;
            }
        }

        static float Wash(int x, int y, int sx, int sy, int maskX = -1, int maskY = -1)
        {
            int ix = x / sx, iy = y / sy;
            float fx = (x % sx) / (float)sx, fy = (y % sy) / (float)sy;
            fx = fx * fx * (3f - 2f * fx);
            fy = fy * fy * (3f - 2f * fy);
            int nextX = (ix + 1) & maskX, nextY = (iy + 1) & maskY;
            ix &= maskX; iy &= maskY;
            float a = Mathf.Lerp(Grain(ix, iy), Grain(nextX, iy), fx);
            float b = Mathf.Lerp(Grain(ix, nextY), Grain(nextX, nextY), fx);
            return Mathf.Lerp(a, b, fy);
        }

        /// <summary>Index only public landmark rectangles. No new wall or entrance is drawn.</summary>
        internal static byte[] Footprints(MapAnchor[] anchors, int w, int h)
        {
            if (anchors == null || anchors.Length == 0) return null;
            var kinds = new byte[w * h];
            foreach (var anchor in anchors)
            {
                if (anchor == null || anchor.Kind < MapBlob.AnchorKindVolcano || anchor.Kind > MapBlob.AnchorKindHall) continue;
                var r = anchor.Footprint;
                for (int y = r.Y; y < h && y < r.Y + r.H; y++)
                    for (int x = r.X; x < w && x < r.X + r.W; x++) kinds[y * w + x] = anchor.Kind;
            }
            return kinds;
        }

        /// <summary>Index only explicit public entrance and gate tiles. Never infer connecting roads.</summary>
        internal static byte[] Thresholds(MapBlob map)
        {
            if ((map.Anchors == null || map.Anchors.Length == 0) && map.Coliseum == null) return null;
            int w = map.W, h = map.H;
            var index = new byte[w * h];
            if (map.Anchors != null)
                foreach (var anchor in map.Anchors)
                {
                    if (anchor == null || anchor.Kind < MapBlob.AnchorKindVolcano || anchor.Kind > MapBlob.AnchorKindHall) continue;
                    foreach (var tile in anchor.Entrance)
                        if (tile.X < w && tile.Y < h) index[tile.Y * w + tile.X] = anchor.Kind;
                }
            if (map.Coliseum != null && map.Coliseum.Gates != null)
                foreach (var gate in map.Coliseum.Gates)
                    if (gate != null && gate.Tiles != null)
                        foreach (var tile in gate.Tiles)
                            if (tile.X < w && tile.Y < h) index[tile.Y * w + tile.X] = 6;
            return index;
        }

        /// <summary>Dry, broken threshold pigment, confined to one explicitly supplied floor tile.</summary>
        internal static Color Threshold(Color c, byte kind, int k, int col, int row)
        {
            float x = (col % k + .5f) / k, y = (row % k + .5f) / k;
            int cellX = col / k, cellY = row / k;
            float seed = Grain(cellX + 37 * kind, cellY);
            if (seed > .5f) x = 1f - x;
            float line = y - (.24f + .47f * x + (seed - .5f) * .16f);
            float width = .09f + .035f * Wash(col, row, 2, 2);
            float stroke = Mathf.Clamp01(1f - Mathf.Abs(line) / width);
            float gap = Mathf.InverseLerp(.27f, .60f, Wash(col, row, 2, 2));
            float edge = Mathf.Clamp01(1f - Mathf.Abs(y - .73f + .25f * x) / .065f);
            float a = (stroke * .38f + edge * .16f) * gap;
            return Color.Lerp(c, new Color(.78f, .66f, .46f, 1f), a);
        }

        static readonly Color[] Crests =
        {
            Color.clear, new Color(.88f,.42f,.21f), new Color(.74f,.59f,.83f),
            new Color(.62f,.75f,.32f), new Color(.58f,.84f,.96f), new Color(1f,.86f,.56f)
        };

        /// <summary>Broken ink strokes confined to the existing wall coverage in a public landmark.</summary>
        internal static Color Landmark(Color c, byte[] kinds, int w, int k, int col, int row, float coverage)
        {
            if (kinds == null) return c;
            byte kind = kinds[(row / k) * w + col / k];
            if (kind == 0) return c;
            // Each public landmark kind carries a different direction of broken pigment.
            int u, v;
            switch (kind)
            {
                case 1: u = col + row; v = row; break;
                case 2: u = col; v = row + col / 2; break;
                case 3: u = col + row / 3; v = row; break;
                case 4: u = col + (1 << 20) - row / 2; v = row; break;
                default: u = col; v = row; break;
            }
            float brush = Wash(u, v, 4 * k, k);
            float broken = Wash(col, row, 2 * k, 2 * k);
            float stroke = .19f + .40f * Mathf.InverseLerp(.31f, .82f, brush);
            stroke *= (.58f + .42f * broken) * coverage;
            c = Color.Lerp(c, Crests[kind], stroke);
            // A trace of seal pigment remains inside the existing landmark wash.
            float seal = Mathf.InverseLerp(.69f, .92f, broken) * .13f * coverage;
            return Color.Lerp(c, new Color(.72f, .24f, .16f, 1f), seal);
        }

        /// <summary>Paint only supplied terrain. Off-mode suppresses surface-only effects.</summary>
        internal static Color Ground(Color c, byte[] terrain, byte mode, int w, int k, int col, int row)
        {
            Color32 paper = Paper[((row & 127) << 8) | (col & 255)];
            float tone = (paper.g - 128) * (1f / 1750f);
            float t = tone > 0f ? tone : -tone;
            float retain = .52f * (1f - t);
            c.r = retain * c.r + .0624f + t * (tone > 0f ? .7176f : .0176f);
            c.g = retain * c.g + .0912f + t * (tone > 0f ? .5988f : .0088f);
            c.b = retain * c.b + .1344f + t * (tone > 0f ? .3756f : .0056f);
            if (terrain == null) return c;
            byte kind = terrain[(row / k) * w + col / k];
            if (mode == MapBlob.GroundTerrainOff && kind >= 4 && kind <= 7) return c;
            Color pigment;
            switch (kind)
            {
                case 1: pigment = new Color(.69f, .28f, .15f, 1f); break;
                case 2: pigment = new Color(.48f, .43f, .32f, 1f); break;
                case 3: pigment = new Color(.13f, .16f, .23f, 1f); break;
                case 4: pigment = new Color(.75f, .38f, .19f, 1f); break;
                case 5: pigment = new Color(.29f, .47f, .31f, 1f); break;
                case 6: pigment = new Color(.38f, .63f, .68f, 1f); break;
                case 7: pigment = new Color(.78f, .65f, .40f, 1f); break;
                default: return c;
            }
            return Color.Lerp(c, pigment, .19f + .10f * (paper.r / 255f));
        }

        /// <summary>Darken the floor immediately beside the existing wall contour.</summary>
        internal static Color PathEdge(Color c, float wall)
        {
            if (wall <= 0f || wall >= .6f) return c;
            float shade = Mathf.Clamp01(wall / .5f) * (1f - Mathf.Clamp01((wall - .35f) / .25f));
            return Color.Lerp(c, new Color(.055f, .075f, .13f, 1f), .30f * shade);
        }

        /// <summary>Break up the existing wall stroke without moving its contour.</summary>
        internal static float Edge(int col, int row)
        {
            return .52f + (.45f / 255f) * Paper[((row & 127) << 8) | (col & 255)].b;
        }
    }

}
