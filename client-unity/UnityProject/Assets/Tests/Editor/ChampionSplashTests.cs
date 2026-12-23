using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Roguehalla.Client.Tests
{
    /// <summary>
    /// P-UI-SPLASH-1: the launch screen shows the chosen champion, large, standing still in the key pose of their attack over the sliding
    /// landscape, in ink that flows slowly in a loop. The numbers are floors for a readable picture; the look is approved from pictures.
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

        /// <summary>The finished picture of a champion. Without a graphics device nothing is drawn; editmode.sh runs these cases again on one.</summary>
        void Settle(int faction, bool still = false)
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) Assert.Ignore("needs a graphics device");
            _view.SetFaction(faction); Play(4f, still);
        }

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
        public void TheChosenChampionFillsThePicture(int faction)
        {
            Open(); Settle(faction);
            var splash = _view.Splash;
            Assert.AreEqual(Names[faction], splash.Champion);
            var ink = Ink(Read(splash.Figure), splash.Figure.width, out float share);
            Assert.Greater(share, .05f, "there is a figure");
            Assert.That(ink.yMin, Is.GreaterThan(1), "nothing is cut below"); Assert.That(ink.yMax, Is.LessThan(splash.Figure.height - 1), "nothing is cut above");
            Assert.That(ink.xMin, Is.GreaterThan(1)); Assert.That(ink.xMax, Is.LessThan(splash.Figure.width - 1));
            var panel = Pixels(Panel(splash.Figure).rectTransform); var frame = Pixels(splash.Frame);
            float tall = panel.height * ink.height / splash.Figure.height;
            TestContext.WriteLine(Names[faction] + " stands " + tall / frame.height + " of the area");
            Assert.That(tall / frame.height, Is.InRange(.62f, 1f), "a large portrait");
            // The action reaches far, but not over the menu's controls.
            var figure = Read(splash.Figure); var menu = Pixels(_view.Panel); int under = 0, all = 0;
            for (int v = 0; v < splash.Figure.height; v += 2) for (int u = 0; u < splash.Figure.width; u += 2)
            {
                if (figure[v * splash.Figure.width + u].a < .5f) continue;
                all++; if (menu.Contains(new Vector2Int(panel.x + u * panel.width / splash.Figure.width, panel.y + v * panel.height / splash.Figure.height))) under++;
            }
            Assert.Less(under / (float)all, .01f, "the champion stays off the panel");
            Assert.That(panel.y + panel.height * ink.yMin / splash.Figure.height, Is.GreaterThanOrEqualTo(0), "the boots are in the window");
        }

        /// <summary>The area right of the panel without the champion, a few pixels clear of the outline.</summary>
        List<int> Around()
        {
            var area = Pixels(_view.Splash.Frame); var panel = Pixels(Panel(_view.Splash.Figure).rectTransform); var figure = Read(_view.Splash.Figure);
            int fw = _view.Splash.Figure.width, fh = _view.Splash.Figure.height, w = _width / 2; var list = new List<int>();
            bool On(int x, int y)
            {
                int u = (x - panel.x) * fw / panel.width, v = (y - panel.y) * fh / panel.height;
                return u >= 0 && v >= 0 && u < fw && v < fh && figure[v * fw + u].a > .02f;
            }
            for (int y = area.yMin; y < area.yMax; y += 2) for (int x = area.xMin; x < area.xMax; x += 2)
                if (!On(x, y) && !On(x - 12, y) && !On(x + 12, y) && !On(x, y - 12) && !On(x, y + 12)) list.Add(y * w + x);
            return list;
        }

        static float Apart(Color a, Color b) => Mathf.Max(Mathf.Abs(a.r - b.r), Mathf.Abs(a.g - b.g), Mathf.Abs(a.b - b.b));

        [TestCase(0)] [TestCase(1)] [TestCase(2)] [TestCase(3)] [TestCase(4)]
        public void TheInkBehindMovesSlowly(int faction)
        {
            Open(); Settle(faction); var around = Around();
            Color[] dark = Screen(Color.black), light = Screen(Color.white);
            var ink = around.Where(i => light[i].g - dark[i].g < .4f).ToList(); float share = ink.Count / (float)around.Count;
            var first = Screen(Color.grey); Play(1 / 30f); var next = Screen(Color.grey); Play(5f); var later = Screen(Color.grey);
            float step = around.Count(i => Apart(first[i], next[i]) > .08f) / (float)around.Count, drift = ink.Count(i => Apart(first[i], later[i]) > .03f) / (float)ink.Count;
            TestContext.WriteLine(Names[faction] + ": ink on " + share + ", one frame changes " + step + ", five seconds change " + drift + " of it");
            Assert.That(share, Is.InRange(.1f, .6f), "ink round the champion");
            Assert.Greater(drift, .1f, "the colours move");
            // Moss has turning coils on both sides and running rats (owner 2026-12-23): more of the picture moves, not faster. Measured .025.
            Assert.Less(step, faction == 2 ? .03f : .02f, "slowly, without flicker");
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
            Assert.Greater(clear / count, .3f, "the landscape can be seen");
            Assert.Greater(open / (float)count, .22f, "and part of it is not covered at all");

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
                Settle(f); Vector3 sum = default; float weight = 0; var picture = Screen(Color.grey);
                foreach (int i in Around())
                {
                    var p = picture[i]; float s = Mathf.Max(p.r, p.g, p.b) - Mathf.Min(p.r, p.g, p.b);
                    if (s > .15f) { sum += s * new Vector3(p.r, p.g, p.b); weight += s; }
                }
                Assert.Greater(weight, 0, Names[f] + " is painted in colour, not only black"); hue[f] = (sum / weight).normalized;
            }
            for (int a = 0; a < 5; a++) for (int b = a + 1; b < 5; b++)
                Assert.Greater(Vector3.Angle(hue[a], hue[b]), 12f, Names[a] + " and " + Names[b]);
        }

        /// <summary>The share of the figure's pixels that differ between two pictures of it.</summary>
        static float Moved(Color[] a, Color[] b)
        {
            int body = 0, moved = 0;
            for (int p = 0; p < a.Length; p++)
            {
                if (a[p].a < .5f && b[p].a < .5f) continue;
                body++; if (Apart(a[p], b[p]) + Mathf.Abs(a[p].a - b[p].a) > .06f) moved++;
            }
            return body == 0 ? 1 : moved / (float)body;
        }

        // The owner, 2026-12-22: "stop the character movement and just have the ink slowly move". A flame in the hand may flicker.
        [TestCase(0)] [TestCase(1)] [TestCase(2)] [TestCase(3)] [TestCase(4)]
        public void TheChampionStandsStillInItsActionPose(int faction)
        {
            Open(); Settle((faction + 1) % 5);
            var splash = _view.Splash; _view.SetFaction(faction); Play(1f);
            var held = Read(splash.Figure); float moved = 0;
            Assert.Greater(held.Count(c => c.a > .5f) / (float)held.Length, .05f, "there is a figure");
            for (int i = 0; i < 20; i++) { Play(1f); moved = Mathf.Max(moved, Moved(held, Read(splash.Figure))); }
            splash.Plain = true; Play(1.5f); float stance = Overlap(held, Read(splash.Figure)); splash.Plain = false;
            TestContext.WriteLine(Names[faction] + ": in twenty seconds " + moved + " of the champion changes, shares " + stance + " with standing");
            Assert.Less(moved, .03f, "a second after the pick the champion stands, and stays so");
            // Moss's cloak hides most of the pose; the still the owner approved shares .743 with standing.
            Assert.Less(stance, faction == 2 ? .78f : .72f, "it is an action pose, not a stance");
        }

        // "in a repeated looping slow motion. No sudden motions", and since 2026-12-23 "Have the ink move around": it travels in
        // every quarter second. Measured on Varr and Eldra: .034 to .062; ink that only swells in place stayed under .018.
        [TestCase(0)] [TestCase(1)] [TestCase(2)] [TestCase(3)] [TestCase(4)]
        public void TheInkRunsInOneSlowLoopWithoutAJump(int faction)
        {
            Assert.That(ChampionSplash.LoopSeconds, Is.InRange(12f, 24f));
            Open(); Settle(faction); var around = Around();
            float start = _now; var first = Screen(Color.grey); var last = first; float jump = 0, away = 0, when = 0, least = 1;
            Assert.Greater(around.Count(i => Apart(first[i], Color.grey) > .1f) / (float)around.Count, .1f, "there is ink");
            for (int i = 1; i * .25f < ChampionSplash.LoopSeconds + 2; i++)
            {
                Play(start + i * .25f - _now); var now = Screen(Color.grey);
                float step = around.Count(p => Apart(last[p], now[p]) > .15f) / (float)around.Count;
                if (step > jump) { jump = step; when = i * .25f; }
                least = Mathf.Min(least, step);
                away = Mathf.Max(away, around.Count(p => Apart(first[p], now[p]) > .1f) / (float)around.Count); last = now;
            }
            float turn = start + 2 * ChampionSplash.LoopSeconds;
            _view.Splash.Draw(start, false); first = Screen(Color.grey); _view.Splash.Draw(turn, false); var again = Screen(Color.grey);
            float seam = around.Count(p => Apart(first[p], again[p]) > .06f) / (float)around.Count;
            TestContext.WriteLine(Names[faction] + ": largest change in a quarter second " + jump + " at " + when + " s, smallest " + least + ", farthest from the start " + away + ", after two loops " + seam);
            Assert.Less(jump, faction == 2 ? .1f : .08f, "no sudden motion"); Assert.Greater(least, .02f, "the ink never stands still");
            Assert.That(away, Is.InRange(.02f, .5f), "the ink moves, and stays near the painted picture");
            Assert.Less(seam, .01f, "the loop closes");
        }

        [Test]
        public void ANewChoiceFadesInWithoutAJump()
        {
            Open(); Settle(0); var around = Around(); _view.SetFaction(1);
            var last = Screen(Color.grey); float jump = 0;
            for (int i = 0; i < 36; i++)
            {
                Play(1 / 60f); var now = Screen(Color.grey);
                jump = Mathf.Max(jump, around.Count(p => Apart(last[p], now[p]) > .25f) / (float)around.Count); last = now;
            }
            Assert.AreEqual("Varr", _view.Splash.Champion);
            // One loop later the ink is where it is now, so only the fade can make a difference.
            float at = _now - 1 / 30f; Play(3f); _view.Splash.Draw(at + ChampionSplash.LoopSeconds, false); var done = Screen(Color.grey);
            float left = around.Count(p => Apart(last[p], done[p]) > .15f) / (float)around.Count;
            TestContext.WriteLine("largest change in one frame " + jump + ", still to come after a second " + left);
            Assert.Less(jump, .05f, "a soft fade"); Assert.Less(left, .08f, "and it is over within about a second");
        }

        [Test]
        public void ReducedMotionShowsTheFinishedPictureAtOnceAndHoldsIt()
        {
            Open(); Settle(0, true);
            _view.SetFaction(3); _view.Splash.Draw(_now += .03f, true); _view.Splash.Draw(_now += .03f, true);
            Assert.AreEqual("Torven", _view.Splash.Champion);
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
            Assert.IsNotNull(splash.Figure, "the champion is drawn"); Assert.IsTrue(splash.Figure.IsCreated());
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
