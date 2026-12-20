using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using Roguehalla.Net.Ui;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Roguehalla.Client.Tests
{
    /// <summary>Check the fitted map, margin paint, inverse projection and surviving camp marks.</summary>
    public sealed class SculptedMapfitTests
    {
        static readonly PropertyInfo Mode = typeof(Bootstrap).GetProperty("UseSculpture", BindingFlags.NonPublic | BindingFlags.Static);
        object _old;
        GameObject _stage;
        RectTransform _frame;

        [SetUp]
        public void SetUp()
        {
            _old = Mode.GetValue(null);
            Mode.SetValue(null, true);
            _stage = new GameObject("Palette", typeof(RectTransform), typeof(Canvas));
            _frame = new GameObject("Minimap", typeof(RectTransform)).GetComponent<RectTransform>();
            _frame.SetParent(_stage.transform, false);
            _frame.sizeDelta = new Vector2(270f, 270f);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_stage);
            Mode.SetValue(null, _old);
        }

        static readonly MethodInfo Populate = typeof(MapMarginInk).GetMethod("OnPopulateMesh",
            BindingFlags.Instance | BindingFlags.NonPublic, null, new[] { typeof(VertexHelper) }, null);

        static int CheckMargin(MapMarginInk layer, int width, int height)
        {
            layer.SetMapSize(width, height);
            Rect face = layer.rectTransform.rect;
            Rect fitted = MapMarginInk.Fit(face, width, height);
            var point = new UIVertex();
            using (var vertices = new VertexHelper())
            {
                Populate.Invoke(layer, new object[] { vertices });
                for (int i = 0; i < vertices.currentVertCount; i++)
                {
                    vertices.PopulateUIVertex(ref point, i);
                    Vector3 p = point.position;
                    if (p.x < face.xMin - .001f || p.x > face.xMax + .001f || p.y < face.yMin - .001f || p.y > face.yMax + .001f)
                        Assert.Fail("Brush escaped the map frame");
                    if (p.x > fitted.xMin + .001f && p.x < fitted.xMax - .001f && p.y > fitted.yMin + .001f && p.y < fitted.yMax - .001f)
                        Assert.Fail("Margin paint covers a public tile");
                }
                return vertices.currentVertCount;
            }
        }

        [TestCase(48, 32, 270f, 180f)]
        [TestCase(32, 48, 180f, 270f)]
        [TestCase(160, 160, 270f, 270f)]
        public void FitUsesTheSameCentreAndPublicProjection(int w, int h, float x, float y)
        {
            var face = MapMarginInk.Fit(_frame.rect, w, h);
            Assert.AreEqual(x, face.width, .001f);
            Assert.AreEqual(y, face.height, .001f);
            Assert.AreEqual(_frame.rect.center.x, face.center.x, .001f);
            Assert.AreEqual(_frame.rect.center.y, face.center.y, .001f);
            Assert.IsTrue(MapProjection.PixelToWorld(face.width * .25, face.height * .75, face.width, face.height, w, h, out var pt));
            Assert.AreEqual(w * 32d * .25, pt.X, .001);
            Assert.AreEqual(h * 32d * .75, pt.Y, .001);
        }

        [Test]
        public void OnlyUnusedPaperCarriesInkEvenWhenTheAspectChanges()
        {
            var layer = MapMarginInk.Attach(_frame);
            Assert.IsFalse(layer.raycastTarget);
            foreach (var size in new[] { 110, 201, 270, 460 })
            {
                _frame.sizeDelta = new Vector2(size, size);
                Assert.That(CheckMargin(layer, 48, 32), Is.InRange(8, 640));
                Assert.That(CheckMargin(layer, 32, 48), Is.InRange(8, 640));
                Assert.AreEqual(0, CheckMargin(layer, 160, 160));
                Assert.AreEqual(0, CheckMargin(layer, 0, 0));
            }
            Mode.SetValue(null, false);
            Assert.AreEqual(0, CheckMargin(layer, 48, 32));
        }

        [Test]
        public void CrowdedBadgesKeepBothSitesAndRecoverTheirFullSize()
        {
            var camps = new[] { new MapCamp(420, 700, 8, 1), new MapCamp(496, 700, 8, 2) };
            var map = new MapBlob(48, 48, new byte[48 * 48]).WithPublic(camps, null, null, null, null);
            var transport = new Fix3Transport();
            var session = Fix3Transport.Join(transport, map, new WireSelf { Id = 1, Status = 1, Hp = 100, MaxHp = 100, X = 420, Y = 700 });
            try
            {
                transport.Deliver(new ServerMsg.State { Tick = 2, Items = new StateItem[] { new CampsState { Rows = new[] {
                    new WireCamp { Alive = 3, Reward = new WireCampReward { Stat = 1, Amount = 100 } },
                    new WireCamp { Alive = 2, Reward = new WireCampReward { Stat = 2, Amount = 100 } } } } } });
                var layer = _frame.gameObject.AddComponent<TacticalMapMarks>();
                layer.SetMap(map);
                foreach (int side in new[] { 192, 440, 192, 440 })
                {
                    _frame.sizeDelta = new Vector2(side, side);
                    layer.Present(session, null);
                    Assert.AreEqual(2, layer.CampBuffGlyphsDrawn);
                    Assert.AreEqual(2, layer.RewardBadgeCount);
                    Assert.IsFalse(layer.CampCovered(0), "The owner never removes a camp");
                    for (int j = 0; j < camps.Length; ++j)
                    {
                        var image = _frame.Find("CampBadgeIcon" + j).GetComponent<Image>();
                        Assert.IsFalse(image.raycastTarget);
                        Assert.IsTrue(image.gameObject.activeSelf);
                        Assert.IsNotNull(image.sprite);
                        var stamp = image.rectTransform;
                        Assert.AreEqual((camps[j].X / 1536f - .5f) * side, stamp.anchoredPosition.x, .01f);
                        Assert.AreEqual((.5f - camps[j].Y / 1536f) * side, stamp.anchoredPosition.y, .01f);
                        if (side < 200) Assert.Less(stamp.rect.width, 9.5f);
                        else Assert.AreEqual(13.5f, stamp.rect.width, .01f);
                    }
                }
            }
            finally { session.Leave(); }
        }
    }
}
