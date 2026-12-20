using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedLamplightTests
    {
        const BindingFlags Hidden = BindingFlags.NonPublic | BindingFlags.Static;
        static readonly Type Grid = typeof(LocalLightField).Assembly.GetType("Roguehalla.Client.SculptedLightGrid", true);
        static readonly PropertyInfo Mode = typeof(Bootstrap).GetProperty("UseSculpture", Hidden);
        bool previous, cull;

        static int Metric(string name) => (int)Grid.GetProperty(name, Hidden).GetValue(null);
        static Vector4 View => Shader.GetGlobalVector("_RhSculptGridInfo");
        static Texture2D Sheet => (Texture2D)Shader.GetGlobalTexture("_RhSculptGrid");

        [SetUp]
        public void Open()
        {
            previous = (bool)Mode.GetValue(null);
            cull = LocalLightField.CullToView;
            Mode.SetValue(null, true);
            LocalLightField.CullToView = true;
            LocalLightField.Clear();
            LocalLightField.SetView(11, 15, 18, 12);
            LocalLightField.Begin(24);
        }

        [TearDown]
        public void Close()
        {
            LocalLightField.Clear();
            LocalLightField.ClearView();
            LocalLightField.Begin(24);
            LocalLightField.CullToView = cull;
            Mode.SetValue(null, previous);
        }

        static byte Code(float x, float y, int i = 0)
        {
            var r = View;
            int a = Mathf.FloorToInt((x - r.x) * r.z), b = Mathf.FloorToInt((y - r.y) * r.z);
            return Sheet.GetRawTextureData<byte>()[8 * (b * 32 + a) + i];
        }

        static void Push() => LocalLightField.Push(true, true, true, true, true);

        [Test]
        public void SixteenOverlappingLanternsKeepTheBrightestEightWithStableTies()
        {
            for (int i = 0; i < 16; i++)
                Assert.True(LocalLightField.Add(11, 15, 1, 6, i == 15 ? 2 : 1, .2f, 0));
            Push();
            Assert.AreEqual(16, LocalLightField.Count);
            Assert.AreEqual(16, Code(11, 15));
            for (int i = 1; i < 8; i++) Assert.AreEqual(i, Code(11, 15, i));
            Assert.Greater(Metric("OverflowOffers"), 0);
            Assert.AreEqual(8192, Sheet.GetRawTextureData<byte>().Length);
            Assert.AreEqual(TextureFormat.RGBA32, Sheet.format);
            Assert.AreEqual(FilterMode.Point, Sheet.filterMode);
            Assert.AreEqual(1, Sheet.mipmapCount);
        }

        [Test]
        public void EmptyUnlitAndOutOfViewCellsStayUnassigned()
        {
            LocalLightField.Add(11, 15, 1, 2, 0, 0, 0);
            LocalLightField.Add(111, 10, 1, 3, 3, 2, 1);
            LocalLightField.Add(14, 15, 1, 2, 1, .5f, 0);
            Push();
            Assert.AreEqual(2, LocalLightField.Count);
            Assert.AreEqual(0, Code(9, 15));
            Assert.AreEqual(2, Code(14, 15));
            Assert.AreEqual(0, Code(14, 15, 1));
            LocalLightField.Begin(0);
            Push();
            Assert.AreEqual(0, View.w);
            Assert.AreEqual(0, Metric("OverflowOffers"));
        }

        [Test]
        public void SoftFlickerAndSubCellPanningDoNotUploadNewLists()
        {
            LocalLightField.Add(11, 15, 1, 5, .95f, .3f, .08f);
            Push();
            int first = Metric("Uploads");
            var initial = View;
            LocalLightField.Begin(24);
            LocalLightField.Add(11, 15, 1, 5, .76f, .22f, .07f);
            LocalLightField.SetView(11.32f, 14.83f, 18, 12);
            Push();
            Assert.AreEqual(first, Metric("Uploads"));
            Assert.AreEqual(initial, View);
            Assert.AreEqual(1, Code(11, 15));
            Assert.AreEqual(1, Code(11, 21)); // .78 vertical squash
            LocalLightField.SetView(14.4f, 14.83f, 18, 12);
            Push();
            Assert.AreEqual(first + 1, Metric("Uploads"));
            Assert.AreEqual(1, Code(11, 15));
            Assert.AreEqual(0, Code(20, 15));
        }

        [Test]
        public void SwitchingOutOfTheThreeDimensionalSceneInvalidatesTheList()
        {
            LocalLightField.Add(11, 15, 1, 4, 1, .3f, .08f);
            Push();
            Assert.AreEqual(1, View.w);
            Mode.SetValue(null, false);
            Push();
            Assert.AreEqual(0, View.w);
            Assert.AreEqual(1, LocalLightField.Count);
            Mode.SetValue(null, true);
            LocalLightField.ClearView();
            Push();
            Assert.AreEqual(0, View.w);
        }

        [Test]
        public void TurningOffGlossAndActorLightingLeavesTheLampInTheFloorList()
        {
            LocalLightField.Add(11, 15, 1, 4, 1, .3f, .08f);
            LocalLightField.Push(true, false, false, false, false);
            Assert.AreEqual(1, Code(11, 15));
            Assert.AreEqual(Vector4.zero, Shader.GetGlobalVector("_RhLG"));
            Assert.AreEqual(new Vector4(1, 1, 0, 0), Shader.GetGlobalVector("_RhLI"));
        }

        [TestCase("Sculpture/Figure")]
        [TestCase("Relief/Stone")]
        [TestCase("Relief/Landscape")]
        public void LightReceiversCompileForWebGL(string path)
        {
            var shader = Resources.Load<Shader>(path);
            Assert.IsNotNull(shader);
            var compile = typeof(RegionShaderWebCompileEditModeTests).GetMethod("FragmentErrorsOnWeb", Hidden);
            var errors = (string[])compile.Invoke(null, new object[] { shader, Array.Empty<string>() });
            Assert.IsEmpty(errors, string.Join("\n", errors));
        }
    }
}
