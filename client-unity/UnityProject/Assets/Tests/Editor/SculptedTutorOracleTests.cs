// Exercise the real practice console with public choices and the existing local HUD rig.
using System.Collections.Generic;
using System.Threading.Tasks;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedTutorOracleTests
    {
        [Test]
        public async Task EachPublicOpponentHasOnePassiveMatchingPortrait()
        {
            using var rig = await TrainingHudRig.Start(practice: true);
            var view = rig.Hud.TrainingConsole;
            Assert.That(view.SetOpen(true), Is.True);
            var row = view.Panel.Find("Scroll/Viewport/Content/MobChoice");
            Assert.That(row, Is.Not.Null);
            var value = row.Find("Value").GetComponent<TMP_Text>();
            var plates = row.GetComponentsInChildren<RawImage>();
            Assert.That(plates.Length, Is.EqualTo(1), "The active opponent needs a portrait");
            var plate = plates[0];
            var rects = new HashSet<Rect>();
            foreach (var mob in TrainingConsoleSelectors.MobChoices)
            {
                Assert.IsTrue(view.SelectMob(mob.Position));
                Assert.AreEqual(mob.Name, value.text);
                Assert.IsFalse(plate.raycastTarget);
                Assert.That(plate.enabled && plate.texture, Is.True);
                Assert.IsTrue(rects.Add(plate.uvRect), mob.Id);
                Assert.That(plate.uvRect.xMin, Is.GreaterThanOrEqualTo(-.001f));
                Assert.That(plate.uvRect.yMin, Is.GreaterThanOrEqualTo(-.001f));
                Assert.That(plate.uvRect.xMax, Is.LessThanOrEqualTo(1.001f));
                Assert.That(plate.uvRect.yMax, Is.LessThanOrEqualTo(1.001f));
            }
            Assert.AreEqual(30, rects.Count);
            Assert.IsTrue(view.HandleEscape());
            Assert.IsFalse(view.IsOpen);
        }
    }
}
