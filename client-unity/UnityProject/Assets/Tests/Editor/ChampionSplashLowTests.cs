using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Roguehalla.Client.Tests
{
    /// <summary>
    /// P-UI-SPLASH-1 on low quality: the ink moves no more than fifteen times a second, no fleck drifts through the picture, and a
    /// change of quality reaches a menu that is already open.
    /// </summary>
    public sealed class ChampionSplashLowTests
    {
        const int Width = 960, Height = 540;
        const float Began = 100f, Step = 1f / ChampionSplash.LowSteps;
        GameObject _canvas, _owner, _eye;
        LaunchScreenView _view;
        Camera _cam;
        bool _art;

        [SetUp]
        public void SetUp() => _art = WindowSizeSweep.Sculpture(true);

        [TearDown]
        public void TearDown()
        {
            foreach (var o in new[] { _owner, _canvas, _eye }) if (o != null) Object.DestroyImmediate(o);
            Quality.Reset(); WindowSizeSweep.Sculpture(_art);
        }

        /// <summary>The menu with a champion whose ink began to run at <see cref="Began"/> and who has faded in.</summary>
        void Open(int faction, ShowcaseQuality quality)
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) Assert.Ignore("needs a graphics device");
            Quality.Set(quality, default(QualityOverrides));
            _canvas = new GameObject("Low menu", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            _canvas.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            var root = (RectTransform)_canvas.transform; root.position = new Vector3(0, 0, 500);
            var menu = (RectTransform)new GameObject("JoinMenu", typeof(RectTransform)).transform;
            menu.SetParent(root, false); menu.anchorMin = Vector2.zero; menu.anchorMax = Vector2.one; menu.offsetMin = menu.offsetMax = Vector2.zero;
            _owner = new GameObject("Low owner"); _view = _owner.AddComponent<LaunchScreenView>(); _view.Build(menu);
            float factor = HudLayout.CanvasScalerFactor(Width, Height);
            root.sizeDelta = new Vector2(Width / factor, Height / factor); _view.StageScaler.Apply(Width, Height, factor);
            _eye = new GameObject("Low eye"); _cam = _eye.AddComponent<Camera>();
            _cam.enabled = false; _cam.orthographic = true; _cam.clearFlags = CameraClearFlags.SolidColor; _cam.backgroundColor = Color.grey; _cam.allowHDR = false;
            _cam.transform.position = new Vector3(0, 0, 400); _cam.nearClipPlane = 1; _cam.farClipPlane = 300;
            _cam.orthographicSize = root.sizeDelta.y / 2; _cam.aspect = Width / (float)Height;
            _eye.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = false;
            _view.SetFaction(faction); _view.SetVeil(0f); _view.ShowArea(true);
            for (int i = 0; i < 60; i++) _view.Splash.Draw(Began + i / 30f, false);
        }

        Color32[] At(float seconds)
        {
            _view.Splash.Draw(Began + seconds, false); Canvas.ForceUpdateCanvases();
            var target = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32); _cam.targetTexture = target; _cam.Render();
            var before = RenderTexture.active; RenderTexture.active = target;
            var copy = new Texture2D(Width, Height, TextureFormat.RGBA32, false); copy.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            RenderTexture.active = before; _cam.targetTexture = null;
            var pixels = copy.GetPixels32(); Object.DestroyImmediate(copy); target.Release(); Object.DestroyImmediate(target);
            return pixels;
        }

        static int Changed(Color32[] a, Color32[] b)
        {
            int n = 0;
            for (int i = 0; i < a.Length; i++) if (a[i].r != b[i].r || a[i].g != b[i].g || a[i].b != b[i].b) n++;
            return n;
        }

        /// <summary>The marks that travel through the picture, by the drawn mesh: kind 2 in the ink shader. A fleck is cut from a small
        /// part of the ink sheet, a thrown splash from a large one.</summary>
        void Travelling(out int flecks, out int splashes)
        {
            flecks = splashes = 0;
            foreach (var sheet in _view.Splash.Frame.GetComponentsInChildren<Graphic>(true).Where(g => g.GetType().Name == "InkSheet"))
            {
                var mesh = new Mesh(); var uv = new List<Vector4>();
                using (var helper = new VertexHelper())
                {
                    sheet.GetType().GetMethod("OnPopulateMesh", BindingFlags.Instance | BindingFlags.NonPublic, null, new[] { typeof(VertexHelper) }, null).Invoke(sheet, new object[] { helper });
                    helper.FillMesh(mesh);
                }
                mesh.GetUVs(0, uv); Object.DestroyImmediate(mesh);
                for (int i = 0; i + 3 < uv.Count; i++)
                {
                    if (uv[i].z != 2f) continue;
                    if (Mathf.Abs(uv[i + 2].x - uv[i].x) < .2f) flecks++; else splashes++;
                    i += 3;
                }
            }
        }

        [TestCase(0)] [TestCase(1)] [TestCase(2)] [TestCase(3)] [TestCase(4)]
        public void OnLowTheInkMovesFifteenTimesASecond(int faction)
        {
            Open(faction, ShowcaseQuality.Low);
            var first = At(60.1f * Step); var last = At(60.9f * Step); var next = At(61.1f * Step);
            Assert.AreEqual(0, Changed(first, last), "nothing moves within a step");
            Assert.Greater(Changed(last, next), 200, "the ink moves with the next step");
            Quality.Set(ShowcaseQuality.High, default(QualityOverrides));
            Assert.Greater(Changed(At(70.1f * Step), At(70.9f * Step)), 200, "on high quality it moves with every picture");
        }

        [TestCase(0)] [TestCase(1)] [TestCase(2)] [TestCase(3)] [TestCase(4)]
        public void AChangeOfQualityTakesTheFlecksAwayAtOnceAndBringsThemBack(int faction)
        {
            Open(faction, ShowcaseQuality.High);
            Travelling(out int flecks, out int splashes); int fine = _view.Splash.Figure.antiAliasing;
            // Everything small that flies round Moss rides on his coils; the other four have flecks that drift off.
            if (faction != 2) Assert.Greater(flecks, 0, "flecks drift on high quality");
            Assert.Greater(splashes, 0);
            Quality.Set(ShowcaseQuality.Low, default(QualityOverrides)); _view.Splash.Draw(Began + 3f, false);
            Travelling(out int left, out int thrown);
            Assert.AreEqual(0, left, "no fleck drifts on low quality"); Assert.AreEqual(splashes, thrown, "thrown splashes stay");
            Assert.Less(_view.Splash.Figure.antiAliasing, fine, "the champion is drawn again for low quality");
            Quality.Set(ShowcaseQuality.High, default(QualityOverrides)); _view.Splash.Draw(Began + 3.1f, false);
            Travelling(out int back, out _); Assert.AreEqual(flecks, back); Assert.AreEqual(fine, _view.Splash.Figure.antiAliasing);
        }
    }
}
