// Presentation-only invariants for the observed choices and the actual guide marker.
using System.Collections.Generic;
using System.Reflection;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedTutorPaintTests
    {
        [Test]
        public async Task EveryTrainingAugmentUsesItsOwnPassivePaintingAndCanBeRevisited()
        {
            using var rig = await TrainingHudRig.Start(practice: true);
            var console = rig.Hud.TrainingConsole;
            Assert.IsTrue(console.SetOpen(true));
            var row = console.Panel.Find("Scroll/Viewport/Content/CardChoice");
            var art = row.Find("PracticeSlot/PracticeSeal/PracticeAugment").GetComponent<Image>();
            var choices = TrainingConsoleSelectors.InteractiveCardIndices;
            var first = new List<Sprite>();
            var unique = new HashSet<Sprite>();
            for (int i = 0; i < choices.Count; ++i)
            {
                Assert.IsTrue(console.SelectCard(i));
                Assert.IsTrue(art.enabled && art.sprite && art.preserveAspect);
                Assert.IsFalse(art.raycastTarget);
                Assert.IsTrue(unique.Add(art.sprite), "Stale art for choice " + i);
                first.Add(art.sprite);
            }
            Assert.IsTrue(console.HandleEscape());
            Assert.IsTrue(console.SetOpen(true));
            for (int i = choices.Count - 1; i >= 0; --i)
            {
                Assert.IsTrue(console.SelectCard(i));
                Assert.AreSame(first[i], art.sprite);
            }
            Assert.IsFalse(console.SelectCard(-1));
            Assert.IsFalse(console.SelectCard(choices.Count));
            Assert.AreSame(first[0], art.sprite);
        }

        [Test]
        public async Task PaletteMatchesTheRegionAndUsesTheEntireAtlasOnce()
        {
            using var rig = await TrainingHudRig.Start(practice: true);
            var console = rig.Hud.TrainingConsole;
            Assert.IsTrue(console.SetOpen(true));
            var row = console.Panel.Find("Scroll/Viewport/Content/MobChoice");
            var plate = row.GetComponentInChildren<RawImage>();
            Assert.NotNull(plate.texture);
            Assert.AreEqual(768, plate.texture.width);
            Assert.AreEqual(640, plate.texture.height);
            foreach (var choice in TrainingConsoleSelectors.MobChoices)
            {
                Assert.IsTrue(console.SelectMob(choice.Position));
                int i = choice.Position;
                Assert.AreEqual(i % 6, plate.uvRect.x * 6, .0001f, choice.Id);
                Assert.AreEqual(4 - i / 6, plate.uvRect.y * 5, .0001f, choice.Id);
                Assert.AreEqual(1, plate.uvRect.width * 6, .0001f, choice.Id);
                Assert.AreEqual(1, plate.uvRect.height * 5, .0001f, choice.Id);
            }
        }

        [Test]
        public void AllMarkerInkStaysWithinTheSuppliedGroundRadiusAndOutsideTheCentre()
        {
            var ring = typeof(TutorialView).Assembly.GetType("Roguehalla.Client.TutorialBrushRing", true);
            var draw = ring.GetMethod("Draw", BindingFlags.Static | BindingFlags.NonPublic);
            var mesh = (Mesh)draw.Invoke(null, null);
            try
            {
                var points = mesh.vertices;
                Assert.That(points.Length, Is.InRange(72, 640));
                Assert.AreEqual(points.Length, mesh.colors32.Length);
                var uv = new List<Vector4>();
                mesh.GetUVs(0, uv);
                Assert.AreEqual(points.Length, uv.Count);
                float edge = 0;
                foreach (var v in points)
                {
                    Assert.AreEqual(0f, v.z);
                    Assert.That(v.magnitude, Is.InRange(.3f, .50001f));
                    edge = Mathf.Max(edge, v.magnitude);
                }
                Assert.AreEqual(.5f, edge, .00001f);
                var t = mesh.triangles;
                for (int i = 0; i < t.Length; i += 3)
                {
                    var a = points[t[i]];
                    var b = points[t[i + 1]];
                    var c = points[t[i + 2]];
                    Assert.That(Vector3.Cross(b - a, c - a).sqrMagnitude, Is.GreaterThan(0));
                    Assert.That(((a + b + c) / 3).magnitude, Is.GreaterThan(.3f));
                }
            }
            finally { Object.DestroyImmediate(mesh); }
        }
    }
}
