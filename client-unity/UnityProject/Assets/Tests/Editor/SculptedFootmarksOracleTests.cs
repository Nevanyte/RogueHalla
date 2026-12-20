using NUnit.Framework;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    /// <summary>Follow the same source and companion coordinates as the outline shader.</summary>
    public sealed class SculptedFootmarksOracleTests
    {
        GameObject _root;
        bool _previous;

        [SetUp]
        public void Setup()
        {
            _previous = SpriteOutline.Enabled;
            SpriteOutline.Enabled = true;
            _root = new GameObject("Foot box registration");
            _root.transform.localScale = Vector3.one * 1.2f;
        }

        [TearDown]
        public void Cleanup()
        {
            Object.DestroyImmediate(_root);
            SpriteOutline.Enabled = _previous;
        }

        SpriteRenderer Marker(int index, float x, float y)
        {
            var art = new GameObject("Footprint").AddComponent<SpriteRenderer>();
            art.transform.SetParent(_root.transform, false);
            art.sprite = FactionIndicators.GetFootprint(index);
            art.transform.localScale = new Vector3(x, y, 1);
            return art;
        }

        // Reconstruct an atlas pixel from the outline renderer, including the optional second UV transform.
        static void Registered(SpriteRenderer art, SpriteOutline stroke, bool second)
        {
            var block = new MaterialPropertyBlock();
            stroke.Quad.GetPropertyBlock(block);
            var map = block.GetVector("_UvMap");
            var rect = block.GetVector(second ? "_Src2Rect" : "_SrcRect");
            var sp = art.sprite;
            foreach (var pt in new[] { Vector3.zero, new Vector3(.18f, -.2f), new Vector3(-.1f, .24f) })
            {
                var xy = stroke.Quad.transform.InverseTransformPoint(art.transform.TransformPoint(pt));
                var uv = new Vector3(xy.x * map.x + map.z, xy.y * map.y + map.w);
                if (second) uv = block.GetMatrix("_ToSrc2").MultiplyPoint3x4(uv);
                var pixel = new Vector2((rect.x + uv.x * rect.z) * sp.texture.width,
                    (rect.y + uv.y * rect.w) * sp.texture.height);
                var expected = sp.rect.position + sp.pivot + (Vector2)pt * sp.pixelsPerUnit;
                Assert.That(Vector2.Distance(pixel, expected), Is.LessThan(.002f), sp.name);
            }
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        [TestCase(5)]
        public void StrokeAndColourSampleTheSameFootprintPixel(int faction)
        {
            var mark = Marker(faction, 1.04f, .51f);
            var line = new SpriteOutline(mark, "Stroke", .023f);
            line.Sync(3, 1, true);
            Assert.True(line.Quad.enabled);
            Registered(mark, line, false);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void CompanionUsesItsOwnPivotAcrossAnisotropicScaleAndRotation(bool union)
        {
            var mark = Marker(0, .78f, .35f);
            var other = Marker(2, .62f, .45f);
            other.transform.localRotation = Quaternion.Euler(0, 0, 19);
            other.transform.localPosition = new Vector3(.15f, .1f, 0);
            var line = new SpriteOutline(mark, "Stroke", .018f);
            line.SetCompanion(other, union);
            line.Sync(3, 1, false);
            Assert.True(line.Quad.enabled);
            Registered(other, line, true);
            Registered(mark, line, false);
        }
    }
}
