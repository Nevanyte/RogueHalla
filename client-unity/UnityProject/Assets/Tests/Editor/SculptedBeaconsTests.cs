using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    /// <summary>Bound the cost of evaluating a crowded light field with the existing WebGL texture budget.</summary>
    public sealed class SculptedBeaconsTests
    {
        const BindingFlags Flags = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
        static readonly PropertyInfo Mode = typeof(Bootstrap).GetProperty("UseSculpture", Flags);
        static readonly System.Type Grid = typeof(LocalLightField).Assembly.GetType("Roguehalla.Client.SculptedLightGrid");
        static int Metric(string name) => (int)Grid.GetProperty(name, Flags).GetValue(null);
        bool _previous, _cull;
        [SetUp]
        public void Enter()
        {
            _previous = (bool)Mode.GetValue(null);
            Mode.SetValue(null, true);
            _cull = LocalLightField.CullToView;
            LocalLightField.CullToView = true;
            LocalLightField.Clear();
            LocalLightField.SetView(11, 15, 18, 12);
        }

        [TearDown]
        public void Leave()
        {
            LocalLightField.Clear();
            LocalLightField.ClearView();
            LocalLightField.Begin(24);
            LocalLightField.CullToView = _cull;
            Mode.SetValue(null, _previous);
        }

        static void Submit(int total, bool together, bool finalOn = true)
        {
            LocalLightField.Begin(24);
            for (int j = 0; j < total; j++)
                Assert.True(LocalLightField.Add(11 + (together ? 0 : (j % 6) * 4 - 10),
                    15 + (together ? 0 : j / 6 * 4 - 6), 1, together ? 4 : 1.1f,
                    j == total - 1 && !finalOn ? 0 : 1, 0, 0));
            LocalLightField.Push(true, true, true, true, true);
        }

        [TestCase(1)]
        [TestCase(6)]
        [TestCase(8)]
        [TestCase(9)]
        [TestCase(12)]
        [TestCase(20)]
        [TestCase(24)]
        public void FullAndEmptyCellCountsMatchTheSameBoundPage(int total)
        {
            Submit(total, true);
            var info = Shader.GetGlobalVector("_RhSculptGridInfo");
            Assert.AreEqual(total > 8 ? total : 1, info.w);
            var page = (Texture2D)Shader.GetGlobalTexture("_RhSculptGrid");
            var data = page.GetRawTextureData<byte>();
            Assert.AreEqual(8192, data.Length);
            int full = 0;
            for (int i = 7; i < data.Length; i += 8)
                if (data[i] != 0) full++;
            Assert.AreEqual(total > 8 ? full : 0, Metric("DenseCells"));
            Assert.Less(Metric("DenseCells"), 70);
            Assert.AreEqual(total > 8 ? full * (total - 8) : 0, Metric("OverflowOffers"));
            Assert.AreEqual(total, Shader.GetGlobalVector("_RhLI").x);
            int initial = Metric("Uploads");
            Submit(total, true);
            Assert.AreEqual(initial, Metric("Uploads"));
            Submit(total, false);
            Assert.AreEqual(0, Metric("DenseCells"));
            Assert.AreEqual(0, Metric("OverflowOffers"));
            Assert.AreEqual(1, Shader.GetGlobalVector("_RhSculptGridInfo").w);
        }

        [Test]
        public void TurningOffTheNinthLightChangesTheLimitWithoutASecondTextureWrite()
        {
            Submit(9, true);
            int initial = Metric("Uploads");
            Assert.Greater(Metric("DenseCells"), 0);
            Submit(9, true, false);
            Assert.AreEqual(initial, Metric("Uploads"));
            Assert.AreEqual(0, Metric("DenseCells"));
            Assert.AreEqual(1, Shader.GetGlobalVector("_RhSculptGridInfo").w);
            Submit(9, true);
            Assert.AreEqual(initial, Metric("Uploads"));
            Assert.AreEqual(9, Shader.GetGlobalVector("_RhSculptGridInfo").w);
            LocalLightField.ClearView();
            LocalLightField.Push(true, true, true, true, true);
            Assert.AreEqual(0, Metric("DenseCells"));
            Assert.AreEqual(Vector4.zero, Shader.GetGlobalVector("_RhSculptGridInfo"));
        }

        [Test]
        public void ExistingGridAndSingleShadowFetchCoverTheBoundedDensePath()
        {
            var path = Path.Combine(Application.dataPath, "Resources/Relief/SculptedLight.hlsl");
            string s = Regex.Replace(File.ReadAllText(path), @"\s", "");
            StringAssert.Contains("dense=_RhSculptGridInfo.w>8.5&&b.a>0.", s);
            StringAssert.Contains("min(24,(int)_RhSculptGridInfo.w)", s);
            StringAssert.Contains("if(!dense)", s);
            StringAssert.Contains("if(i>=24||i>=(int)_RhLI.x)continue", s);
            Assert.AreEqual(2, Regex.Matches(s, @"SAMPLE_TEXTURE2D_LOD\(_RhSculptGrid").Count);
            Assert.AreEqual(1, Regex.Matches(s, @"SAMPLE_TEXTURE2D_LOD\(_RhShadowAtlas").Count);
        }
    }
}
