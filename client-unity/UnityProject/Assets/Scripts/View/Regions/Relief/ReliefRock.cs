using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Roguehalla.Client
{
    /// <summary>Draws natural rock as land instead of one block per tile. The tiles only say where rock stands; the outline
    /// is a wandering curve that stays within about a third of a tile of them, the sides are cliffs with a broken foot,
    /// and a wide mass rises towards its middle. Presentation only: collision stays with the tiles.</summary>
    public sealed partial class RegionRelief
    {
        /// <summary>Furthest the drawn foot of a rock may stand from the edge of its tiles, in tiles.</summary>
        public const float RockSlack = .36f;
        const int RockDetail = 3;               // surface points along a tile
        const float RockStep = 1f / RockDetail, HighRock = 1.02f, LowRock = .43f;

        sealed class RockPatch { internal MeshRenderer Renderer; internal MeshFilter Filter; internal Mesh Mesh; internal int Column, Row; }
        readonly List<RockPatch> _rocks = new List<RockPatch>();
        float[] _rockMass;

        /// <summary>Tiles whose rock is drawn as one continuous landform.</summary>
        public int RockCells { get; private set; }

        struct RockPaint { internal Color Side, Top, Cap; internal float CapFrom; }
        // Side, upper planes, and what settles on them: ash, moss, snow, blown sand.
        static readonly RockPaint[] RockPaints = BuildRockPaints();
        static RockPaint[] BuildRockPaints()
        {
            var all = new RockPaint[7];
            RockPaint Of(Color32 side, Color32 top, Color32 cap, float from) => new RockPaint { Side = side, Top = top, Cap = cap, CapFrom = from };
            all[(int)WallStyle.Basalt] = Of(new Color32(66, 66, 88, 255), new Color32(96, 97, 118, 255), new Color32(126, 116, 124, 255), .60f);
            all[(int)WallStyle.Glacier] = Of(new Color32(62, 86, 120, 255), new Color32(108, 138, 164, 255), new Color32(226, 240, 248, 255), .42f);
            all[(int)WallStyle.Ruin] = Of(new Color32(78, 86, 82, 255), new Color32(112, 120, 104, 255), new Color32(98, 122, 66, 255), .46f);
            // The Sentenced build in timber and ashlar; the ground under them is a violet slate.
            all[(int)WallStyle.Timber] = Of(new Color32(60, 54, 84, 255), new Color32(98, 90, 126, 255), new Color32(146, 144, 168, 255), .58f);
            all[(int)WallStyle.Sandstone] = Of(new Color32(142, 98, 74, 255), new Color32(184, 142, 100, 255), new Color32(214, 176, 122, 255), .52f);
            return all;
        }

        /// <summary>How far the rock at the rim carries on past the edge of the map, in tiles. Nobody can stand there.</summary>
        const int RimRock = 4;

        int Cell(int x, int y) => Mathf.Clamp(y, 0, _h - 1) * _w + Mathf.Clamp(x, 0, _w - 1);

        bool RockAt(int x, int y)
        {
            if (x < -RimRock || y < -RimRock || x >= _w + RimRock || y >= _h + RimRock) return false;
            int i = Cell(x, y);
            return _naturalStyle[i] != 0 && _cut[i] == 0;
        }

        // The ridge around the map climbs away from it.
        float Outside(float x, float y) => Mathf.Max(0, Mathf.Max(Mathf.Max(-x, x - _w), Mathf.Max(-y, y - _h)));

        // Outside the map the rock carries on, so the rim never shows a cut edge.
        int StandAt(int x, int y)
        {
            x = Mathf.Clamp(x, 0, _w - 1); y = Mathf.Clamp(y, 0, _h - 1);
            int i = y * _w + x;
            return _cut != null && _cut[i] != 0 ? 0 : _naturalRank[i];
        }

        // How much of the neighbourhood is high rock: a wide mass rises, a thin wall does not.
        void MeasureRock()
        {
            _rockMass ??= new float[_w * _h];
            for (int y = 0; y < _h; y++)
            for (int x = 0; x < _w; x++)
            {
                float sum = 0, all = 0;
                for (int j = -2; j <= 2; j++)
                for (int i = -2; i <= 2; i++)
                {
                    float weight = (3 - Mathf.Abs(i)) * (3 - Mathf.Abs(j));
                    all += weight;
                    if (StandAt(x + i, y + j) == 2) sum += weight;
                }
                _rockMass[y * _w + x] = sum / all;
            }
        }

        static float Rise(float from, float to, float value)
        {
            float t = Mathf.Clamp01((value - from) / (to - from));
            return t * t * (3 - 2 * t);
        }

        static float Grain(float x, float y, int seed) => RegionNoise.Periodic(x + 64, y + 64, 1024, seed);

        // Share of rock of at least this height around a point: half way is the edge of the tiles. The mean of a one-tile
        // box and a wider bell keeps a lone boulder whole and still turns a staircase into a slope.
        float RockShare(float x, float y, int rank)
        {
            float u = x - .5f, v = y - .5f;
            int cx = Mathf.FloorToInt(u), cy = Mathf.FloorToInt(v);
            float fx = u - cx, fy = v - cy, near = 0;
            for (int j = 0; j < 2; j++)
            for (int i = 0; i < 2; i++)
                if (StandAt(cx + i, cy + j) >= rank) near += (i == 0 ? 1 - fx : fx) * (j == 0 ? 1 - fy : fy);
            int mx = Mathf.FloorToInt(x), my = Mathf.FloorToInt(y);
            float px = x - mx - .5f, py = y - my - .5f, wide = 0;
            for (int j = -1; j <= 1; j++)
            for (int i = -1; i <= 1; i++)
                if (StandAt(mx + i, my + j) >= rank) wide += Bell(px, i) * Bell(py, j);
            return .58f * near + .42f * wide;
        }

        static float Bell(float at, int step) => step == 0 ? .75f - at * at : .5f * (.5f + step * at) * (.5f + step * at);

        float MassAt(float x, float y)
        {
            float u = Mathf.Clamp(x - .5f, 0, _w - 1.001f), v = Mathf.Clamp(y - .5f, 0, _h - 1.001f);
            int cx = (int)u, cy = (int)v;
            float fx = u - cx, fy = v - cy;
            int i = cy * _w + cx;
            return Mathf.Lerp(Mathf.Lerp(_rockMass[i], _rockMass[i + 1], fx), Mathf.Lerp(_rockMass[i + _w], _rockMass[i + _w + 1], fx), fy);
        }

        // One block of stone: the nearest of a scatter of seeds. Gap is the distance to the joint with the next block.
        struct Block { internal float Value, Turn, Gap, Next; internal Vector2 From, Across; }

        static Block BlockAt(float x, float y, float size, int seed)
        {
            float u = x / size, v = y / size;
            int cx = Mathf.FloorToInt(u), cy = Mathf.FloorToInt(v);
            float best = 99, second = 99; uint own = 0, other = 0; Vector2 a = Vector2.zero, b = Vector2.zero;
            for (int j = -1; j <= 1; j++)
            for (int i = -1; i <= 1; i++)
            {
                uint h = RegionNoise.Hash(cx + i, cy + j, seed);
                var to = new Vector2(cx + i + .12f + .76f * (h & 255) / 255f - u, cy + j + .12f + .76f * ((h >> 8) & 255) / 255f - v);
                float d = to.sqrMagnitude;
                if (d < best) { second = best; other = own; b = a; best = d; own = h; a = to; }
                else if (d < second) { second = d; other = h; b = to; }
            }
            var way = (b - a).normalized;
            return new Block
            {
                Value = ((own >> 16) & 255) / 255f, Turn = ((own >> 24) & 255) / 255f * Mathf.PI * 2, From = -a * size,
                Next = ((other >> 16) & 255) / 255f, Across = way, Gap = Vector2.Dot((a + b) * .5f, way) * size
            };
        }

        static float BlockSize(WallStyle style) => style == WallStyle.Basalt ? .98f : style == WallStyle.Glacier ? 1.5f : style == WallStyle.Sandstone ? 1.7f : 1.16f;
        static int BlockSeed(WallStyle style) => 31 + 14 * (int)style;

        struct RockPoint { internal float X, Y, Height, Edge; }

        // A slow bend and a short bite move the outline. With the rounding of the share they stay inside RockSlack.
        static float Bend(float x, float y) => (Grain(x * .43f, y * .43f, 5) - .5f) * .26f + (Grain(x * 1.35f, y * 1.35f, 17) - .5f) * .17f;

        // The kind of the nearest rock, or -1 where none is near.
        int StyleNear(float x, float y)
        {
            int tx = Mathf.FloorToInt(x), ty = Mathf.FloorToInt(y), style = -1; float nearest = 9;
            for (int b = -1; b <= 1; b++)
            for (int a = -1; a <= 1; a++)
            {
                if (!RockAt(tx + a, ty + b)) continue;
                float dx = tx + a + .5f - x, dy = ty + b + .5f - y, d = dx * dx + dy * dy;
                if (d < nearest) { nearest = d; style = _naturalStyle[Cell(tx + a, ty + b)] - 1; }
            }
            return style;
        }

        const float ColumnStep = .60f;

        // Basalt stands in the same broken columns as the volcano: each one a post of five or six sides with a worn top.
        void Columns(int col, int row, int wide, int tall)
        {
            int x0 = Mathf.FloorToInt(col / ColumnStep), x1 = Mathf.CeilToInt((col + wide) / ColumnStep);
            int y0 = Mathf.FloorToInt(row / ColumnStep), y1 = Mathf.CeilToInt((row + tall) / ColumnStep);
            for (int j = y0; j <= y1; j++)
            for (int i = x0; i <= x1; i++)
            {
                uint h = RegionNoise.Hash(i, j, 45), g = RegionNoise.Hash(i, j, 467);
                float x = (i + .16f + .68f * (h & 255) / 255f) * ColumnStep, y = (j + .16f + .68f * ((h >> 8) & 255) / 255f) * ColumnStep;
                if (x < col || y < row || x >= col + wide || y >= row + tall || StyleNear(x, y) != (int)WallStyle.Basalt) continue;
                float bend = Bend(x, y), foot = RockShare(x, y, 1) - .5f - bend;
                if (foot <= .02f) continue;
                int owner = RockOwner(x, y);
                if (owner < 0) continue;
                float value = ((h >> 16) & 255) / 255f, girth = ((h >> 24) & 255) / 255f, deep = (RockShare(x, y, 2) - .5f - bend) / .9f;
                bool high = deep > .02f;
                float mass = Rise(.42f, .96f, MassAt(x, y));
                float top = high ? Mathf.Max(.90f, HighRock * (.80f + .62f * value + .95f * mass) * (.80f + .20f * Rise(0, .45f, deep))) : .26f + .26f * value;
                top += .30f * Outside(x, y);
                float radius = ColumnStep * (.60f + .24f * girth);
                for (int cut = 0; cut < 6 && Overhangs(x, y, radius); cut++) radius *= .86f;
                Post(x, y, top, radius, g, owner, col, row, .80f + .34f * value);
            }
        }

        bool Overhangs(float x, float y, float radius)
        {
            for (int k = 0; k < 8; k++)
                if (Beyond(x + Mathf.Cos(k * .7854f) * radius, y + Mathf.Sin(k * .7854f) * radius) > RockSlack - .02f) return true;
            return false;
        }

        static readonly Vector3[] PostFoot = new Vector3[7], PostNeck = new Vector3[7], PostTop = new Vector3[7];

        void Post(float x, float y, float top, float radius, uint h, int owner, int col, int row, float tone)
        {
            int sides = 5 + (int)(h & 1);
            float turn = ((h >> 1) & 127) / 127f * 6.28f, way = ((h >> 8) & 255) / 255f * 6.28f, slope = .10f + .22f * ((h >> 16) & 255) / 255f;
            float lx = Mathf.Cos(way) * slope, ly = Mathf.Sin(way) * slope, worn = Mathf.Min(.13f, top * .3f);
            for (int k = 0; k <= sides; k++)
            {
                float a = turn + (k % sides + .22f * (((h >> (k % sides * 3 + 5)) & 7) / 7f - .5f)) * 6.2832f / sides, c = Mathf.Cos(a), s = Mathf.Sin(a);
                float up = top + radius * (c * lx + s * ly);
                PostFoot[k] = new Vector3(x + c * radius, 0, y + s * radius);
                PostNeck[k] = new Vector3(x + c * radius * .95f, up - worn, y + s * radius * .95f);
                PostTop[k] = new Vector3(x + c * radius * .74f, up, y + s * radius * .74f);
            }
            var crown = new Vector3(x, top, y);
            for (int k = 0; k < sides; k++)
            {
                Face(crown, PostTop[k], PostTop[k + 1], owner, col, row, tone * 1.12f);
                Face(PostNeck[k], PostNeck[k + 1], PostTop[k + 1], owner, col, row, tone * 1.04f);
                Face(PostNeck[k], PostTop[k + 1], PostTop[k], owner, col, row, tone * 1.04f);
                // The camera looks north, so a side that faces north is never seen.
                if (PostFoot[k].z + PostFoot[k + 1].z < 2 * y - .7f * radius) continue;
                Side(PostFoot[k], PostFoot[k + 1], PostNeck[k + 1], x, y, owner, col, row, tone);
                Side(PostFoot[k], PostNeck[k + 1], PostNeck[k], x, y, owner, col, row, tone);
            }
        }

        // A standing face always looks away from the middle of its post.
        void Side(Vector3 a, Vector3 b, Vector3 c, float x, float y, int owner, int col, int row, float tone)
        {
            int first = RockNormals.Count;
            Face(a, b, c, owner, col, row, tone);
            for (int k = first; k < RockNormals.Count; k++)
                if (RockNormals[k].x * ((a.x + b.x) * .5f - x) + RockNormals[k].z * ((a.z + b.z) * .5f - y) < 0) RockNormals[k] = -RockNormals[k];
        }

        RockPoint Sound(int i, int j)
        {
            uint h = RegionNoise.Hash(i, j, 911);
            var p = new RockPoint
            {
                X = i * RockStep + ((h & 255) / 255f - .5f) * .34f * RockStep,
                Y = j * RockStep + (((h >> 8) & 255) / 255f - .5f) * .34f * RockStep, Edge = -1
            };
            int style = StyleNear(p.X, p.Y);
            if (style < 0) return p;
            var kind = (WallStyle)style;
            var block = BlockAt(p.X, p.Y, BlockSize(kind), BlockSeed(kind));
            // Points beside a joint move onto it, so blocks meet in clean edges.
            bool joint = block.Gap < .42f * RockStep;
            if (joint)
            {
                p.X += block.Across.x * block.Gap; p.Y += block.Across.y * block.Gap;
                block.From += block.Across * block.Gap;
            }
            float bend = Bend(p.X, p.Y);
            float foot = RockShare(p.X, p.Y, 1) - .5f - bend;
            p.Edge = foot;
            if (foot <= 0) return p;
            float d1 = foot / .9f, d2 = (RockShare(p.X, p.Y, 2) - .5f - bend) / .9f;
            float mass = Rise(.42f, .96f, MassAt(p.X, p.Y));
            // A cliff with a broken foot: most of the height is won in the first tenth of a tile.
            float low = LowRock * (.86f * Rise(-.02f, .10f, d1) + .14f * Rise(.08f, .4f, d1));
            float crest = HighRock * (1.14f + .95f * mass);
            float cliff = Rise(-.04f, .10f, d2);
            float high = crest * (.86f * cliff + .14f * Rise(.08f, .45f, d2));
            float inner = Rise(.03f, .24f, d2), height = Mathf.Max(low, high);
            float small = low > high ? .35f : 1;
            // How freely the block shapes the surface: little at the foot, fully on top.
            float free = small * Mathf.Max(inner, .55f * Rise(.02f, .16f, d1));
            float tilt = Vector2.Dot(block.From, new Vector2(Mathf.Cos(block.Turn), Mathf.Sin(block.Turn)));
            // A block is one stone: its seat is measured once, in its middle, so its top is a clean plane.
            float sx = p.X - block.From.x, sy = p.Y - block.From.y;
            float seat = HighRock * (1.10f + .95f * Rise(.42f, .96f, MassAt(sx, sy))) * (.80f + .20f * Rise(-.1f, .4f, RockShare(sx, sy, 2) - .5f));
            float seated = Mathf.Max(low, cliff * seat);
            switch (kind)
            {
                case WallStyle.Basalt:
                    // The broken bed between the columns, which stand on it as posts of their own.
                    p.Height = high >= low && d2 > .06f ? cliff * .84f + .30f * Outside(p.X, p.Y) : Mathf.Clamp(height * .7f, .02f, .4f);
                    return p;
                case WallStyle.Glacier:
                    // Plates pushed up along one grain: each rises to a sharp edge.
                    float lean = Vector2.Dot(block.From, new Vector2(.86f, .51f)) * .62f + tilt * .22f;
                    height = Mathf.Lerp(height, seated, .7f) + free * ((joint ? .10f : 0) + lean + (block.Value - .5f) * .42f) * (.75f + .7f * mass);
                    break;
                case WallStyle.Ruin:
                case WallStyle.Timber:
                    // Tilted slabs of slate.
                    height = Mathf.Lerp(height, seated, .8f) + free * ((joint ? -.06f : 0) + tilt * .60f + (block.Value - .5f) * .44f);
                    break;
                default:
                    // Beds of sandstone: shelves that step back as they rise.
                    float bed = .30f, level = height + free * ((block.Value - .5f) * .5f + tilt * .10f);
                    float shelf = Mathf.Floor(level / bed), part = level / bed - shelf;
                    height = Mathf.Lerp(level, (shelf + Rise(.6f, 1f, part)) * bed, .85f);
                    break;
            }
            height += .30f * Outside(p.X, p.Y);
            // Low rock still reads as low and high rock as high: the rules treat them differently.
            p.Height = high >= low && d2 > .06f ? Mathf.Max(.84f, height) : Mathf.Clamp(height, .02f, low >= high ? .58f : 4f);
            return p;
        }

        void NaturalRock()
        {
            _cut ??= new byte[_w * _h];
            RockCells = 0;
            for (int i = 0; i < _naturalStyle.Length; i++) if (_naturalStyle[i] != 0) RockCells++;
            if (RockCells == 0) return;
            MeasureRock();
            for (int row = -RimRock; row < _h + RimRock; row += Reach(row, _h))
            for (int col = -RimRock; col < _w + RimRock; col += Reach(col, _w))
            {
                var mesh = CarveRock(col, row);
                if (mesh == null) continue;
                var patch = new RockPatch { Column = col, Row = row, Mesh = mesh };
                patch.Renderer = Show(mesh, Foot(col, row), Quaternion.identity, Vector3.one, _stone);
                patch.Filter = patch.Renderer.GetComponent<MeshFilter>();
                _rocks.Add(patch);
            }
        }

        // Length of the patch that starts here: the ridge outside the map has patches of its own.
        static int Reach(int from, int size) => from < 0 || from >= size ? RimRock : Mathf.Min(Span, size - from);

        // A breach reshapes the rock around it. Only patches that touch it are carved again.
        void ReshapeRock(List<int> changed)
        {
            if (_rocks.Count == 0) return;
            bool any = false;
            foreach (int i in changed) any |= _naturalStyle[i] != 0;
            if (!any) return;
            MeasureRock();
            foreach (var patch in _rocks)
            {
                bool touched = false;
                foreach (int i in changed)
                {
                    int x = i % _w, y = i / _w;
                    touched |= x >= patch.Column - 4 && x < patch.Column + Span + 4 && y >= patch.Row - 4 && y < patch.Row + Span + 4;
                }
                if (!touched) continue;
                var mesh = CarveRock(patch.Column, patch.Row);
                RegionUtil.Kill(patch.Mesh);
                patch.Mesh = mesh;
                patch.Filter.sharedMesh = mesh;
                patch.Renderer.enabled = mesh;
            }
        }

        static readonly List<Vector3> RockVertices = new List<Vector3>(), RockNormals = new List<Vector3>();
        static readonly List<Vector2> RockOwners = new List<Vector2>();
        static readonly List<Color32> RockColours = new List<Color32>();
        static readonly RockPoint[] Ring = new RockPoint[4], Cut = new RockPoint[8];

        const float RockWear = .30f, SnowWear = .55f;
        static readonly Dictionary<long, Vector3> Slopes = new Dictionary<long, Vector3>();
        bool _measureOnly;

        static long SlopeKey(Vector3 p) => ((long)Mathf.RoundToInt(p.x * 512) + 65536) << 32 | (uint)(Mathf.RoundToInt(p.z * 512) + 65536);

        Mesh CarveRock(int col, int row)
        {
            int wide = Reach(col, _w), tall = Reach(row, _h);
            bool near = false;
            for (int y = row - 1; y <= row + tall && !near; y++)
            for (int x = col - 1; x <= col + wide && !near; x++) near = RockAt(x, y);
            if (!near) return null;
            // One cell more on every side, so that slopes agree across patches.
            int nx = wide * RockDetail + 3, ny = tall * RockDetail + 3;
            var points = new RockPoint[nx * ny];
            for (int j = 0; j < ny; j++)
            for (int i = 0; i < nx; i++) points[j * nx + i] = Sound(col * RockDetail + i - 1, row * RockDetail + j - 1);
            Slopes.Clear();
            RockVertices.Clear(); RockNormals.Clear(); RockOwners.Clear(); RockColours.Clear();
            for (int j = 0; j < ny - 1; j++)
            for (int i = 0; i < nx - 1; i++)
            {
                _measureOnly = i == 0 || j == 0 || i == nx - 2 || j == ny - 2;
                Ring[0] = points[j * nx + i]; Ring[1] = points[j * nx + i + 1];
                Ring[2] = points[(j + 1) * nx + i + 1]; Ring[3] = points[(j + 1) * nx + i];
                int count = 0;
                for (int k = 0; k < 4; k++)
                {
                    var a = Ring[k]; var b = Ring[(k + 1) & 3];
                    if (a.Edge > 0) Cut[count++] = a;
                    if (a.Edge > 0 == b.Edge > 0) continue;
                    // Points away from all rock know no distance. Meet them half way.
                    float t = a.Edge <= -1 || b.Edge <= -1 ? .5f : a.Edge / (a.Edge - b.Edge);
                    Cut[count++] = new RockPoint { X = Mathf.Lerp(a.X, b.X, t), Y = Mathf.Lerp(a.Y, b.Y, t) };
                }
                if (count < 3) continue;
                if (count == 4)
                {
                    // Fold along the diagonal that keeps the crest.
                    bool other = Mathf.Abs(Cut[0].Height - Cut[2].Height) > Mathf.Abs(Cut[1].Height - Cut[3].Height);
                    int s = other ? 1 : 0;
                    Facet(Cut[s], Cut[s + 1], Cut[s + 2], col, row);
                    Facet(Cut[s], Cut[s + 2], Cut[(s + 3) & 3], col, row);
                }
                else for (int k = 1; k < count - 1; k++) Facet(Cut[0], Cut[k], Cut[k + 1], col, row);
                if (count < 4 || Ring[0].Edge <= 0 || Ring[2].Edge <= 0) Rubble(i - 1 + col * RockDetail, j - 1 + row * RockDetail, col, row);
            }
            Columns(col, row, wide, tall);
            // Worn stone: half the facet, half the slope around it.
            for (int k = 0; k < RockVertices.Count; k++)
            {
                var worn = Slopes.TryGetValue(SlopeKey(RockVertices[k]), out var slope) ? slope.normalized : RockNormals[k];
                RockColours[k] = Pigment(RockVertices[k] + new Vector3(col, 0, row), worn, RockColours[k]);
                RockNormals[k] = Vector3.Lerp(RockNormals[k], worn, RockColours[k].a == 7 ? SnowWear : RockWear).normalized;
            }
            int total = RockVertices.Count;
            if (total == 0) return null;
            var mesh = new Mesh { name = "Natural rock " + col + " " + row };
            if (total > 65534) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(RockVertices);
            mesh.SetNormals(RockNormals);
            SrgbMeshColors.Upload(mesh, RockColours.ToArray(), new Color[total], total);
            mesh.SetUVs(0, RockOwners);
            var order = new int[total];
            for (int i = 0; i < total; i++) order[i] = i;
            mesh.SetTriangles(order, 0);
            var bounds = mesh.bounds;
            bounds.Expand(.72f);
            mesh.bounds = bounds;
            mesh.UploadMeshData(true);
            return mesh;
        }

        /// <summary>The drawn rock as loose triangles: x and z in map tiles, y the height. For checks against the tiles.</summary>
        public Vector3[] RockSurface()
        {
            var all = new List<Vector3>();
            foreach (var patch in _rocks)
            {
                var mesh = CarveRock(patch.Column, patch.Row);
                if (!mesh) continue;
                foreach (var v in RockVertices) all.Add(v + new Vector3(patch.Column, 0, patch.Row));
                RegionUtil.Kill(mesh);
            }
            return all.ToArray();
        }

        // The rock tile a piece of surface belongs to, or -1 where a built wall stands instead.
        int RockOwner(float x, float y)
        {
            int tx = Mathf.Clamp(Mathf.FloorToInt(x), 0, _w - 1), ty = Mathf.Clamp(Mathf.FloorToInt(y), 0, _h - 1);
            if (RockAt(tx, ty)) return ty * _w + tx;
            if (StandAt(tx, ty) != 0) return -1;
            int best = -1; float nearest = 9;
            for (int b = -1; b <= 1; b++)
            for (int a = -1; a <= 1; a++)
            {
                if (!RockAt(tx + a, ty + b)) continue;
                float dx = tx + a + .5f - x, dy = ty + b + .5f - y, d = dx * dx + dy * dy;
                if (d < nearest) { nearest = d; best = Cell(tx + a, ty + b); }
            }
            return best;
        }

        void Facet(in RockPoint a, in RockPoint b, in RockPoint c, int col, int row)
        {
            float mx = (a.X + b.X + c.X) / 3, my = (a.Y + b.Y + c.Y) / 3;
            int owner = RockOwner(mx, my);
            if (owner >= 0) Face(new Vector3(a.X, a.Height, a.Y), new Vector3(b.X, b.Height, b.Y), new Vector3(c.X, c.Height, c.Y), owner, col, row, 1, true);
        }

        void Face(Vector3 a, Vector3 b, Vector3 c, int owner, int col, int row, float tone, bool land = false)
        {
            var normal = Vector3.Cross(b - a, c - a);
            float length = normal.magnitude;
            if (length < 1e-6f) return;
            normal /= length;
            if (normal.y < 0) { normal = -normal; var swap = b; b = c; c = swap; }
            var origin = new Vector3(col, 0, row);
            if (land)
            {
                var weight = normal * length;
                Lean(a - origin, weight); Lean(b - origin, weight); Lean(c - origin, weight);
                if (_measureOnly) return;
            }
            int style = _naturalStyle[owner] - 1;
            // Each block keeps its own tone.
            var stone = BlockAt((a.x + b.x + c.x) / 3, (a.z + b.z + c.z) / 3, BlockSize((WallStyle)style), BlockSeed((WallStyle)style));
            var dye = new Color32((byte)(255 * Mathf.Min(1, tone * (.88f + .22f * stone.Value) / 1.15f)), 0, 0,
                (byte)(style == (int)WallStyle.Basalt ? 5 : style == (int)WallStyle.Ruin ? 6 : style == (int)WallStyle.Glacier ? 7 : style == (int)WallStyle.Sandstone ? 8 : 9));
            var key = new Vector2(-(owner % _w) - .5f, -(owner / _w) - .5f);
            RockVertices.Add(a - origin); RockVertices.Add(b - origin); RockVertices.Add(c - origin);
            for (int k = 0; k < 3; k++) { RockNormals.Add(normal); RockColours.Add(dye); RockOwners.Add(key); }
        }

        // Side and upper planes, the bedding of the stone, and what has settled on it.
        static Color32 Pigment(Vector3 at, Vector3 slope, Color32 mark)
        {
            var style = mark.a == 5 ? WallStyle.Basalt : mark.a == 6 ? WallStyle.Ruin : mark.a == 7 ? WallStyle.Glacier : mark.a == 8 ? WallStyle.Sandstone : WallStyle.Timber;
            var paint = RockPaints[(int)style];
            var colour = Color.Lerp(paint.Side, paint.Top, Rise(.30f, .88f, slope.y));
            float bed = Grain(at.x * .5f, at.z * .5f, 109) * .5f + at.y;
            if (style == WallStyle.Sandstone) colour *= .93f + .14f * Mathf.PingPong(bed * 4.2f, 1);
            else if (style == WallStyle.Ruin || style == WallStyle.Timber) colour *= .94f + .12f * Mathf.PingPong(bed * 2.7f, 1);
            float patch = Grain(at.x * .7f, at.z * .7f, 83) * .72f + Grain(at.x * 2.1f, at.z * 2.1f, 97) * .28f;
            // Snow lies on every shoulder. Moss, ash and sand choose their places.
            float lie = style == WallStyle.Glacier ? Rise(.58f, .86f, slope.y) * Rise(.12f, .34f, patch)
                : Rise(.66f, .90f, slope.y) * Rise(paint.CapFrom, paint.CapFrom + .18f, patch);
            colour = Color.Lerp(colour, paint.Cap, lie * .92f);
            float shade = mark.r / 255f * 1.15f * Mathf.Lerp(.82f, 1f, Mathf.Clamp01(at.y / .5f));
            var dye = (Color32)new Color(colour.r * shade, colour.g * shade, colour.b * shade);
            dye.a = mark.a;
            return dye;
        }

        static void Lean(Vector3 at, Vector3 normal)
        {
            long key = SlopeKey(at);
            Slopes.TryGetValue(key, out var sum);
            Slopes[key] = sum + normal;
        }

        // Distance from a point to the nearest rock tile.
        float Beyond(float x, float y)
        {
            int tx = Mathf.FloorToInt(x), ty = Mathf.FloorToInt(y); float nearest = 9;
            for (int b = -1; b <= 1; b++)
            for (int a = -1; a <= 1; a++)
            {
                if (!RockAt(tx + a, ty + b)) continue;
                float dx = Mathf.Max(0, Mathf.Max(tx + a - x, x - tx - a - 1)), dy = Mathf.Max(0, Mathf.Max(ty + b - y, y - ty - b - 1));
                nearest = Mathf.Min(nearest, dx * dx + dy * dy);
            }
            return Mathf.Sqrt(nearest);
        }

        // Stones that have broken off and lie at the foot, never further out than the slack.
        void Rubble(int i, int j, int col, int row)
        {
            if (_measureOnly) return;
            uint h = RegionNoise.Hash(i, j, 131);
            if ((h & 255) > 44) return;
            float mx = 0, my = 0; int feet = 0;
            for (int k = 0; k < 4; k++) if (Ring[k].Edge <= 0 && Ring[k].Edge > -.16f) { mx += Ring[k].X; my += Ring[k].Y; feet++; }
            if (feet == 0) return;
            mx /= feet; my /= feet;
            int owner = RockOwner(mx, my);
            if (owner < 0) return;
            float size = .08f + .11f * ((h >> 8) & 255) / 255f, turn = ((h >> 16) & 255) / 255f * 6.28f;
            if (Beyond(mx, my) + size * 1.25f > RockSlack) return;
            var top = new Vector3(mx + .3f * size, size * 1.15f, my - .2f * size);
            var last = Vector3.zero; var first = Vector3.zero;
            const int sides = 5;
            for (int k = 0; k < sides; k++)
            {
                float a = turn + k * 6.2832f / sides, r = size * (.8f + .45f * ((h >> (k * 3)) & 7) / 7f);
                var at = new Vector3(mx + Mathf.Cos(a) * r, 0, my + Mathf.Sin(a) * r);
                if (k == 0) first = at; else Face(last, at, top, owner, col, row, 1.04f);
                last = at;
            }
            Face(last, first, top, owner, col, row, 1.04f);
        }
    }
}
