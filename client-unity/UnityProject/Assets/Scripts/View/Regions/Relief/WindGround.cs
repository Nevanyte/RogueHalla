using System;
using Roguehalla.Net.Protocol;
using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>What the wind and the plough did to open ground: dunes and drifts of sand, snow behind rocks, bare ground
    /// in front of them, ash tails and old furrows. One wind per region, taken from the way its landmark faces, so
    /// everything loose in a region leans the same way. Paint only: nothing here stops a step or a shot.</summary>
    public static class WindGround
    {
        public const int Texels = 4;
        /// <summary>Steepest slope the picture can hold (rise over run).</summary>
        public const float Steepest = .8f;
        /// <summary>Height of a full dune and a full drift, before the light exaggerates it.</summary>
        internal const float DuneTop = 1.75f, DriftTop = 1.3f;
        const int DefaultFront = 4;

        /// <summary>The DIR16 step the wind blows toward. rh-sim's wind_dir16 is the same rule.</summary>
        public static int Dir16(int front, RegionId region)
        {
            int turn = region switch { RegionId.Fire => 3, RegionId.Sentenced => 14, RegionId.Plague => 1, RegionId.Frost => 15, RegionId.Holy => 2, _ => 0 };
            return (front + turn) & 15;
        }

        public static Vector2 Way(MapBlob map, RegionId region)
        {
            int front = DefaultFront;
            foreach (var anchor in map.Anchors ?? Array.Empty<MapAnchor>())
                if (anchor.Zone == (byte)region) { front = anchor.Front; break; }
            return Step(Dir16(front, region));
        }

        static Vector2 Step(int dir) => new Vector2(Mathf.Cos(dir * Mathf.PI / 8), Mathf.Sin(dir * Mathf.PI / 8));

        /// <summary>R, G: slope east and south around 128. B: how much was laid down. A: how much was carried off.
        /// With <paramref name="lifts"/> the heights are handed back instead and R, G are left flat: GroundDepth lights
        /// the ground as carved.</summary>
        public static Color32[] Bake(MapBlob map, byte[] region, byte[] codes, float[] built, float[] lifts = null)
        {
            int w = map.W, h = map.H, tw = w * Texels, th = h * Texels;
            var wind = new Vector2[7];
            for (int i = 1; i < 6; i++) wind[i] = Way(map, (RegionId)i);
            var height = new float[tw * th]; var laid = new float[height.Length]; var bare = new float[height.Length];
            var land = new Ground(map, region, codes, built);
            for (int y = 0; y < th; y++)
            for (int x = 0; x < tw; x++)
            {
                var p = new Vector2((x + .5f) / Texels, (y + .5f) / Texels);
                int tile = (y / Texels) * w + x / Texels, i = y * tw + x;
                var zone = (RegionId)region[tile];
                if (zone == RegionId.None || zone == RegionId.Plague || zone == RegionId.Coliseum || land.At(x, y) > .5f) continue;
                float keep = land.Within(p);
                if (keep <= 0) continue;
                var way = wind[(int)zone];
                var side = new Vector2(-way.y, way.x);
                float u = Vector2.Dot(p, way), v = Vector2.Dot(p, side);
                float lift = 0, more = 0, less = 0;
                switch (zone)
                {
                    case RegionId.Holy:
                    {
                        float room = Mathf.Clamp01(1 - 1.25f * land.Crowd(p));
                        // GroundDepth takes its dunes from the painted sand and wants only what lies behind the rocks.
                        lift = lifts != null ? 0 : Dune(u, v, out more) * room;
                        more *= room;
                        float tail = Lee(land, p, way, side, 4.2f);
                        lift = Mathf.Max(lift, .8f * tail); more = Mathf.Max(more, tail);
                        less = Scour(land, p, way);
                        break;
                    }
                    case RegionId.Frost:
                    {
                        float tail = Lee(land, p, way, side, 7.5f);
                        // Between the rocks the wind only combs the snow into long low backs.
                        lift = 1.05f * tail;
                        more = tail;
                        less = Scour(land, p, way);
                        break;
                    }
                    case RegionId.Fire:
                        more = .8f * Lee(land, p, way, side, 5f);
                        lift = .4f * more;
                        break;
                    case RegionId.Sentenced:
                        lift = Furrow(p, way, out less) * Mathf.Clamp01(1 - 1.6f * land.Crowd(p));
                        less *= Mathf.Clamp01(1 - 1.6f * land.Crowd(p));
                        break;
                }
                if (lifts != null) lifts[i] = lift;
                height[i] = lift * keep; laid[i] = more * keep; bare[i] = less * keep;
            }
            var pixels = new Color32[height.Length];
            for (int y = 0; y < th; y++)
            for (int x = 0; x < tw; x++)
            {
                int i = y * tw + x, e = x + 1 < tw ? i + 1 : i, l = x > 0 ? i - 1 : i, s = y + 1 < th ? i + tw : i, n = y > 0 ? i - tw : i;
                byte east = 128, south = 128;
                if (lifts == null) { east = Slope(height[e] - height[l]); south = Slope(height[s] - height[n]); }
                pixels[i] = new Color32(east, south, laid[i] == 0 ? (byte)0 : Unit(laid[i]), bare[i] == 0 ? (byte)0 : Unit(bare[i]));
            }
            return pixels;
        }

        static byte Slope(float over) => (byte)Mathf.Clamp(Mathf.RoundToInt(128 + 127 * Mathf.Clamp(over * Texels * .5f / Steepest, -1, 1)), 0, 255);
        static byte Unit(float x) => (byte)(255 * Mathf.Clamp01(x) + .5f);

        // Crescents: a long back toward the wind, a short steep face away from it. Where a dune is low its crest has
        // travelled further, so both ends of every dune point downwind.
        static float Dune(float u, float v, out float cover)
        {
            const float Apart = 11.5f, Crest = .80f;
            float field = Smooth(.33f, .56f, Noise(u * .031f + 3, v * .031f + 71));
            float body = Smooth(.22f, .72f, Noise(u * .045f + 17, v * .092f));
            float at = u / Apart + .85f * (Noise(v * .062f + 11, u * .02f) - .5f) - .34f * (1 - body);
            float s = at - Mathf.Floor(at);
            float rise = s < Crest ? Mathf.SmoothStep(0, 1, s / Crest) * .55f + .45f * s / Crest : 1 - Mathf.SmoothStep(0, 1, (s - Crest) / (1 - Crest));
            cover = field * body * Smooth(.05f, .6f, rise);
            return DuneTop * field * body * rise;
        }

        // Loose stuff settles behind an obstacle in a streak that narrows downwind.
        static float Lee(Ground land, Vector2 p, Vector2 way, Vector2 side, float reach)
        {
            float best = 0;
            if (land.Clear(p, reach)) return best;
            for (float d = .35f; d < reach; d += .45f)
            {
                float ux = p.x - way.x * d, uy = p.y - way.y * d, sx = side.x * .13f * d, sy = side.y * .13f * d;
                float shade = land.Near(ux + sx, uy + sy);
                if (shade <= 0) continue;
                shade = Mathf.Min(shade, land.Near(ux - sx, uy - sy));
                if (shade <= 0) continue;
                float near = 1 - d / reach;
                best = Mathf.Max(best, shade * near * near * (3 - 2 * near));
            }
            return best;
        }

        static float Scour(Ground land, Vector2 p, Vector2 way)
        {
            float best = 0;
            if (land.Clear(p, 2f)) return best;
            for (float d = .3f; d < 2f; d += .35f) best = Mathf.Max(best, land.Near(p.x + way.x * d, p.y + way.y * d) * (1 - d / 2f));
            return best;
        }

        // Fields ploughed for generations: plots of long ridges bent like a drawn-out S, each plot its own way round.
        static float Furrow(Vector2 p, Vector2 way, out float trough)
        {
            float u = Vector2.Dot(p, way), v = -p.x * way.y + p.y * way.x;
            float bend = 1.7f * (Noise(u * .06f, v * .06f + 23) - .5f);
            int across = Mathf.FloorToInt((v + 3 * bend) / 15f);
            float head = (u + 41 * Hash(across, 7) + 2 * bend) / 23f; int along = Mathf.FloorToInt(head);
            float edge = Mathf.Min(Mathf.Repeat((v + 3 * bend) / 15f, 1) * 15, 15 - Mathf.Repeat((v + 3 * bend) / 15f, 1) * 15);
            float end = Mathf.Min(Mathf.Repeat(head, 1) * 23, 23 - Mathf.Repeat(head, 1) * 23);
            float worked = Hash(across, along + 50) < .72f ? Smooth(.5f, 2.2f, Mathf.Min(edge, end)) : 0;
            worked *= Smooth(.20f, .52f, Noise(p.x * .11f + 60, p.y * .11f));
            float along1 = Mathf.Repeat(head, 1) - .5f, wave = v + 9f * along1 * along1 * along1 + 2.2f * bend;
            float ridge = .5f + .5f * Mathf.Cos(wave * 2 * Mathf.PI / 1.55f);
            trough = worked * (1 - ridge);
            return .24f * worked * ridge;
        }

        static float Smooth(float a, float b, float x) { x = Mathf.Clamp01((x - a) / (b - a)); return x * x * (3 - 2 * x); }

        internal static float Hash(int x, int y)
        {
            unchecked
            {
                uint n = (uint)x * 374761393u + (uint)y * 668265263u; n = (n ^ (n >> 13)) * 1274126177u;
                return ((n ^ (n >> 16)) & 0xffff) / 65535f;
            }
        }

        // Value noise over Hash. Written out flat: the bakes ask for it millions of times.
        internal static float Noise(float x, float y)
        {
            int ix = (int)x, iy = (int)y; if (ix > x) ix--; if (iy > y) iy--;
            float fx = x - ix, fy = y - iy;
            fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
            unchecked
            {
                uint west = (uint)ix * 374761393u, north = (uint)iy * 668265263u, east = west + 374761393u, south = north + 668265263u;
                uint a = west + north, b = east + north, c = west + south, d = east + south;
                a = (a ^ (a >> 13)) * 1274126177u; b = (b ^ (b >> 13)) * 1274126177u; c = (c ^ (c >> 13)) * 1274126177u; d = (d ^ (d >> 13)) * 1274126177u;
                float nw = ((a ^ (a >> 16)) & 0xffff) / 65535f, ne = ((b ^ (b >> 16)) & 0xffff) / 65535f;
                float sw = ((c ^ (c >> 16)) & 0xffff) / 65535f, se = ((d ^ (d >> 16)) & 0xffff) / 65535f;
                float top = nw + (ne - nw) * fx;
                return top + (sw + (se - sw) * fx - top) * fy;
            }
        }

        sealed class Ground
        {
            readonly int _w, _h, _fw, _fh; readonly byte[] _region; readonly float[] _rock, _crowd, _fine, _keep; readonly int[] _far, _inner;
            internal Ground(MapBlob map, byte[] region, byte[] codes, float[] built)
            {
                _w = map.W; _h = map.H; _region = region; _rock = new float[_w * _h];
                var busy = new float[_rock.Length];
                for (int i = 0; i < _rock.Length; i++)
                {
                    byte code = codes != null && i < codes.Length ? codes[i] : (byte)0;
                    // A fence lets the wind through.
                    _rock[i] = map.Tiles[i] == 1 ? 1f : map.Tiles[i] == 2 && code != 2 ? .62f : 0f;
                    bool paved = built != null && i < built.Length && built[i] > .5f;
                    busy[i] = paved || _rock[i] > 0 || code != 0 ? 1f : 0f;
                }
                _crowd = Blur(Blur(busy));
                // The bake asks for rock tens of times a texel: lay the blend out once, and know which tiles have none near.
                _fw = _w * Texels; _fh = _h * Texels; _fine = new float[_fw * _fh];
                for (int y = 0; y < _fh; y++)
                for (int x = 0; x < _fw; x++)
                {
                    // Most ground has no rock at any of the four tiles round a texel: leave it at none.
                    int west = Mathf.Max(0, (x - Texels / 2) / Texels), north = Mathf.Max(0, (y - Texels / 2) / Texels);
                    int at = Mathf.Min(north, _h - 2) * _w + Mathf.Min(west, _w - 2);
                    if (_rock[at] != 0 || _rock[at + 1] != 0 || _rock[at + _w] != 0 || _rock[at + _w + 1] != 0)
                        _fine[y * _fw + x] = Read(_rock, new Vector2((x + .5f) / Texels, (y + .5f) / Texels));
                }
                _far = Steps(i => _rock[i] > 0);
                _inner = Steps(i =>
                {
                    int x = i % _w, y = i / _w;
                    return x > 0 && _region[i - 1] != _region[i] || x < _w - 1 && _region[i + 1] != _region[i] ||
                        y > 0 && _region[i - _w] != _region[i] || y < _h - 1 && _region[i + _w] != _region[i];
                });
                var keep = new float[_inner.Length];
                for (int i = 0; i < keep.Length; i++) keep[i] = Mathf.Min(_inner[i], 3) / 3f;
                _keep = Blur(keep);
            }

            // Tiles to the nearest marked tile, counting a diagonal as one.
            int[] Steps(Func<int, bool> marked)
            {
                var to = new int[_w * _h];
                for (int i = 0; i < to.Length; i++) to[i] = marked(i) ? 0 : 999;
                for (int pass = 0; pass < 2; pass++)
                for (int k = 0; k < to.Length; k++)
                {
                    int i = pass == 0 ? k : to.Length - 1 - k, back = pass == 0 ? -1 : 1, x = i % _w, y = i / _w + back;
                    if (x + back >= 0 && x + back < _w) to[i] = Mathf.Min(to[i], to[i + back] + 1);
                    if (y < 0 || y >= _h) continue;
                    for (int c = Mathf.Max(0, x - 1); c <= Mathf.Min(_w - 1, x + 1); c++) to[i] = Mathf.Min(to[i], to[y * _w + c] + 1);
                }
                return to;
            }

            float[] Blur(float[] from)
            {
                var to = new float[from.Length];
                for (int y = 0; y < _h; y++)
                for (int x = 0; x < _w; x++)
                {
                    float sum = 0; int n = 0;
                    for (int j = Mathf.Max(0, y - 1); j <= Mathf.Min(_h - 1, y + 1); j++)
                    for (int i = Mathf.Max(0, x - 1); i <= Mathf.Min(_w - 1, x + 1); i++) { sum += from[j * _w + i]; n++; }
                    to[y * _w + x] = sum / n;
                }
                return to;
            }

            float Read(float[] map, Vector2 p)
            {
                float x = Mathf.Clamp(p.x - .5f, 0, _w - 1.001f), y = Mathf.Clamp(p.y - .5f, 0, _h - 1.001f);
                int ix = (int)x, iy = (int)y; float fx = x - ix, fy = y - iy; int at = iy * _w + ix;
                return Mathf.Lerp(Mathf.Lerp(map[at], map[at + 1], fx), Mathf.Lerp(map[at + _w], map[at + _w + 1], fx), fy);
            }
            int Tile(Vector2 p) => Mathf.Clamp((int)p.y, 0, _h - 1) * _w + Mathf.Clamp((int)p.x, 0, _w - 1);
            internal float At(int x, int y) => _fine[y * _fw + x];
            internal float Near(float x, float y)
            {
                int ix = (int)(x * Texels), iy = (int)(y * Texels);
                return _fine[(iy < 0 ? 0 : iy >= _fh ? _fh - 1 : iy) * _fw + (ix < 0 ? 0 : ix >= _fw ? _fw - 1 : ix)];
            }
            // No rock can shelter this place: the nearest is out of reach.
            internal bool Clear(Vector2 p, float reach) => _far[Tile(p)] > reach + 2;
            internal float Crowd(Vector2 p) => Read(_crowd, p);

            // 1 well inside a region, 0 at its border, without a step between.
            internal float Within(Vector2 p) => _inner[Tile(p)] > 4 ? 1 : Smooth(.14f, .88f, Read(_keep, p));
        }
    }
}
