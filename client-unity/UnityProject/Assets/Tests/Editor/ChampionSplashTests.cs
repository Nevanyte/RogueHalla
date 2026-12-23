using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Roguehalla.Client.Tests
{
    /// <summary>
    /// P-UI-SPLASH-1: the launch screen shows the chosen champion, full height and live, over the sliding landscape, in front of an ink
    /// painting of the same champion's attack. The numbers are floors for a readable picture; the look is approved from pictures.
    /// </summary>
    public sealed class ChampionSplashTests
    {
        static readonly string[] Names = { "Eldra", "Varr", "Moss", "Torven", "Solvi" };
        GameObject _canvas, _owner, _eye;
        RectTransform _root;
        LaunchScreenView _view;
        Camera _cam;
        bool _art;
        float _now;
        int _width, _height;

        [SetUp]
        public void SetUp() { _art = WindowSizeSweep.Sculpture(true); _now = 100; }

        [TearDown]
        public void TearDown()
        {
            foreach (var o in new[] { _owner, _canvas, _eye }) if (o != null) Object.DestroyImmediate(o);
            WindowSizeSweep.Sculpture(_art);
        }

        void Open(int width = 1920, int height = 1080)
        {
            _canvas = new GameObject("Splash menu", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            _canvas.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            _root = (RectTransform)_canvas.transform;
            _root.position = new Vector3(0, 0, 500);
            var menu = (RectTransform)new GameObject("JoinMenu", typeof(RectTransform)).transform;
            menu.SetParent(_root, false);
            menu.anchorMin = Vector2.zero; menu.anchorMax = Vector2.one; menu.offsetMin = menu.offsetMax = Vector2.zero;
            _owner = new GameObject("Splash owner");
            _view = _owner.AddComponent<LaunchScreenView>();
            _view.Build(menu);
            _eye = new GameObject("Splash eye");
            _cam = _eye.AddComponent<Camera>();
            _cam.enabled = false; _cam.orthographic = true; _cam.clearFlags = CameraClearFlags.SolidColor; _cam.allowHDR = false;
            _cam.transform.position = new Vector3(0, 0, 400); _cam.nearClipPlane = 1; _cam.farClipPlane = 300;
            _eye.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = false;
            Resize(width, height);
            _view.SetVeil(0f);
            _view.ShowArea(true);
        }

        void Resize(int width, int height)
        {
            _width = width; _height = height;
            float factor = HudLayout.CanvasScalerFactor(width, height);
            _root.sizeDelta = new Vector2(width / factor, height / factor);
            _view.StageScaler.Apply(width, height, factor);
            _cam.orthographicSize = _root.sizeDelta.y / 2; _cam.aspect = width / (float)height;
            Canvas.ForceUpdateCanvases();
        }

        void Play(float seconds, bool still = false)
        {
            for (float end = _now + seconds; _now < end; _now += 1 / 30f) _view.Splash.Draw(_now, still);
        }

        void Settle(int faction, bool still = false) { _view.SetFaction(faction); Play(4f, still); }

        static Color[] Read(RenderTexture texture)
        {
            Assert.IsTrue(texture && texture.IsCreated(), "the picture is drawn");
            var before = RenderTexture.active; RenderTexture.active = texture;
            var copy = new Texture2D(texture.width, texture.height, TextureFormat.RGBA32, false);
            copy.ReadPixels(new Rect(0, 0, texture.width, texture.height), 0, 0); RenderTexture.active = before;
            var pixels = copy.GetPixels(); Object.DestroyImmediate(copy);
            return pixels;
        }

        /// <summary>The whole menu at half size over one flat colour.</summary>
        Color[] Screen(Color behind)
        {
            Canvas.ForceUpdateCanvases();
            var target = new RenderTexture(_width / 2, _height / 2, 24, RenderTextureFormat.ARGB32);
            _cam.backgroundColor = behind; _cam.targetTexture = target; _cam.Render();
            var pixels = Read(target);
            _cam.targetTexture = null; target.Release(); Object.DestroyImmediate(target);
            return pixels;
        }

        /// <summary>A rect of the menu in half-size window pixels from the lower left.</summary>
        RectInt Pixels(RectTransform item)
        {
            var r = WindowSizeSweep.In(_root, item); float k = _width / 2 / _root.sizeDelta.x;
            int x0 = Mathf.Clamp(Mathf.RoundToInt(r.xMin * k), 0, _width / 2), x1 = Mathf.Clamp(Mathf.RoundToInt(r.xMax * k), 0, _width / 2);
            int y0 = Mathf.Clamp(Mathf.RoundToInt(r.yMin * k), 0, _height / 2), y1 = Mathf.Clamp(Mathf.RoundToInt(r.yMax * k), 0, _height / 2);
            return new RectInt(x0, y0, x1 - x0, y1 - y0);
        }

        static Rect Ink(Color[] pixels, int width, out float share)
        {
            int height = pixels.Length / width, x0 = width, x1 = -1, y0 = height, y1 = -1, n = 0;
            for (int i = 0; i < pixels.Length; i++)
                if (pixels[i].a > .5f) { int x = i % width, y = i / width; n++; x0 = Math.Min(x0, x); x1 = Math.Max(x1, x); y0 = Math.Min(y0, y); y1 = Math.Max(y1, y); }
            share = n / (float)pixels.Length;
            return n == 0 ? Rect.zero : Rect.MinMaxRect(x0, y0, x1 + 1, y1 + 1);
        }

        static float Overlap(Color[] a, Color[] b)
        {
            int both = 0, any = 0;
            for (int i = 0; i < a.Length; i++) { bool p = a[i].a > .5f, q = b[i].a > .5f; if (p && q) both++; if (p || q) any++; }
            return any == 0 ? 1 : both / (float)any;
        }

        RawImage Panel(Texture texture)
        {
            var panel = _view.Splash.Frame.GetComponentsInChildren<RawImage>(false).FirstOrDefault(p => p.texture == texture && p.enabled);
            Assert.IsNotNull(panel, "the picture stands in the menu");
            return panel;
        }

        [Test]
        public void TheMenuOpensOnTheChampionAndTheHallIsOnePressAway()
        {
            Open();
            var splash = _view.Splash;
            Assert.IsTrue(splash.IsVisible); Assert.IsFalse(_view.Atrium.IsVisible); Assert.IsFalse(_view.HallOpen);
            Assert.IsNotNull(_view.HallToggle, "a button opens the hall");
            Assert.IsTrue(_view.HallToggle.gameObject.activeInHierarchy && _view.HallToggle.IsInteractable());
            _view.HallToggle.onClick.Invoke();
            Assert.IsTrue(_view.HallOpen); Assert.IsTrue(_view.Atrium.IsVisible); Assert.IsFalse(splash.IsVisible);
            Assert.That(_view.Atrium.Room.GetComponentsInChildren<Button>(false).Length, Is.EqualTo(13), "every station is there");
            _view.ShowArea(false);
            Assert.IsFalse(_view.Atrium.IsVisible); Assert.IsFalse(splash.IsVisible);
            _view.ShowArea(true);
            Assert.IsTrue(_view.Atrium.IsVisible, "a hub panel does not close the hall");
            _view.HallToggle.onClick.Invoke();
            Assert.IsFalse(_view.HallOpen); Assert.IsFalse(_view.Atrium.IsVisible); Assert.IsTrue(splash.IsVisible);
        }

        [TestCase(0)] [TestCase(1)] [TestCase(2)] [TestCase(3)] [TestCase(4)]
        public void TheChosenChampionStandsFullHeight(int faction)
        {
            Open(); Settle(faction);
            var splash = _view.Splash;
            Assert.AreEqual(Names[faction], splash.Champion);
            var ink = Ink(Read(splash.Figure), splash.Figure.width, out float share);
            Assert.Greater(share, .05f, "there is a figure");
            Assert.That(ink.yMin, Is.GreaterThan(1), "the boots are not cut"); Assert.That(ink.yMax, Is.LessThan(splash.Figure.height - 1), "the head is not cut");
            Assert.That(ink.xMin, Is.GreaterThan(1)); Assert.That(ink.xMax, Is.LessThan(splash.Figure.width - 1));
            var panel = Pixels(Panel(splash.Figure).rectTransform); var frame = Pixels(splash.Frame);
            float tall = panel.height * ink.height / splash.Figure.height;
            TestContext.WriteLine(Names[faction] + " stands " + tall / frame.height + " of the area");
            Assert.That(tall / frame.height, Is.InRange(.68f, 1f), "a full-height portrait");
            Assert.That(panel.y + panel.height * ink.yMin / splash.Figure.height, Is.GreaterThanOrEqualTo(0), "the boots are in the window");
        }

        [TestCase(0)] [TestCase(1)] [TestCase(2)] [TestCase(3)] [TestCase(4)]
        public void ThePaintingBehindIsTheSameChampionLargerAndInAnotherPose(int faction)
        {
            Open(); Settle(faction);
            var splash = _view.Splash;
            Color[] live = Read(splash.Figure), ink = Read(splash.Painting);
            var a = Ink(live, splash.Figure.width, out _); var b = Ink(ink, splash.Painting.width, out float share);
            Assert.Greater(share, .05f, "there is a painting");
            RawImage front = Panel(splash.Figure), behind = Panel(splash.Painting);
            Assert.Less(behind.transform.GetSiblingIndex(), front.transform.GetSiblingIndex(), "the painting is behind the champion");
            var fr = Pixels(front.rectTransform); var br = Pixels(behind.rectTransform);
            float figure = fr.height * a.height / splash.Figure.height * fr.width * a.width / splash.Figure.width;
            float painting = br.height * b.height / splash.Painting.height * br.width * b.width / splash.Painting.width;
            TestContext.WriteLine(Names[faction] + " painting is " + painting / figure + " times the figure");
            Assert.Greater(painting / figure, 1.35f);
            // Ink, not a second portrait: the tones gather in a few steps.
            var tones = new int[16]; int n = 0;
            foreach (var p in ink) if (p.a > .8f) { tones[Mathf.Min(15, (int)(Mathf.Max(p.r, p.g, p.b) * 16))]++; n++; }
            float three = tones.OrderByDescending(t => t).Take(5).Sum() / (float)n;
            Assert.Greater(three, .6f, "two or three tones");
        }

        [TestCase(0)] [TestCase(1)] [TestCase(2)] [TestCase(3)] [TestCase(4)]
        public void TheLandscapeShowsAndTheChampionStandsOutFromIt(int faction)
        {
            Open(); Settle(faction);
            Color[] dark = Screen(Color.black), light = Screen(Color.white);
            var area = Pixels(_view.Splash.Frame); int w = _width / 2;
            float clear = 0; int open = 0, count = 0;
            for (int y = area.yMin; y < area.yMax; y += 2)
            for (int x = area.xMin; x < area.xMax; x += 2)
            {
                float through = Mathf.Clamp01(light[y * w + x].g - dark[y * w + x].g);
                clear += through; if (through > .6f) open++; count++;
            }
            TestContext.WriteLine(Names[faction] + ": " + clear / count + " of the landscape shows, " + open / (float)count + " of the area is open");
            Assert.Greater(clear / count, .38f, "the landscape can be seen");
            Assert.Greater(open / (float)count, .3f, "and part of it is not covered at all");

            // Just inside and just outside the champion's outline the picture differs in brightness or colour, whatever ground is behind.
            var panel = Pixels(Panel(_view.Splash.Figure).rectTransform); var figure = Read(_view.Splash.Figure);
            int fw = _view.Splash.Figure.width, fh = _view.Splash.Figure.height;
            bool On(int x, int y)
            {
                int u = (x - panel.x) * fw / panel.width, v = (y - panel.y) * fh / panel.height;
                return u >= 0 && v >= 0 && u < fw && v < fh && figure[v * fw + u].a > .5f;
            }
            foreach (var ground in new[] { new Color(.35f, .35f, .35f), new Color(.75f, .7f, .6f) })
            {
                var picture = Screen(ground); var steps = new List<float>();
                for (int y = Math.Max(8, panel.yMin); y < Math.Min(_height / 2 - 8, panel.yMax); y += 2)
                for (int x = Math.Max(8, panel.xMin); x < Math.Min(w - 8, panel.xMax); x++)
                {
                    if (!On(x, y) || On(x - 1, y) == On(x + 1, y)) continue;
                    int away = On(x - 1, y) ? 1 : -1;
                    if (On(x + 5 * away, y) || !On(x - 4 * away, y)) continue;
                    Color a = picture[y * w + x - 4 * away], b = picture[y * w + x + 5 * away];
                    steps.Add(Mathf.Max(Mathf.Abs(a.grayscale - b.grayscale), .6f * Mathf.Max(Mathf.Abs(a.r - b.r), Mathf.Abs(a.g - b.g), Mathf.Abs(a.b - b.b))));
                }
                Assert.Greater(steps.Count, 60, "the outline was found"); steps.Sort();
                TestContext.WriteLine("  outline step on " + ground.r + ": " + steps[steps.Count / 2]);
                Assert.Greater(steps[steps.Count / 2], .14f, "the champion stands out");
            }
        }

        [Test]
        public void EveryRegionHasItsOwnColour()
        {
            Open(); var hue = new Vector3[5];
            for (int f = 0; f < 5; f++)
            {
                Settle(f); Vector3 sum = default; float weight = 0;
                foreach (var p in Read(_view.Splash.Painting))
                {
                    float s = Mathf.Max(p.r, p.g, p.b) - Mathf.Min(p.r, p.g, p.b);
                    if (p.a > .5f && s > .15f) { sum += s * new Vector3(p.r, p.g, p.b); weight += s; }
                }
                Assert.Greater(weight, 0, Names[f] + " is painted in colour, not only black"); hue[f] = (sum / weight).normalized;
            }
            for (int a = 0; a < 5; a++) for (int b = a + 1; b < 5; b++)
                Assert.Greater(Vector3.Angle(hue[a], hue[b]), 12f, Names[a] + " and " + Names[b]);
        }

        [TestCase(0)] [TestCase(1)] [TestCase(2)] [TestCase(3)] [TestCase(4)]
        public void APickPlaysTheAttackOnceAndThenTheChampionStands(int faction)
        {
            Open(); Settle((faction + 1) % 5);
            _view.SetFaction(faction);
            bool acted = false; var poses = new List<Color[]>();
            for (int i = 0; i < 14; i++) { Play(.15f); if (_view.Splash.Acting) { acted = true; poses.Add(Read(_view.Splash.Figure)); } }
            Assert.IsTrue(acted, "the attack is played");
            Play(1.6f); Assert.IsFalse(_view.Splash.Acting, "once");
            var stand = Read(_view.Splash.Figure);
            float least = poses.Min(p => Overlap(p, stand));
            TestContext.WriteLine(Names[faction] + " attack and stance share " + least);
            Assert.Less(least, .8f, "the attack is another pose");
            Play(1.1f); var later = Read(_view.Splash.Figure);
            Assert.Greater(Overlap(stand, later), .8f, "then the champion stands");
            Assert.Less(stand.Zip(later, (p, q) => p == q).Count(same => same) / (float)stand.Length, .9999f, "and breathes");
            for (float t = 0; t < 6; t += .5f) { Play(.5f); Assert.IsFalse(_view.Splash.Acting, "a stance is left alone"); }
        }

        [Test]
        public void ReducedMotionShowsTheFinishedPictureAtOnceAndHoldsIt()
        {
            Open(); Settle(0, true);
            _view.SetFaction(3); _view.Splash.Draw(_now += .03f, true); _view.Splash.Draw(_now += .03f, true);
            Assert.AreEqual("Torven", _view.Splash.Champion); Assert.IsFalse(_view.Splash.Acting);
            var first = Screen(Color.grey); Play(2.5f, true); var second = Screen(Color.grey);
            int changed = first.Zip(second, (a, b) => Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b) > .02f).Count(c => c);
            Assert.That(changed / (float)first.Length, Is.LessThan(.001f));
        }

        [Test]
        public void ThePictureTakesNoClicksAndNamesTheChampion()
        {
            foreach (var size in WindowSizeSweep.Sizes)
            {
                TearDown(); SetUp(); Open(size.x, size.y);
                for (int f = 0; f < 5; f++)
                {
                    _view.SetFaction(f); Play(.1f, true); Canvas.ForceUpdateCanvases(); string at = Names[f] + " in " + size.x + "x" + size.y;
                    foreach (var graphic in _view.Splash.Frame.GetComponentsInChildren<Graphic>(true))
                        Assert.IsTrue(!graphic.raycastTarget || graphic.GetComponentInParent<Button>(), graphic.name + " takes clicks");
                    var labels = _view.Splash.Frame.GetComponentsInChildren<TMP_Text>(false).Where(t => t.enabled && t.text.Length > 0).ToList();
                    var name = labels.FirstOrDefault(t => t.text.IndexOf(Names[f], StringComparison.OrdinalIgnoreCase) >= 0);
                    Assert.IsNotNull(name, at + ": the name is shown");
                    float factor = HudLayout.CanvasScalerFactor(size.x, size.y); var window = new Rect(Vector2.zero, _root.sizeDelta);
                    var panel = WindowSizeSweep.In(_root, _view.Panel);
                    foreach (var label in labels)
                    {
                        Assert.That(WindowSizeSweep.Pixels(_root, label) * factor, Is.GreaterThanOrEqualTo(WindowSizeSweep.MinTextPx - .05f), at + ": " + label.text);
                        var ink = WindowSizeSweep.Ink(_root, label);
                        Assert.IsFalse(WindowSizeSweep.Collide(ink, panel), at + ": '" + label.text + "' is under the panel");
                        Assert.That(ink.xMin >= -1 && ink.yMin >= -1 && ink.xMax <= window.xMax + 1 && ink.yMax <= window.yMax + 1, at + ": '" + label.text + "' leaves the window");
                    }
                    var toggle = WindowSizeSweep.In(_root, (RectTransform)_view.HallToggle.transform);
                    Assert.IsFalse(WindowSizeSweep.Collide(toggle, panel), at + ": the hall button is under the panel");
                    Assert.IsFalse(WindowSizeSweep.Collide(toggle, WindowSizeSweep.Ink(_root, name)), at + ": the hall button covers the name");
                }
            }
        }

        [Test]
        public void ClosingTheMenuReleasesThePicture()
        {
            var before = Resources.FindObjectsOfTypeAll<RenderTexture>().Where(t => t.IsCreated()).ToList();
            Open(); Settle(2); var splash = _view.Splash;
            Assert.IsTrue(splash.Figure.IsCreated() && splash.Painting.IsCreated());
            _view.ShowArea(false);
            Assert.IsTrue(!splash.Figure || !splash.Figure.IsCreated()); Assert.IsTrue(!splash.Painting || !splash.Painting.IsCreated());
            _view.ShowArea(true); Play(.2f);
            Assert.IsTrue(splash.Figure.IsCreated(), "and it comes back");
            Object.DestroyImmediate(_owner); Object.DestroyImmediate(_canvas); Object.DestroyImmediate(_eye);
            var left = Resources.FindObjectsOfTypeAll<RenderTexture>().Where(t => t.IsCreated() && !before.Contains(t) && t.name.StartsWith("Splash")).Select(t => t.name).ToArray();
            Assert.IsEmpty(left);
            Assert.IsEmpty(Resources.FindObjectsOfTypeAll<GameObject>().Where(g => g.name.StartsWith("Splash")).Select(g => g.name).ToArray());
        }
    }
}
