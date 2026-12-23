using System;
using Roguehalla.Net.Protocol;
using UnityEngine;
using UnityEngine.Rendering;

namespace Roguehalla.Client
{
    /// <summary>Builds a shallow terrain mesh from the public room and the painted height sheets.
    /// Every boundary and tile centre registers to the same ground point as movement and aiming.</summary>
    public sealed partial class RegionGround
    {
        const int Sheets = 13;
        const int ReliefSpan = 24;
        const int PaintHeader = 12;
        const int LandscapeTag = 0x314C4852;

        public static RegionGround CreateRelief(Transform parent, MapBlob map, float exposure,
            TempleLayout temple = null, PlagueGround fen = null)
        {
            var g = new RegionGround();
            try
            {
                g.PaintLandscape(parent, map, exposure, temple, fen);
                return g;
            }
            catch { g.Dispose(); throw; }
        }

        byte[] LoadWash(out int side)
        {
            var book = Resources.Load<TextAsset>("Relief/WashBook");
            if (!book) throw new InvalidOperationException("Missing landscape paint");
            byte[] raw = book.bytes;
            Resources.UnloadAsset(book);
            if (raw.Length < PaintHeader || BitConverter.ToInt32(raw, 0) != LandscapeTag)
                throw new InvalidOperationException("Landscape header");
            side = BitConverter.ToInt32(raw, 4);
            if (side < 128 || side > 1024 || (side & (side - 1)) != 0 ||
                BitConverter.ToInt32(raw, 8) != Sheets || raw.Length != PaintHeader + side * side * 4 * Sheets)
                throw new InvalidOperationException("Landscape size");
            var array = new Texture2DArray(side, side, Sheets, TextureFormat.RGBA32, true, false)
            {
                wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, name = "Regional pigments"
            };
            _owned.Add(array);
            for (int i = 0; i < Sheets; i++) array.SetPixelData(raw, 0, i, PaintHeader + side * side * i * 4);
            array.Apply(true, true);
            Material.SetTexture("_Paint", array);
            return raw;
        }

        // R/G are the original soft washes. Use the two spare relief
        // channels for the exact foot surface at the same texel. An isolated
        // puddle should still be water after filtering the larger washes.
        static Color32[] BankColours(PlagueGround fen, byte[] variants)
        {
            const int size = RegionTexelsPerTile;
            int stride = fen.W * size;
            var wash = fen.Bake(size, variants);
            for (int y = 0; y < fen.H; y++)
            for (int x = 0; x < fen.W; x++)
            {
                if (!fen.TryGet(x, y, RegionId.Plague, out var kind)) continue;
                byte pool = (byte)(kind == SurfaceKind.ShallowWater ? 255 : 0);
                byte grass = (byte)(kind == SurfaceKind.Grass ? 255 : 0);
                for (int iy = 0; iy < size; iy++)
                {
                    int row = (size * y + iy) * stride + size * x;
                    for (int ix = 0; ix < size; ix++)
                    {
                        wash[row + ix].b = pool;
                        wash[row + ix].a = grass;
                    }
                }
            }
            return wash;
        }

