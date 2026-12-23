using System;
using Roguehalla.Net.Protocol;
using Roguehalla.Net.Ui;
using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>How far the painted ground lies below the plane the game is played on, in tiles. The plane is the top:
    /// everything is carved down from it, so whatever stands on the plane, every telegraph and every hazard edge keeps its
    /// place on screen. Lava lies in a cut channel, bog in basins of several depths, ice below the snow round it; sand and
    /// snow lie in hills whose tops touch the plane. Presentation only: no step, shot or hit reads it.</summary>
    public static class GroundDepth
    {
        public const int Texels = WindGround.Texels;
        /// <summary>Depth that one full channel stands for.</summary>
        public const float Deepest = .5f;
        /// <summary>Deepest hollow in ground people walk on.</summary>
        public const float Walked = .25f;
        /// <summary>Level of every standing water, and of ice.</summary>
        public const float Water = .10f, Ice = .13f;
        /// <summary>Tiles to each side of a lava bank that the bank channel tells apart.</summary>
        public const float BankReach = 1.5f;

        const float Middle = .40f, Steep = 1.3f;    // how GroundEdges writes a shore

        /// <summary>Two pictures of the map, <see cref="Texels"/> to a tile.</summary>
        public struct Picture
        {
            /// <summary>r, g: slope east and south for the light, around 128. b: laid down. a: carried off (WindGround).</summary>
            public Color32[] Light;
            /// <summary>r: depth of the ground or the water on it. g: tiles inside (over 128) or outside a lava bank.
            /// b: shadow the hills throw; on sand and snow, the faces that fall away from the sun. a: in the wetlands the depth of the bed, elsewhere how worked the surface is.</summary>
            public Color32[] Depth;
        }

        /// <summary>Depth in tiles at a texel of <see cref="Picture.Depth"/>.</summary>
        public static float Of(byte channel) => channel * (Deepest / 255f);

        /// <summary>A placement that is a shape of the ground itself: every snow drift (frost.drift, frost.snowbank,
        /// frost.flurry, and the second drift) and fire.ashheap. It gets a mound here and no mesh in RegionRelief.</summary>
        internal static bool Lies(RegionProps.Placement pl) => pl.Art == "frost.drift" || pl.Art == "frost.drift2" ||
            pl.Shipped && (pl.Flags & MapBlob.PropFlagLegacy) == 0 && DecorationKinds.TryGet(pl.Kind, out var kind) && kind.Name == "fire.ashheap";

        /// <param name="cover">Lava, ice, bog and ember as GroundEdges.Terrain painted them, 4 texels to a tile.</param>
        /// <param name="pits">Light and crevasse, from the same place.</param>
        /// <param name="drawn">Heights of the painted sheets: the drawn dunes and drifts are the hills.</param>
        /// <param name="banks">Shallow pools of the wetlands (GroundEdges.Banks), or null.</param>
        public static Picture Bake(MapBlob map, byte[] region, byte[] codes, float[] built, Color32[] cover, Color32[] pits, Color32[] banks, WashHeights drawn)
        {
            int w = map.W, h = map.H, tw = w * Texels, th = h * Texels, n = tw * th;
            var lift = new float[n];
            var light = WindGround.Bake(map, region, codes, built, lift);
            var firm = new bool[n];
            for (int tile = 0; tile < w * h; tile++)
            {
                if (map.Tiles[tile] == MapBlob.Floor && built[tile] <= .99f && (codes == null || codes[tile] == 0) &&
                    region[tile] != (byte)RegionId.Coliseum && region[tile] != (byte)RegionId.None) continue;
                for (int row = tile / w * Texels * tw + tile % w * Texels, j = 0; j < Texels; j++, row += tw)
                    for (int i = 0; i < Texels; i++) firm[row + i] = true;
            }
            foreach (var anchor in map.Anchors ?? Array.Empty<MapAnchor>())
            {
                var box = anchor.Footprint;
                for (int y = Mathf.Max(0, box.Y * Texels); y < Mathf.Min(th, (box.Y + box.H) * Texels); y++)
                for (int x = Mathf.Max(0, box.X * Texels); x < Mathf.Min(tw, (box.X + box.W) * Texels); x++) firm[y * tw + x] = true;
            }
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                byte own = region[y * w + x];
                if ((x + 1 == w || region[y * w + x + 1] == own) && (y + 1 == h || region[(y + 1) * w + x] == own)) continue;
                for (int j = 0; j < Texels * 2; j++)
                for (int i = 0; i < Texels * 2; i++)
                    if (y * Texels + j < th && x * Texels + i < tw) firm[(y * Texels + j) * tw + x * Texels + i] = true;
            }
            var solid = Away(firm, tw, th);
            var lava = Inside(cover, 0, tw, th); var ice = Inside(cover, 1, tw, th); var bog = Inside(cover, 2, tw, th);
            var pit = pits == null ? null : Inside(pits, 1, tw, th);

            var down = new float[n]; var bed = new float[n]; var tall = new float[n];
            var rays = new Vector2[7];
            for (int r = 0; r < rays.Length; r++) { var sky = new AtmosphereParams(); WorldSun.Place(ref sky, (RegionId)r); rays[r] = WorldSun.RayOf(sky.SunBearing, sky.SunReach); }
            Hills(region, w, tw, th, drawn, rays, out var hills, out var faces);
            var paths = Paths(map, region);
            var mound = new float[n]; var moat = new float[n];
            Heap(map, region, mound, moat);
            for (int y = 0; y < th; y++)
            for (int x = 0; x < tw; x++)
            {
                int i = y * tw + x, tile = y / Texels * w + x / Texels;
                var p = new Vector2((x + .5f) / Texels, (y + .5f) / Texels);
                // The ground sinks away from walls, paving and borders, sooner here and later there, never along a ruled line.
                float shy = 1.9f * WindGround.Noise(p.x * .30f + 50, p.y * .30f) * (1 - .8f * moat[i]);
                float open = Smooth(.27f + .4f * shy, Mathf.Lerp(1.3f, .75f, moat[i]) + 1.3f * shy, solid[i]), deep = 0, work = 0, lit = 5;
                switch ((RegionId)region[tile])
                {
                    case RegionId.Holy:
                    {
                        open = Smooth(.2f, 3.6f + 2.4f * shy, solid[i] + .6f * (shy - 1)) * Smooth(.27f, .8f, solid[i]);
                        // Great dunes here, low ones there, and flat sand over a third of the land.
                        work = open * Swell(p, 0);
                        deep = Walked * (1 - Mathf.Lerp(.42f, hills[i], work)) * open; lit = 5.6f;
                        break;
                    }
                    case RegionId.Frost:
                    {
                        work = open * Mathf.Lerp(.55f, 1, Swell(p, 40)) * (1 - moat[i]);
                        float tail = Mathf.Clamp01(lift[i] / WindGround.DriftTop);
                        float top = Mathf.Max(Mathf.Lerp(.45f, hills[i], work) * (1 - .5f * moat[i]), Mathf.Max(mound[i], tail));
                        deep = .23f * (1 - top) * open; lit = 9f;
                        light[i].b = (byte)(255 * Mathf.Clamp01(Mathf.Max(mound[i], tail) * open));
                        break;
                    }
                    case RegionId.Fire:
                    {
                        // Old flows lie over each other: each ends in a low lobed front.
                        float flow = WindGround.Noise(p.x * .105f + 21, p.y * .105f + 8) * .72f + WindGround.Noise(p.x * .31f, p.y * .31f + 40) * .28f;
                        float step = flow * 6.5f, on = step - Mathf.Floor(step);
                        float shelf = (Mathf.Floor(step) + Smooth(.0f, .16f, on) * .8f + .2f * on) / 6.5f;
                        open = Smooth(.27f, 2.4f + 1.6f * shy, solid[i]);
                        shelf = Mathf.Max(shelf * (1 - .45f * moat[i]), .83f * mound[i]);
                        deep = .20f * Mathf.Clamp01(1.45f - 1.75f * shelf) * open * (1 - .8f * light[i].b / 255f); lit = 6f;
                        work = open * Smooth(.40f, .56f, WindGround.Noise(p.x * .13f + 77, p.y * .13f + 31));
                        break;
                    }
                    case RegionId.Sentenced:
                    {
                        float furrow = light[i].a / 255f, trod = 0;
                        foreach (var path in paths) if (path.Zone == region[tile]) trod = Mathf.Max(trod, path.At(p));
                        float sag = Smooth(.40f, .85f, WindGround.Noise(p.x * .17f + 13, p.y * .17f + 90));
                        deep = Mathf.Max(.085f * furrow * (1 - trod), Mathf.Max(.075f * trod, .06f * sag)) * open; lit = 4.2f;
                        work = trod * open;
                        break;
                    }
                    case RegionId.Plague:
                    {
                        float hag = WindGround.Noise(p.x * .34f + 3, p.y * .30f + 7) * .62f + WindGround.Noise(p.x * .95f, p.y * .95f + 60) * .38f;
                        deep = .092f * Smooth(.62f, .34f, hag) * open; lit = 6f;
                        bed[i] = deep;
                        float pool = banks == null ? 0 : banks[i].b / 255f;
                        if (pool > .02f) bed[i] = Mathf.Max(deep, Mathf.Lerp(deep, .012f + .185f * (.7f * WindGround.Noise(p.x * .42f + 6, p.y * .42f) + .3f * WindGround.Noise(p.x * 1.2f, p.y * 1.2f + 8)), Smooth(.30f, .72f, pool) * Smooth(.36f, .8f, solid[i])));
                        break;
                    }
                }
                if ((RegionId)region[tile] == RegionId.Plague && bog[i] > -2)
                {
                    // Moss on the bank of a bog: a wide cushion here, a narrow one there, bare mud between.
                    float grown = WindGround.Noise(p.x * .37f + 61, p.y * .37f + 23) * .6f + WindGround.Noise(p.x * 1.05f + 4, p.y * 1.05f + 37) * .4f;
                    float broad = 1.5f * Smooth(.36f, .72f, grown);
                    light[i].b = (byte)(255 * Smooth(.36f, .50f, grown) * Smooth(broad + .25f, .3f * broad, -bog[i]));
                }
                if (lava[i] > -.1f) deep = 0;
                if (ice[i] > 0) { deep = Mathf.Max(deep, Ice * Smooth(0, .20f, ice[i])); work = 0; lit = 2; }
                if (pit != null && pit[i] > 0) { deep = Mathf.Max(deep, .48f * Smooth(0, .26f, pit[i])); lit = 0; }
                if (bog[i] > 0) { bed[i] = Bed(p, bog[i]); lit = 6; }
                else if ((RegionId)region[tile] != RegionId.Plague) bed[i] = Deepest * work;
                if (bed[i] > deep && (bog[i] > 0 || (RegionId)region[tile] == RegionId.Plague)) deep = Mathf.Min(bed[i], Mathf.Max(deep, Water));
                down[i] = deep; tall[i] = -deep * lit;
            }

            // Each region's ray toward its sun, in texels, at the heights where the bank is looked for.
            const int Looks = 8;
            var east = new int[rays.Length * Looks]; var south = new int[east.Length]; var above = new float[Looks];
            float look = .16f;
            for (int k = 0; k < Looks; k++, look += .19f)
            {
                above[k] = look;
                for (int r = 0; r < rays.Length; r++) { east[r * Looks + k] = Mathf.RoundToInt(-rays[r].x * look * Texels); south[r * Looks + k] = Mathf.RoundToInt(-rays[r].y * look * Texels); }
            }
            var depth = new Color32[n];
            for (int y = 0; y < th; y++)
            for (int x = 0; x < tw; x++)
            {
                int i = y * tw + x, e = x + 1 < tw ? i + 1 : i, l = x > 0 ? i - 1 : i, s = y + 1 < th ? i + tw : i, u = y > 0 ? i - tw : i;
                int tile = y / Texels * w + x / Texels, sky = Math.Min(6, (int)region[tile]) * Looks;
                var zone = (RegionId)region[tile];
                float hidden = 0;
                bool drawnFace = faces != null && (zone == RegionId.Holy || zone == RegionId.Frost);
                if (down[i] > .004f && !(drawnFace && light[i].b <= 40))
                {
                    float faint = zone switch { RegionId.Holy => .8f, RegionId.Fire => .55f, RegionId.Sentenced => .7f, _ => 1f };
                    // Nothing stands above the plane, so a ray higher than this hollow is deep passes over everything.
                    for (int k = 0; k < Looks && above[k] < -tall[i]; k++)
                    {
                        int fx = x + east[sky + k], fy = y + south[sky + k];
                        if (fx < 0 || fy < 0 || fx >= tw || fy >= th) break;
                        float over = (tall[fy * tw + fx] - tall[i] - above[k]) * 3.2f;
                        if (over > 0) hidden = Math.Max(hidden, faint * (over < 1 ? over : 1));
                    }
                }
                if (drawnFace) hidden = Mathf.Max(hidden, faces[i] * bed[i] / Deepest);
                light[i].r = tall[e] == tall[l] ? (byte)128 : Slope(tall[e] - tall[l]); light[i].g = tall[s] == tall[u] ? (byte)128 : Slope(tall[s] - tall[u]);
                depth[i] = new Color32(down[i] == 0 ? (byte)0 : Unit(down[i] / Deepest), lava[i] <= -BankReach ? (byte)0 : Unit(.5f + lava[i] / (2 * BankReach)),
                    hidden == 0 ? (byte)0 : Unit(hidden), bed[i] == 0 ? (byte)0 : Unit(bed[i] / Deepest));
            }
            return new Picture { Light = light, Depth = depth };
        }

        // The drawn hills of the sand and the snow, and the faces of them that fall away from the sun. A face hangs on a
        // crest and runs along it; a dark patch that does neither would read as a stain and is left out.
        const float Fall = .020f;
        // The sheet's hills are no finer than two texels to a tile, so they are worked out on that grid and spread.
        const int Coarse = 2;

        static void Hills(byte[] region, int w, int fullW, int fullH, WashHeights drawn, Vector2[] rays, out float[] hills, out float[] faces)
        {
            int tw = fullW * Coarse / Texels, th = fullH * Coarse / Texels, n = tw * th; hills = null; faces = null;
            var kind = new byte[n]; bool any = false;
            for (int i = 0; i < n; i++)
            {
                var own = (RegionId)region[i / tw / Coarse * w + i % tw / Coarse];
                kind[i] = own == RegionId.Holy ? (byte)WashHeights.Sand : own == RegionId.Frost ? (byte)WashHeights.Snow : (byte)0; any |= kind[i] != 0;
            }
            if (!any) return;
            hills = new float[n]; faces = new float[n]; var steep = new float[n];
            var sand = -.75f * rays[(int)RegionId.Holy].normalized; var snow = -.75f * rays[(int)RegionId.Frost].normalized;
            for (int i = 0; i < n; i++)
                if (kind[i] != 0) hills[i] = drawn.Drawn(kind[i], (i % tw + .5f) / Coarse, (i / tw + .5f) / Coarse, kind[i] == WashHeights.Sand ? sand : snow, out steep[i]);
            hills = Comb(hills, kind, tw, th);
            // A face is a band. Where the dark spreads wider than a stride it is a hollow, and what is left of it is judged alone.
            var off = new bool[n]; for (int i = 0; i < n; i++) off[i] = kind[i] != WashHeights.Sand || steep[i] < Fall;
            var within = Away(off, tw, th, Coarse); bool wide = false;
            for (int i = 0; i < n; i++) { off[i] = within[i] > .80f; wide |= off[i]; }
            if (wide) { within = Away(off, tw, th, Coarse); for (int i = 0; i < n; i++) if (kind[i] == WashHeights.Sand && within[i] < 1.2f) steep[i] = 0; }
            var seen = new bool[n]; var patch = new System.Collections.Generic.List<int>();
            for (int from = 0; from < n; from++)
            {
                if (seen[from] || steep[from] < Fall) continue;
                patch.Clear(); patch.Add(from); seen[from] = true;
                int x0 = tw, x1 = 0, y0 = th, y1 = 0; float crest = 0;
                for (int k = 0; k < patch.Count; k++)
                {
                    int i = patch[k], x = i % tw, y = i / tw; x0 = Math.Min(x0, x); x1 = Math.Max(x1, x); y0 = Math.Min(y0, y); y1 = Math.Max(y1, y);
                    crest = Mathf.Max(crest, Above(hills, tw, th, x, y, kind[i] == WashHeights.Sand ? sand : snow));
                    if (x > 0) Join(i - 1); if (x + 1 < tw) Join(i + 1); if (y > 0) Join(i - tw); if (y + 1 < th) Join(i + tw);
                }
                float longest = new Vector2(x1 - x0 + 1, y1 - y0 + 1).magnitude / Coarse;
                float slim = longest * longest * Coarse * Coarse / patch.Count;
                float keep = Smooth(2.6f, 4.2f, longest) * Smooth(2.6f, 5f, slim) * Smooth(.55f, .80f, crest);
                if (keep > 0) foreach (int i in patch) faces[i] = keep * Smooth(.38f, .66f, Above(hills, tw, th, i % tw, i / tw, kind[i] == WashHeights.Sand ? sand : snow));
            }
            faces = Spread(Soften(faces, tw, th), tw, th); hills = Spread(hills, tw, th);
            void Join(int i) { if (!seen[i] && steep[i] >= Fall) { seen[i] = true; patch.Add(i); } }
        }

        // Sand runs out thin: each dune is drawn out along its own crest, so no lobe ends in a round lump.
        static float[] Comb(float[] of, byte[] kind, int w, int h)
        {
            int n = of.Length; var xx = new float[n]; var xy = new float[n]; var yy = new float[n]; var to = (float[])of.Clone();
            for (int y = 1; y + 1 < h; y++)
            for (int x = 1; x + 1 < w; x++)
            {
                int i = y * w + x; if (kind[i] != WashHeights.Sand) continue;
                float gx = of[i + 1] - of[i - 1], gy = of[i + w] - of[i - w]; xx[i] = gx * gx; xy[i] = gx * gy; yy[i] = gy * gy;
            }
            for (int k = 0; k < 2; k++) { xx = Soften(xx, w, h); xy = Soften(xy, w, h); yy = Soften(yy, w, h); }
            var along = new Vector2[n];
            for (int i = 0; i < n; i++)
                if (kind[i] == WashHeights.Sand) { float turn = .5f * Mathf.Atan2(2 * xy[i], xx[i] - yy[i]); along[i] = new Vector2(-Mathf.Sin(turn), Mathf.Cos(turn)); }
            for (int i = 0; i < n; i++)
            {
                if (kind[i] != WashHeights.Sand) continue;
                float sum = of[i], all = 1;
                for (int end = -1; end <= 1; end += 2)
                {
                    var p = new Vector2(i % w, i / w); var way = along[i] * end; float weight = 1;
                    for (int step = 0; step < 4; step++)
                    {
                        p += way * 1.1f; int x = Mathf.RoundToInt(p.x), y = Mathf.RoundToInt(p.y);
                        if (x < 0 || y < 0 || x >= w || y >= h || kind[y * w + x] != WashHeights.Sand) break;
                        weight *= .82f; sum += of[y * w + x] * weight; all += weight;
                        var next = along[y * w + x]; way = Vector2.Dot(next, way) < 0 ? -next : next;
                    }
                }
                to[i] = sum / all;
            }
            return to;
        }

        // Highest ground on the way to the sun, two steps of it.
        static float Above(float[] hills, int w, int h, int x, int y, Vector2 step)
        {
            float top = 0;
            for (int k = 0; k <= 2; k++) top = Mathf.Max(top, hills[Mathf.Clamp(Mathf.RoundToInt(y + step.y * Coarse * k), 0, h - 1) * w + Mathf.Clamp(Mathf.RoundToInt(x + step.x * Coarse * k), 0, w - 1)]);
            return top;
        }

        static float[] Soften(float[] of, int w, int h)
        {
            var to = new float[of.Length];
            for (int y = 1; y + 1 < h; y++)
            for (int x = 1; x + 1 < w; x++)
            {
                int i = y * w + x;
                to[i] = .25f * of[i] + .125f * (of[i - 1] + of[i + 1] + of[i - w] + of[i + w]) + .0625f * (of[i - w - 1] + of[i - w + 1] + of[i + w - 1] + of[i + w + 1]);
            }
            return to;
        }

        static float[] Spread(float[] of, int w, int h)
        {
            const int by = Texels / Coarse; var to = new float[of.Length * by * by];
            for (int y = 0; y < h * by; y++)
            {
                float v = Mathf.Max(0, (y + .5f) / by - .5f); int y0 = (int)v, y1 = Mathf.Min(h - 1, y0 + 1); v -= y0;
                for (int x = 0; x < w * by; x++)
                {
                    float u = Mathf.Max(0, (x + .5f) / by - .5f); int x0 = (int)u, x1 = Mathf.Min(w - 1, x0 + 1); u -= x0;
                    float a = of[y0 * w + x0], b = of[y1 * w + x0];
                    a += (of[y0 * w + x1] - a) * u; b += (of[y1 * w + x1] - b) * u; to[y * w * by + x] = a + (b - a) * v;
                }
            }
            return to;
        }

        // How much of the drawn hill stands up at a place.
        static float Swell(Vector2 p, float away) => .10f + .90f * Smooth(.36f, .60f, .75f * WindGround.Noise(p.x * .075f + 3 + away, p.y * .075f + 71) + .25f * WindGround.Noise(p.x * .21f, p.y * .21f + 9 + away));

        // The floor of a bog: a shelf where the mud shows, a middle and black holes, with tussocks between them.
        static float Bed(Vector2 p, float within)
        {
            float wide = WindGround.Noise(p.x * .26f + 9, p.y * .33f + 51), fine = WindGround.Noise(p.x * .8f + 2, p.y * .8f + 14);
            float place = wide * .74f + fine * .26f + .20f * (Mathf.Clamp01(within / 2.2f) - .5f);
            float bed = .145f + .13f * Smooth(.36f, .46f, place) + .19f * Smooth(.54f, .63f, place);
            // Tussocks stand in the shallows, a stride from the bank, where they cannot be taken for the shore.
            var c = new Vector2(Mathf.Floor(p.x / 1.35f), Mathf.Floor(p.y / 1.35f));
            for (int j = -1; j <= 1; j++)
            for (int i = -1; i <= 1; i++)
            {
                int cx = (int)c.x + i, cy = (int)c.y + j;
                if (WindGround.Hash(cx, cy + 300) > .42f) continue;
                var at = new Vector2(cx + .25f + .5f * WindGround.Hash(cx, cy), cy + .25f + .5f * WindGround.Hash(cx + 70, cy)) * 1.35f;
                float size = .24f + .22f * WindGround.Hash(cx, cy + 90);
                float knoll = 1 - Smooth(.45f * size, 1.25f * size, Vector2.Distance(p, at) * (1 + .5f * (fine - .5f)));
                bed = Mathf.Lerp(bed, .015f, knoll * Smooth(.62f, .40f, place) * Smooth(.45f, .75f, within));
            }
            return bed * Smooth(0, .22f, within);
        }

        // Wind-laid heaps: blunt toward the wind, a tail away from it. Neighbours of a group run together into one drift,
        // and the ground round them is scooped, so the plane stays the top.
        static void Heap(MapBlob map, byte[] region, float[] mound, float[] moat)
        {
            int w = map.W, h = map.H, tw = w * Texels, th = h * Texels;
            foreach (var pl in RegionProps.Scatter(map))
            {
                if (!Lies(pl) || (uint)pl.Tx >= (uint)w || (uint)pl.Ty >= (uint)h) continue;
                var zone = (RegionId)region[pl.Ty * w + pl.Tx];
                if (zone != RegionId.Frost && zone != RegionId.Fire) continue;
                var way = WindGround.Way(map, zone); var side = new Vector2(-way.y, way.x);
                float grow = 1.22f * Mathf.Clamp(pl.Scale, .75f, 1.35f) * (zone == RegionId.Fire ? .8f : 1f) * (.88f + .3f * WindGround.Hash(pl.Tx, pl.Ty + 17));
                float bend = .5f * (WindGround.Hash(pl.Tx + 5, pl.Ty) - .5f);
                const float reach = 3.4f;
                for (int y = Mathf.Max(0, (int)((pl.Y - reach) * Texels)); y < Mathf.Min(th, (int)((pl.Y + reach) * Texels)); y++)
                for (int x = Mathf.Max(0, (int)((pl.X - reach) * Texels)); x < Mathf.Min(tw, (int)((pl.X + reach) * Texels)); x++)
                {
                    var d = new Vector2((x + .5f) / Texels - pl.X, (y + .5f) / Texels - pl.Y) / grow;
                    float u = Vector2.Dot(d, way) + .25f, v = Vector2.Dot(d, side); v -= bend * u * u * .35f;
                    float far = u < 0 ? new Vector2(u / .62f, v / .66f).magnitude : new Vector2(u / 1.65f, v / Mathf.Lerp(.66f, .30f, Mathf.Clamp01(u / 1.6f))).magnitude;
                    int i = y * tw + x;
                    float up = 1 - Smooth(.16f, 1.12f, far), dug = 1 - Smooth(.70f, 1.9f, far);
                    mound[i] = 1 - (1 - mound[i]) * (1 - up);
                    if (dug > moat[i]) moat[i] = dug;
                }
            }
        }

        // A lane trodden from the middle of the map to the door of a landmark.
        struct Path
        {
            const int Pieces = 12;
            // Past this from the box round the lane nothing is trodden, however its edge wanders.
            const float Out = 3.1f;
            internal byte Zone; readonly Vector2[] _at; readonly Vector2 _low, _high;
            internal Path(byte zone, Vector2 a, Vector2 b, Vector2 c)
            {
                Zone = zone; _at = new Vector2[Pieces + 1];
                for (int k = 0; k <= Pieces; k++) { float t = k / (float)Pieces; _at[k] = Vector2.Lerp(Vector2.Lerp(a, b, t), Vector2.Lerp(b, c, t), t); }
                _low = _high = _at[0];
                foreach (var point in _at) { _low = Vector2.Min(_low, point); _high = Vector2.Max(_high, point); }
            }
            internal float At(Vector2 p)
            {
                if (p.x < _low.x - Out || p.y < _low.y - Out || p.x > _high.x + Out || p.y > _high.y + Out) return 0;
                float best = 99;
                for (int k = 0; k < Pieces; k++) { var a = _at[k]; var d = _at[k + 1] - a; best = Mathf.Min(best, (a + d * Mathf.Clamp01(Vector2.Dot(p - a, d) / Mathf.Max(.01f, d.sqrMagnitude)) - p).magnitude); }
                best += 1.1f * (WindGround.Noise(p.x * .4f, p.y * .4f + 5) - .5f);
                return Smooth(2.5f, 1.0f, best);
            }
        }

        static Path[] Paths(MapBlob map, byte[] region)
        {
            var found = new System.Collections.Generic.List<Path>();
            foreach (var anchor in map.Anchors ?? Array.Empty<MapAnchor>())
            {
                if (anchor.Zone != (byte)RegionId.Sentenced) continue;
                float turn = anchor.Front * Mathf.PI / 8;
                var box = anchor.Footprint; var middle = new Vector2(box.X + box.W * .5f, box.Y + box.H * .5f);
                var way = new Vector2(Mathf.Cos(turn), Mathf.Sin(turn)); var door = middle + way * (.5f * Mathf.Max(box.W, box.H));
                var arena = new Vector2(map.W * .5f, map.H * .5f);
                found.Add(new Path(anchor.Zone, door, door + way * 14, arena));
            }
            return found.ToArray();
        }

        // Tiles to the nearest marked texel (a chamfer walk, 8% long at worst). Tiles not in `near` are passed over.
        static float[] Away(bool[] marked, int w, int h, int per = Texels, bool[] near = null)
        {
            float side = 1f / per, slant = side * 1.41421f, other;
            var to = new float[marked.Length];
            for (int i = 0; i < to.Length; i++) to[i] = marked[i] ? 0 : 99;
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                if (near != null && !near[y / per * (w / per) + x / per]) { x += per - 1; continue; }
                int i = y * w + x; float d = to[i]; if (d == 0) continue;
                if (x > 0 && (other = to[i - 1] + side) < d) d = other;
                if (y > 0)
                {
                    if ((other = to[i - w] + side) < d) d = other;
                    if (x > 0 && (other = to[i - w - 1] + slant) < d) d = other;
                    if (x + 1 < w && (other = to[i - w + 1] + slant) < d) d = other;
                }
                to[i] = d;
            }
            for (int y = h - 1; y >= 0; y--)
            for (int x = w - 1; x >= 0; x--)
            {
                if (near != null && !near[y / per * (w / per) + x / per]) { x -= per - 1; continue; }
                int i = y * w + x; float d = to[i]; if (d == 0) continue;
                if (x + 1 < w && (other = to[i + 1] + side) < d) d = other;
                if (y + 1 < h)
                {
                    if ((other = to[i + w] + side) < d) d = other;
                    if (x > 0 && (other = to[i + w - 1] + slant) < d) d = other;
                    if (x + 1 < w && (other = to[i + w + 1] + slant) < d) d = other;
                }
                to[i] = d;
            }
            return to;
        }

        // Tiles inside a painted shore, negative outside it. Between full and no cover the paint itself is the ruler.
        // Nothing reads how far outside a shore a place lies beyond two tiles, so only tiles near some cover are walked.
        static float[] Inside(Color32[] cover, int channel, int w, int h)
        {
            const int Margin = 3;
            var some = new bool[cover.Length]; var less = new bool[cover.Length]; var to = new float[cover.Length];
            int across = w / Texels, down = h / Texels; var near = new bool[across * down]; var done = new bool[near.Length];
            for (int i = 0; i < cover.Length; i++)
            {
                byte c = channel == 0 ? cover[i].r : channel == 1 ? cover[i].g : cover[i].b; some[i] = c > 0; less[i] = c < 255; to[i] = c / 255f;
                if (c == 0) continue;
                int x = i % w / Texels, y = i / w / Texels;
                if (done[y * across + x]) continue;
                done[y * across + x] = true;
                for (int v = Mathf.Max(0, y - Margin); v <= Mathf.Min(down - 1, y + Margin); v++)
                for (int u = Mathf.Max(0, x - Margin); u <= Mathf.Min(across - 1, x + Margin); u++) near[v * across + u] = true;
            }
            var outside = Away(some, w, h, Texels, near); var inside = Away(less, w, h, Texels, near);
            for (int i = 0; i < to.Length; i++)
                to[i] = !some[i] ? -Middle / Steep - outside[i] : !less[i] ? (1 - Middle) / Steep + inside[i] : (to[i] - Middle) / Steep;
            return to;
        }

        static float Smooth(float a, float b, float x) { x = Mathf.Clamp01((x - a) / (b - a)); return x * x * (3 - 2 * x); }
        static byte Slope(float over) => (byte)Mathf.Clamp(Mathf.RoundToInt(128 + 127 * Mathf.Clamp(over * Texels * .5f / WindGround.Steepest, -1, 1)), 0, 255);
        static byte Unit(float x) => (byte)(255 * Mathf.Clamp01(x) + .5f);
    }
}
