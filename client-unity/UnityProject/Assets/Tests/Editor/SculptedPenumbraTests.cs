using System;
using System.Reflection;
using Roguehalla.Net;
using NUnit.Framework;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedPenumbraTests
    {
        const BindingFlags Hidden = BindingFlags.NonPublic | BindingFlags.Static;
        const BindingFlags Instance = BindingFlags.NonPublic | BindingFlags.Instance;
        static readonly Assembly Client = typeof(ArenaView).Assembly;
        static Type TypeOf(string key) => Client.GetType("Roguehalla.Client." + key, true);

        [Test]
        public void InkCompilesOnGles3()
        {
            var shader = Resources.Load<Shader>("Sculpture/ProjectedFigureShadow");
            Assert.IsNotNull(shader);
            var compile = typeof(RegionShaderWebCompileEditModeTests).GetMethod("FragmentErrorsOnWeb", Hidden);
            var errors = (string[])compile.Invoke(null, new object[] { shader, Array.Empty<string>() });
            Assert.IsEmpty(errors, string.Join("\n", errors));
        }

        [TestCase(ShowcaseQuality.Low, 0)]
        [TestCase(ShowcaseQuality.Medium, 6)]
        [TestCase(ShowcaseQuality.High, 12)]
        [TestCase(ShowcaseQuality.Ultra, 12)]
        public void ShadowCapacity(ShowcaseQuality quality, int ceiling)
        {
            try
            {
                AtmosphereQuality.ApplyPreset(quality, false);
                var cap = typeof(AtmosphereQuality).GetProperty("ProjectedFigures", Hidden);
                Assert.AreEqual(ceiling, (int)cap.GetValue(null));
                var limit = typeof(SpriteActorPresenter).GetField("ShadowBudget", Hidden);
                Assert.AreEqual(12, limit.GetRawConstantValue());
            }
            finally { AtmosphereQuality.RefreshFromSettings(); }
        }

        [Test]
        public void ThirtyFiveSilhouettesIncludeOnlyNamedJointOrToolGroups()
        {
            byte[] bytes = Resources.Load<TextAsset>("Sculpture/ShadowForms").bytes;
            var parse = TypeOf("ProjectedShadowForms").GetMethod("Read", Hidden);
            var bank = (System.Collections.IDictionary)parse.Invoke(null, new object[] { bytes });
            Assert.AreEqual(35, bank.Count);
            for (int i = 0; i < 30; i++) Assert.IsTrue(bank.Contains(((MobTypeId)i).ToString()));
            int total = 0, points = 0;
            foreach (string key in bank.Keys)
            {
                var tools = new System.Collections.Generic.HashSet<string>();
                var rows = (Array)bank[key];
                Assert.That(rows.Length, Is.InRange(1, 40), key);
                foreach (object row in rows)
                {
                    var type = row.GetType();
                    string name = (string)type.GetField("Name", Instance).GetValue(row);
                    Assert.IsNotEmpty(name);
                    var corners = (Vector3[])type.GetField("Points", Instance).GetValue(row);
                    Assert.That(corners.Length, Is.InRange(4, 24));
                    points += corners.Length;
                    if ((byte)type.GetField("Bone", Instance).GetValue(row) == 255) tools.Add(name);
                    total++;
                }
                if (Array.IndexOf(new[] { "Eldra", "Varr", "Moss", "Torven", "Solvi" }, key) >= 0)
                    CollectionAssert.AreEquivalent(new[] { "Sword", "Bow", "Wand", "Axe", "Shield" }, tools);
                else Assert.IsEmpty(tools);
            }
            Assert.AreEqual(528, total);
            Assert.AreEqual(10570, points);
        }

        [Test]
        public void InvalidShadowDataCannotMakeASecondPartialModel()
        {
            byte[] bytes = Resources.Load<TextAsset>("Sculpture/ShadowForms").bytes;
            var parse = TypeOf("ProjectedShadowForms").GetMethod("Read", Hidden);
            void ExpectFailure()
            {
                var error = Assert.Throws<TargetInvocationException>(() => parse.Invoke(null, new object[] { bytes }));
                Assert.IsTrue(error.InnerException is System.IO.IOException ||
                    error.InnerException is System.IO.InvalidDataException, error.Message);
            }
            Array.Resize(ref bytes, bytes.Length + 1);
            ExpectFailure();
            Array.Resize(ref bytes, bytes.Length - 2);
            ExpectFailure();
            bytes[0] = 0;
            ExpectFailure();
        }

        [Test]
        public void OverlappingPigmentHasNoSeamsAndCannotBleedIntoOtherCells()
        {
            var type = TypeOf("ProjectedInkMask");
            object brush = Activator.CreateInstance(type, true);
            var pixels = new byte[128 * 64];
            var corners = new[] { new Vector2(4, 8), new Vector2(51, 29), new Vector2(10, 10),
                new Vector2(51, 8), new Vector2(4, 29), new Vector2(51, 29) };
            void Stroke() => type.GetMethod("Mark", Instance).Invoke(brush,
                new object[] { pixels, 64, 128, 64, corners, 0, corners.Length, Vector2.zero, 1f });
            Stroke();
            byte[] previous = (byte[])pixels.Clone();
            Stroke();
            CollectionAssert.AreEqual(previous, pixels);
            for (int y = 0; y < 64; y++)
            for (int x = 0; x < 128; x++)
                if (pixels[y * 128 + x] != (y >= 8 && y < 29 && x >= 68 && x < 115 ? 255 : 0))
                    Assert.Fail("Unexpected coverage at " + x + ", " + y);
        }
    }
}