        void PaintLandscape(Transform parent, MapBlob map, float exposure, TempleLayout temple, PlagueGround fen)
        {
            int w = map.W, h = map.H, tiles = w * h;
            var shader = Resources.Load<Shader>("Relief/Landscape");
            if (!shader || !shader.isSupported || !SystemInfo.supports2DArrayTextures)
                throw new InvalidOperationException("Landscape shader unavailable");
            Material = new Material(shader) { name = "Landscape washes" };
            _owned.Add(Material);
            var paint = LoadWash(out int side);
            bool hasZones = map.Regions != null && map.Regions.Length == tiles;
            byte[] region = hasZones ? RegionMap.WithRim(map.Regions, w, h) : new byte[tiles];
            var codes = RegionMap.EffectiveTerrain(map);
            bool hasSurface = codes != null && codes.Length == tiles;
            int rw = w * RegionTexelsPerTile, rh = h * RegionTexelsPerTile;
            var a = new Color32[rw * rh]; var b = new Color32[a.Length];
            var built = GroundEdges.Built(region, w, h, temple);
            BakeRegions(region, w, h, a, b, temple, built);
            var zonesA = Tex("Warm to cold", rw, rh, a);
            var zonesB = Tex("Sanctuary and ring", rw, rh, b);
            Material.SetTexture("_RegA", zonesA);
            Material.SetTexture("_RegB", zonesB);
            Shader.SetGlobalTexture("_RhRegA", zonesA);
            Shader.SetGlobalTexture("_RhRegB", zonesB);
            Shader.SetGlobalVector("_RhMapInfo", new Vector4(w, h, ArenaView.GroundSquash,
                temple != null && temple.Found ? 1 : 0));
            var banks = fen == null ? null : GroundEdges.Banks(fen);
            Material.SetTexture("_Reeds", banks == null ? Texture2D.blackTexture :
                Tex("Wetlands", w * GroundEdges.BankTexels, h * GroundEdges.BankTexels, banks));

            var types = new Color32[tiles];
            for (int i = 0; i < tiles; i++)
                types[i] = new Color32(hasSurface ? codes[i] : (byte)0, map.Tiles[i], region[i], 0);
            foreach (var anchor in map.Anchors ?? Array.Empty<MapAnchor>())
            {
                var box = anchor.Footprint;
                for (int y = box.Y; y < Mathf.Min(h, box.Y + box.H); ++y)
                for (int x = box.X; x < Mathf.Min(w, box.X + box.W); ++x)
                    types[y * w + x].a = anchor.Kind;
            }
            var boundary = Tex("Exact surface codes", w, h, types);
            boundary.filterMode = FilterMode.Point;
            Material.SetTexture("_Cell", boundary);

            var gains = BakeVariantInputs(map);
            var pigment = new Texture2DArray(w, h, 2, TextureFormat.RGBA32, false, true)
                { name = "Cell and soft pigment", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            pigment.SetPixels32(gains.Tile, 0); pigment.SetPixels32(gains.Soft, 1);
            pigment.Apply(false, true); _owned.Add(pigment);
            Material.SetTexture("_Gains", pigment);

            int tw = w * TerrainTexelsPerTile, th = h * TerrainTexelsPerTile;
            var wet = new Color32[tw * th]; var glow = new Color32[wet.Length];
            GroundEdges.Terrain(hasSurface ? codes : null, w, h, TerrainTexelsPerTile, built, wet, glow);
            Material.SetTexture("_TerrainA", Tex("Lava ice bog ember", tw, th, wet));
            Material.SetTexture("_TerrainB", Tex("Light and crevasse", tw, th, glow));
            bool windy = hasZones && map.Tiles != null;
            if (windy)
            {
                var ground = GroundDepth.Bake(map, region, hasSurface ? codes : null, built, wet, glow, banks, new WashHeights(paint, PaintHeader, side));
                var carved = new Texture2DArray(w * GroundDepth.Texels, h * GroundDepth.Texels, 2, TextureFormat.RGBA32, false, true)
                    { name = "Wind, plough and depth", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                carved.SetPixels32(ground.Light, 0); carved.SetPixels32(ground.Depth, 1);
                carved.Apply(false, true); _owned.Add(carved);
                Material.SetTexture("_Drift", carved);
            }
            Vector2 sand = WindGround.Way(map, RegionId.Holy), snow = WindGround.Way(map, RegionId.Frost);
            Material.SetVector("_WindWay", new Vector4(sand.x, sand.y, snow.x, snow.y));
            // The slope of the fire land: away from the cone.
            foreach (var anchor in map.Anchors ?? Array.Empty<MapAnchor>())
                if (anchor.Zone == (byte)RegionId.Fire) Material.SetVector("_Cone", new Vector4(anchor.Centre.X + .5f, anchor.Centre.Y + .5f, 0, 0));
            Material.SetFloat("_Windy", windy ? 1 : 0);
            var flow = StormBoundCurrent.ReliefMap(map, fen ?? PlagueGround.Build(map),
                hasSurface ? codes : null, out var liquidDomain);
            if (flow) _owned.Add(flow);
            Material.SetTexture("_RhLiquidFlow", flow ? flow : Texture2D.blackTexture);
            Material.SetVector("_RhLiquidInvSize", flow ? liquidDomain : Vector4.zero);
            Material.SetVector("_Arena", ColiseumBounds(region, w, h));
            Material.SetVector("_World", new Vector4(1f / w, 1f / h, exposure, hasZones ? 1 : 0));

            Root = new GameObject("Watercolour relief");
            Root.transform.SetParent(parent, false);
            for (int y = 0; y < h; y += ReliefSpan)
            for (int x = 0; x < w; x += ReliefSpan)
                MakePatch(types, paint, side, w, h, x, y);
            MakeMargin(w, h);
        }

        // The camera follows all the way to the perimeter. Continue dark paper
        // outside the last playable tile, including the four corners of the sheet.
        void MakeMargin(int w, int h)
        {
            const float reach = 96;
            var points = new Vector3[16];
            var uv = new Vector2[16];
            var triangles = new int[24];
            int vertex = 0, cursor = 0;
            void Strip(float x, float y, float x1, float y1)
            {
                int start = vertex;
                void Place(float u, float v)
                {
                    uv[vertex] = new Vector2(u, v);
                    points[vertex++] = new Vector3(u, -v * ArenaView.GroundSquash, 49);
                }
                Place(x, y);
                Place(x1, y);
                Place(x, y1);
                Place(x1, y1);
                triangles[cursor++] = start;
                triangles[cursor++] = start + 1;
                triangles[cursor++] = start + 2;
                triangles[cursor++] = start + 1;
                triangles[cursor++] = start + 3;
                triangles[cursor++] = start + 2;
            }
            Strip(-reach, -reach, w + reach, 0);
            Strip(-reach, h, w + reach, h + reach);
            Strip(-reach, 0, 0, h);
            Strip(w, 0, w + reach, h);
            DrawTerrain("Beyond the rim", points, uv, triangles);
        }

        // Only intermediate points acquire elevation. The border of a tile, a wall's toe
        // and the map point under a standing actor are fixed even at maximum relief.
        static float Lift(Color32 cell, byte[] raw, int side, int x, int y)
        {
            if (cell.r != 0 || cell.g != 0 || cell.a != 0 || cell.b < 1 || cell.b > 6) return 0;
            if (x % 4 == 0 || y % 4 == 0 || (x % 4 == 2 && y % 4 == 2)) return 0;
            int sheet = (cell.b - 1) * 2;
            if (sheet == 10) sheet = 11;
            int u = x * side / 40 % side, v = y * side / 40 % side;
            int index = PaintHeader + ((sheet * side + v) * side + u) * 4;
            return (raw[index + 3] - 128f) * (.024f / 128);
        }

        void MakePatch(Color32[] cells, byte[] paint, int side, int w, int h, int x0, int y0)
        {
            int nx = Mathf.Min(w - x0, ReliefSpan) * 4, ny = Mathf.Min(h - y0, ReliefSpan) * 4;
            int stride = nx + 1;
            var points = new Vector3[stride * (ny + 1)];
            var uv = new Vector2[points.Length];
            var indices = new int[nx * ny * 6];
            float run = ArenaView.GroundSquash, rise = Mathf.Sqrt(1 - run * run);
            int cursor = 0;
            for (int j = 0; j <= ny; j++)
            for (int i = 0; i <= nx; i++)
            {
                int x = x0 * 4 + i, y = y0 * 4 + j;
                int at = Mathf.Min(w - 1, x / 4) + w * Mathf.Min(h - 1, y / 4);
                float relief = Lift(cells[at], paint, side, x, y);
                int n = j * stride + i;
                uv[n] = new Vector2(x * .25f, y * .25f);
                points[n] = new Vector3(uv[n].x, -run * uv[n].y + rise * relief,
                    39 + rise * (ny * .125f - j * .25f) - run * relief);
                if (i == nx || j == ny) continue;
                indices[cursor++] = n; indices[cursor++] = n + 1; indices[cursor++] = n + stride;
                indices[cursor++] = n + 1; indices[cursor++] = n + stride + 1; indices[cursor++] = n + stride;
            }
            DrawTerrain("Paint " + x0 + " " + y0, points, uv, indices);
        }

        void DrawTerrain(string title, Vector3[] points, Vector2[] uv, int[] indices)
        {
            var surface = new Mesh { name = "Shallow painted relief" };
            _owned.Add(surface);
            surface.vertices = points;
            surface.uv = uv;
            surface.triangles = indices;
            surface.RecalculateBounds();
            surface.UploadMeshData(true);
            var go = new GameObject(title);
            go.transform.SetParent(Root.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = surface;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = Material;
            r.sortingOrder = GroundSortingOrder;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }
    }
}
