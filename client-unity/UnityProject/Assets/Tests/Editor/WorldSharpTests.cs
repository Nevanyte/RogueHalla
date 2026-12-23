using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Roguehalla.Editor;
using Roguehalla.Net.Protocol;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace Roguehalla.Client.Tests
{
    /// <summary>P-WORLD-SHARP-1: smooth edges, glass instead of a dot pattern, and brush lines that belong to the ground.
    /// The drawing tests measure pictures of their own camera and layer, with every shared shader value set here.</summary>
    public sealed class WorldSharpTests
    {
        const int Layer = 31, Dots = 48; // one tile is 48 pixels wide
        const float Squash = .78f;

        static readonly string[] Vectors = { "_RhSwitch", "_RhShade", "_RhInkClock", "_RhLI", "_RhLG", "_RhMapInfo",
            "_RhSculptGridInfo", "_RhWakeRect", "_RhSunWay", "_RhSunHue", "_RhSkyHue" };
        static readonly string[] Numbers = { "_RhLampInk", "_RhGroundSteps", "_RhBrushLines" };

        readonly List<Object> _made = new List<Object>();
        readonly List<IDisposable> _open = new List<IDisposable>();
        Vector4[] _vectors; float[] _numbers; RenderTexture _active; Camera _eye;

        [SetUp]
        public void OwnState()
        {
            _vectors = Vectors.Select(Shader.GetGlobalVector).ToArray();
            _numbers = Numbers.Select(Shader.GetGlobalFloat).ToArray();
            _active = RenderTexture.active;
            foreach (var name in Vectors) Shader.SetGlobalVector(name, Vector4.zero);
            foreach (var name in Numbers) Shader.SetGlobalFloat(name, 0);
        }

        [TearDown]
        public void GiveBack()
        {
            foreach (var item in Enumerable.Reverse(_open)) item.Dispose();
            foreach (var item in _made) if (item) Object.DestroyImmediate(item);
            _open.Clear(); _made.Clear(); _eye = null;
            for (int i = 0; i < Vectors.Length; i++) Shader.SetGlobalVector(Vectors[i], _vectors[i]);
            for (int i = 0; i < Numbers.Length; i++) Shader.SetGlobalFloat(Numbers[i], _numbers[i]);
            RenderTexture.active = _active;
        }

        T Made<T>(T item) where T : Object { _made.Add(item); return item; }
        static UniversalRenderPipelineAsset Pipeline => GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;

        static void NeedGraphics()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null || !SystemInfo.supports2DArrayTextures ||
                !SystemInfo.SupportsTextureFormat(TextureFormat.R8)) Assert.Ignore("needs a graphics device");
        }

        // ---- pictures ----

        sealed class Picture
        {
            internal int W, H; internal Color[] Pixels;
            internal Color this[int x, int y] => Pixels[y * W + x];
        }

        // Linear colours of what stands on the test layer, w x h pixels round a world point.
        Picture Draw(float x, float y, int w, int h, Color behind)
        {
            if (!_eye)
            {
                var go = Made(new GameObject("Sharp test camera")); _eye = go.AddComponent<Camera>();
                _eye.orthographic = true; _eye.clearFlags = CameraClearFlags.SolidColor; _eye.allowHDR = true; _eye.cullingMask = 1 << Layer;
                _eye.enabled = false; go.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = false;
            }
            _eye.transform.position = new Vector3(x, y, -30); _eye.orthographicSize = .5f * h / Dots; _eye.backgroundColor = behind;
            var target = new RenderTexture(w, h, 24, RenderTextureFormat.ARGBHalf);
            var copy = new Texture2D(w, h, TextureFormat.RGBAHalf, false, true);
            try
            {
                _eye.targetTexture = target; _eye.Render();
                RenderTexture.active = target; copy.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                return new Picture { W = w, H = h, Pixels = copy.GetPixels() };
            }
            finally
            {
                RenderTexture.active = null; _eye.targetTexture = null;
                target.Release(); Object.DestroyImmediate(target); Object.DestroyImmediate(copy);
            }
        }

        static float Grey(Color c) => .2126f * c.r + .7152f * c.g + .0722f * c.b;
        static float Off(Color a, Color b) => (Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b)) / 3;

        // How much of the background comes through each pixel: 0 solid, 1 nothing there. Two backgrounds give it exactly.
        float[] Through(float x, float y, int w, int h)
        {
            Picture dark = Draw(x, y, w, h, Color.black), bright = Draw(x, y, w, h, Color.white);
            return dark.Pixels.Zip(bright.Pixels, (a, b) => Mathf.Clamp01(b.g - a.g)).ToArray();
        }

        // Mean step from a pixel to the average of its two neighbours: a dot pattern is all steps.
        static float Grain(Func<int, float> at, int w, int h, Func<int, bool> inside)
        {
            double sum = 0; int n = 0;
            for (int y = 0; y < h; y++)
            for (int x = 1; x < w - 1; x++)
            {
                int i = y * w + x; if (!inside(i - 1) || !inside(i) || !inside(i + 1)) continue;
                sum += Mathf.Abs(at(i) - .5f * (at(i - 1) + at(i + 1))); n++;
            }
            Assert.That(n, Is.GreaterThan(400), "pixels measured");
            return (float)(sum / n);
        }

        sealed class Scene { internal RegionGround Ground; internal RegionRelief Relief; internal GameObject Root; internal MapBlob Map; }

        Scene Build(int w, int h, RegionId region, Func<int, int, bool> rock)
        {
            var tiles = new byte[w * h];
            for (int i = 0; i < tiles.Length; i++) if (rock(i % w, i / w)) tiles[i] = MapBlob.Wall;
            var s = new Scene { Root = Made(new GameObject("Sharp test world")) };
            s.Map = new MapBlob((ushort)w, (ushort)h, tiles, new byte[tiles.Length], Enumerable.Repeat((byte)region, tiles.Length).ToArray(), MapBlob.GroundTerrainMap);
            _open.Add(s.Ground = RegionGround.CreateRelief(s.Root.transform, s.Map, 1));
            _open.Add(s.Relief = RegionRelief.Create(s.Root.transform, s.Map, s.Ground));
            return s;
        }

        // Only the painted ground, or everything else.
        static void Show(Scene s, bool ground)
        {
            foreach (var r in s.Root.GetComponentsInChildren<Renderer>(true))
                r.gameObject.layer = (r.sharedMaterial && r.sharedMaterial.shader.name == "RogueHalla/Relief/Landscape") == ground ? Layer : 0;
        }

        static Vector3 At(float x, float y) => new Vector3(x, -Squash * y, 0);

        // ---- edges ----

        [TestCase(ShowcaseQuality.Low, 1, false)]
        [TestCase(ShowcaseQuality.Medium, 2, false)]
        [TestCase(ShowcaseQuality.High, 4, true)]
        [TestCase(ShowcaseQuality.Ultra, 4, true)]
        public void ThePipelineAndTheCameraFollowTheLevel(ShowcaseQuality level, int samples, bool smooth)
        {
            Assert.That(Pipeline, Is.Not.Null);
            var pipeline = Made(Object.Instantiate(Pipeline)); // a copy: the asset on disk is shared
            var camera = Made(new GameObject("Level camera")).AddComponent<Camera>(); camera.enabled = false; camera.allowMSAA = false;
            var data = camera.gameObject.AddComponent<UniversalAdditionalCameraData>();
            foreach (var before in new[] { ShowcaseQuality.Ultra, ShowcaseQuality.Low }) // levels change during a match, both ways
            {
                PictureSharpness.Apply(pipeline, camera, QualityTable.For(before));
                PictureSharpness.Apply(pipeline, camera, QualityTable.For(level));
                Assert.That(pipeline.msaaSampleCount, Is.EqualTo(samples), "samples after " + before);
                Assert.That(data.antialiasing, Is.EqualTo(smooth ? AntialiasingMode.SubpixelMorphologicalAntiAliasing : AntialiasingMode.None));
                Assert.That(camera.allowMSAA, Is.True, "a camera that forbids it draws one sample");
            }
            Assert.That(() => PictureSharpness.Apply(null, null, QualityTable.For(level)), Throws.Nothing, "no camera yet");
        }

        [Test]
        public void TheGameAndTheCameraToolBothApplyTheLevel()
        {
            string Code(string file) => File.ReadAllText(Path.Combine(Application.dataPath, file));
            string row = Regex.Match(Code("Scripts/Presentation/ShowcaseSettings.cs"), @"void ApplyRow\(\)[\s\S]*?\n        \}").Value;
            StringAssert.Contains("PictureSharpness.Apply(", row, "every change of level goes through ApplyRow");
            string shots = Code("Editor/Look/WorldShots.cs"); // the editor's pipeline asset stays at one sample
            StringAssert.Contains("PictureSharpness.Apply(", shots); StringAssert.Contains("= Picture(w, h)", shots);
        }

        [TestCase(1)] [TestCase(2)] [TestCase(4)]
        public void WorldShotsDrawsWithThePipelinesSamples(int samples)
        {
            var pipeline = Pipeline; int was = pipeline.msaaSampleCount; RenderTexture target = null;
            try { pipeline.msaaSampleCount = samples; target = WorldShots.Picture(64, 36); Assert.That(target.antiAliasing, Is.EqualTo(samples)); }
            finally { pipeline.msaaSampleCount = was; if (target) Object.DestroyImmediate(target); }
        }

        // ---- glass ----

        // A level plate of stone that covers the same 4 x 2.4 tiles of the screen whatever its height.
        MeshRenderer Plate(float height, Color32 paint, Material[] sheets)
        {
            float north = .6257795f * height / Squash;
            var mesh = Made(new Mesh { name = "Plate" });
            mesh.vertices = new[] { new Vector3(2, height, north + 2), new Vector3(6, height, north + 2), new Vector3(6, height, north + 5), new Vector3(2, height, north + 5) };
            mesh.normals = Enumerable.Repeat(Vector3.up, 4).ToArray(); mesh.uv = new Vector2[4];
            paint.a = 0; mesh.colors32 = Enumerable.Repeat(paint, 4).ToArray(); mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            var go = Made(new GameObject("Plate")); go.layer = Layer;
            go.transform.rotation = Quaternion.AngleAxis(Mathf.Asin(Squash) * Mathf.Rad2Deg, Vector3.right);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>(); r.sharedMaterials = sheets; r.sortingOrder = 1100; return r;
        }

        Material Stone(float coverage)
        {
            var paint = Made(new Texture2DArray(4, 4, 13, TextureFormat.RGBA32, false, true));
            for (int i = 0; i < 13; i++) paint.SetPixels32(Enumerable.Repeat(new Color32(199, 199, 199, 110), 16).ToArray(), i);
            paint.Apply();
            var stone = Made(new Material(Resources.Load<Shader>("Relief/Stone")));
            foreach (var name in new[] { "_People", "_Openings", "_Footing" }) stone.SetTexture(name, Texture2D.blackTexture);
            stone.SetTexture("_Paint", paint); stone.SetVector("_MapSize", new Vector4(1f / 16, 1f / 16, 16, 16)); stone.SetFloat("_Coverage", coverage);
            return stone;
        }

        Material[] Sheets(Material stone)
        {
            var sheets = SeeThrough.Sheets(stone); foreach (var m in sheets) if (m != stone) Made(m);
            Assert.That(sheets[0], Is.SameAs(stone), "the solid sheet stays the shared stone");
            return sheets;
        }

        Picture Plates(float coverage, bool low, bool high, Color behind)
        {
            var sheets = Sheets(Stone(coverage)); var shown = new List<MeshRenderer>();
            if (low) shown.Add(Plate(.3f, new Color32(40, 150, 60, 0), sheets));
            if (high) shown.Add(Plate(1.6f, new Color32(190, 70, 50, 0), sheets));
            var picture = Draw(4, -Squash * 3.5f, 144, 96, behind);
            foreach (var r in shown) Object.DestroyImmediate(r.gameObject);
            return picture;
        }

        [TestCase(.2f)] [TestCase(.5f)] [TestCase(.8f)]
        public void AHalfFadedSurfaceIsEvenGlassOverWhatIsBehindIt(float coverage)
        {
            NeedGraphics();
            var behind = new Color(.1f, .3f, .9f);
            Picture solid = Plates(1, false, true, behind), faded = Plates(coverage, false, true, behind), both = Plates(coverage, true, true, behind);
            Assert.That(Off(solid[72, 48], behind.linear), Is.GreaterThan(.05f), "the plate is in the picture");
            float worst = 0, inner = 0;
            for (int i = 0; i < solid.Pixels.Length; i++)
            {
                var wanted = Color.Lerp(behind.linear, solid.Pixels[i], coverage);
                worst = Mathf.Max(worst, Off(faded.Pixels[i], wanted)); inner = Mathf.Max(inner, Off(both.Pixels[i], faded.Pixels[i]));
            }
            TestContext.WriteLine("worst pixel " + worst + ", with a second surface behind " + inner);
            Assert.That(worst, Is.LessThan(.02f), "every pixel is the same mix; dots are all or nothing");
            Assert.That(inner, Is.LessThan(.02f), "only the nearest surface shows, not the inside of the stone");
        }

        [Test]
        public void SolidAndGoneStoneLookAsBefore()
        {
            NeedGraphics();
            var behind = new Color(.1f, .3f, .9f);
            Picture solid = Plates(1, true, true, behind), top = Plates(1, false, true, behind), gone = Plates(0, true, true, behind);
            Assert.That(solid.Pixels.Zip(top.Pixels, Off).Max(), Is.LessThan(.004f));
            Assert.That(gone.Pixels.Max(c => Off(c, behind.linear)), Is.LessThan(.004f));
        }

        static readonly string[] Forge = { "###..####", "#.......#", "#.......#", "#..###..#", "#..###...", "#........", "#########" };

        [Test]
        public void ARoofHalfWayThroughItsFadeHasNoDotPattern()
        {
            NeedGraphics();
            var s = Build(32, 32, RegionId.Fire, (x, y) => x > 2 && x < 12 && y > 2 && y < 10 && Forge[y - 3][x - 3] == '#');
            Show(s, false);
            var inside = At(6.5f, 5.5f);
            Picture Fade(float dt) { s.Relief.NoteActor(inside); s.Relief.Tick(dt); Show(s, false); return Draw(7.5f, -4.2f, 640, 480, Color.black); }
            Picture closed = Fade(0), half = Fade(1f / 16), open = Fade(9);
            bool Roof(int i) => Mathf.Abs(Grey(closed.Pixels[i]) - Grey(open.Pixels[i])) > .04f;
            int area = Enumerable.Range(0, closed.Pixels.Length).Count(Roof);
            float grain = Grain(i => Grey(half.Pixels[i]), 640, 480, Roof), calm = Mathf.Max(Grain(i => Grey(closed.Pixels[i]), 640, 480, Roof), Grain(i => Grey(open.Pixels[i]), 640, 480, Roof));
            TestContext.WriteLine("roof pixels " + area + ", steps half way " + grain + ", closed or open " + calm);
            Assert.That(area, Is.GreaterThan(8000), "the roof opens");
            Assert.That(grain, Is.LessThan(1.25f * calm + .001f), "half way is no rougher than closed or open");
        }

        // The same stepped rock twice, 24 tiles apart, with a fighter right behind each.
        const int FarWest = 12, FarEast = 36, Foot = 12;
        static bool Block(int x, int y) => y >= Foot && y < Foot + 3 && (Mathf.Abs(x - FarWest) < 3 || Mathf.Abs(x - FarEast) < 3) ||
            y == Foot - 1 && (x == FarWest + 2 || x == FarEast + 2);

        [Test]
        public void RockOpensOverEveryFighterWithoutDotsOrAStraightStep()
        {
            NeedGraphics();
            var s = Build(48, 24, RegionId.Sentenced, Block); Show(s, false);
            const int w = 480, h = 336; float up = -Squash * (Foot - .4f) + .6f;
            s.Relief.Tick(1); s.Relief.Tick(1); Show(s, false);
            float[] shut = Through(FarWest + .5f, up, w, h), shutEast = Through(FarEast + .5f, up, w, h);
            foreach (int x in new[] { FarWest, FarEast }) s.Relief.NoteActor(At(x + .5f, Foot - .35f));
            s.Relief.Tick(1f / 60); Show(s, false);
            float[] open = Through(FarWest + .5f, up, w, h), openEast = Through(FarEast + .5f, up, w, h);
            bool Rock(int i) => shut[i] < .01f;
            float[] seen = open.Select((v, i) => Rock(i) ? v : 0).ToArray(), seenEast = openEast.Select((v, i) => shutEast[i] < .01f ? v : 0).ToArray();
            float[] about = Blur(seen, w, h, 4); // how open it is hereabouts, dots or not
            float area = seen.Sum() / (Dots * Dots), east = seenEast.Sum() / (Dots * Dots), clearest = about.Max();
            float grain = Grain(i => seen[i], w, h, i => Rock(i) && about[i] > .1f && about[i] < .97f);
            float step = StraightStep(seen, Rock, w, h);
            TestContext.WriteLine("opened " + area + " and " + east + " square tiles, clearest " + clearest + ", dots " + grain + ", straight step " + step);
            Assert.That(shut.Count(v => v < .01f), Is.GreaterThan(3 * Dots * Dots), "the rock is in the picture and solid with nobody behind it");
            Assert.That(clearest, Is.GreaterThan(.6f), "the fighter behind the rock can be seen");
            Assert.That(Mathf.Min(area, east), Is.GreaterThan(.6f), "both fighters, not only the one in the middle of the screen");
            Assert.That(grain, Is.LessThan(.03f), "no dot pattern");
            Assert.That(step, Is.LessThan(.3f), "no edge along a tile border");
        }

        // Box mean of 2r + 1 pixels; the border keeps zero.
        static float[] Blur(float[] a, int w, int h, int r)
        {
            float[] rows = new float[a.Length], both = new float[a.Length]; float k = 1f / (2 * r + 1);
            for (int y = 0; y < h; y++)
            {
                double sum = 0;
                for (int x = 0; x < w; x++) { sum += a[y * w + x]; if (x > 2 * r) sum -= a[y * w + x - 2 * r - 1]; if (x >= 2 * r) rows[y * w + x - r] = (float)sum * k; }
            }
            for (int x = 0; x < w; x++)
            {
                double sum = 0;
                for (int y = 0; y < h; y++) { sum += rows[y * w + x]; if (y > 2 * r) sum -= rows[(y - 2 * r - 1) * w + x]; if (y >= 2 * r) both[(y - r) * w + x] = (float)sum * k; }
            }
            return both;
        }

        // The largest jump of the opening across three pixels, averaged along half a tile. The contact line of the rock's own
        // foot stays solid and is one pixel thin: it is filled from both sides first.
        static float StraightStep(float[] a, Func<int, bool> rock, int w, int h)
        {
            const int run = Dots / 2; float worst = 0; var last = new Queue<float>();
            foreach (var (along, across, m, n) in new[] { (1, w, w, h), (w, 1, h, w) })
                for (int k = 4; k < n - 4; k++)
                {
                    float sum = 0; last.Clear();
                    for (int j = 0; j < m; j++)
                    {
                        int i = j * along + k * across; bool inside = true;
                        for (int q = -4; q <= 4; q++) inside &= rock(i + q * across);
                        if (!inside) { last.Clear(); sum = 0; continue; }
                        float Filled(int p) => Mathf.Max(a[p], Mathf.Min(a[p - 2 * across], a[p + 2 * across]));
                        float d = .5f * (Filled(i + across) + Filled(i + 2 * across) - Filled(i - across) - Filled(i - 2 * across));
                        last.Enqueue(d); sum += d; if (last.Count > run) sum -= last.Dequeue();
                        if (last.Count == run) worst = Mathf.Max(worst, Mathf.Abs(sum) / run);
                    }
                }
            return worst;
        }

        [Test]
        public void StoneAwayFromFightersIsDrawnOnce()
        {
            NeedGraphics();
            var s = Build(48, 24, RegionId.Sentenced, Block);
            int Extra() => s.Root.GetComponentsInChildren<MeshRenderer>(true).Count(r => r.sharedMaterials.Length > 1);
            s.Relief.NoteActor(At(FarWest + .5f, Foot - .35f)); s.Relief.Tick(1f / 60);
            Assert.That(Extra(), Is.GreaterThan(0), "the rock at the fighter carries its glass");
            for (int i = 0; i < 90; i++) s.Relief.Tick(1f / 30);
            Assert.That(Extra(), Is.Zero, "three seconds after he left");
        }

        // ---- ground ----

        [TestCase(RegionId.Holy)] [TestCase(RegionId.Frost)] [TestCase(RegionId.Fire)]
        public void TheGroundIsTheSameWhereverThePlayerStands(RegionId region)
        {
            NeedGraphics();
            Shader.SetGlobalFloat("_RhBrushLines", 1); Shader.SetGlobalFloat("_RhGroundSteps", 12);
            var s = Build(48, 40, region, (x, y) => false); Show(s, true);
            const int w = 768, h = 480; int right = 5 * Dots, down = 3 * Dots;
            Picture View(float x, float y) { s.Relief.NoteActor(At(x, y)); s.Relief.Tick(1f / 60); Show(s, true); return Draw(x, -y * Squash, w, h, Color.black); }
            Picture here = View(20, 18), there = View(20 + 5, 18 + 3 / Squash);
            float worst = 0; double sum = 0; int n = 0;
            for (int y = down; y < h; y++)
            for (int x = right; x < w; x++, n++) { float d = Off(here[x, y - down], there[x - right, y]); worst = Mathf.Max(worst, d); sum += d; }
            TestContext.WriteLine("mean difference " + sum / n + ", worst " + worst);
            Assert.That(here.Pixels.Average(Grey), Is.GreaterThan(.02f), "the ground is in the picture");
            Assert.That(sum / n, Is.LessThan(.0005), "moved five tiles east and three down, the same ground");
        }

        [TestCase(RegionId.Holy)] [TestCase(RegionId.Frost)]
        public void SandAndSnowShowSoftBrushLinesThatRunWithTheWind(RegionId region)
        {
            NeedGraphics();
            Shader.SetGlobalFloat("_RhGroundSteps", 12);
            var s = Build(48, 40, region, (x, y) => false); Show(s, true);
            const int w = 960, h = 640;
            Picture Lines(float strength) { Shader.SetGlobalFloat("_RhBrushLines", strength); return Draw(24, -20 * Squash, w, h, Color.black); }
            Picture without = Lines(0), with = Lines(1);
            float[] line = with.Pixels.Zip(without.Pixels, (a, b) => Grey(a) / Mathf.Max(.001f, Grey(b)) - 1).ToArray();
            float mean = line.Average(), strength = Mathf.Sqrt(line.Average(v => (v - mean) * (v - mean)));
            float a16 = WindGround.Dir16(4, region) * Mathf.PI / 8; var wind = new Vector2(Mathf.Cos(a16), Mathf.Sin(a16));
            // The wide strokes, half a tile and up; the finer lines under them follow the drawing instead.
            float[] wide = Blur(line, w, h, Dots / 4); double along = 0, across = 0;
            for (int y = 20; y < h - 20; y++)
            for (int x = 20; x < w - 20; x++)
            {
                int i = y * w + x; var slope = new Vector2(wide[i + 1] - wide[i - 1], -Squash * (wide[i + w] - wide[i - w]));
                float a = Vector2.Dot(slope, wind), b = Vector2.Dot(slope, new Vector2(-wind.y, wind.x)); along += a * a; across += b * b;
            }
            float longer = (float)Math.Sqrt(across / Math.Max(1e-12, along));
            TestContext.WriteLine("strength " + strength + ", mean " + mean + ", steeper across the wind than along it by " + longer);
            Assert.That(strength, Is.InRange(.017f, .055f), "visible, and no stronger than the approved picture");
            Assert.That(Mathf.Abs(mean), Is.LessThan(.03f), "the ground is not darker or lighter");
            Assert.That(longer, Is.GreaterThan(1.25f), "the lines are long in the wind's direction");
        }

        [Test]
        public void BrushLinesAreForHighAndUltra()
        {
            var was = AtmosphereQuality.EffectiveQuality();
            try
            {
                foreach (var (level, lines) in new[] { (ShowcaseQuality.Ultra, 1f), (ShowcaseQuality.Low, 0f), (ShowcaseQuality.High, 1f), (ShowcaseQuality.Medium, 0f) })
                { AtmosphereQuality.ApplyPreset(level, false); Assert.That(AtmosphereQuality.BrushLines, Is.EqualTo(lines), level.ToString()); }
            }
            finally { AtmosphereQuality.ApplyPreset(was, false); }
            string code = Regex.Replace(File.ReadAllText(Path.Combine(Application.dataPath, "Scripts/View/Atmosphere/RegionAtmosphere.cs")), @"\s+", "");
            StringAssert.Contains("Shader.SetGlobalFloat(\"_RhBrushLines\",AtmosphereQuality.BrushLines)", code);
        }
    }
}
