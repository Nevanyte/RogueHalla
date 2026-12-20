using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Roguehalla.Client.Tests
{
    /// <summary>Exercise the actual native plate so a painted catalogue alone cannot satisfy the HUD.</summary>
    public sealed class SculptedVitalsOracleTests
    {
        [Test]
        public void TheNineGainsAreIndividualStatEmblemsAndTheThreeVitalLayersArePainted()
        {
            const BindingFlags lookup = BindingFlags.Instance | BindingFlags.NonPublic;
            var canvas = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            var owner = new GameObject("Owner");
            try
            {
                canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
                var hud = owner.AddComponent<MatchHud>();
                typeof(MatchHud).GetField("_root", lookup).SetValue(hud, canvas.GetComponent<RectTransform>());
                typeof(MatchHud).GetMethod("CreateCombatHud", lookup).Invoke(hud, null);
                object Read(string key) => typeof(MatchHud).GetField(key, lookup).GetValue(hud);
                var distinct = new HashSet<(Texture2D, Rect)>();
                void Painted(Image image)
                {
                    Assert.NotNull(image);
                    Assert.NotNull(image.sprite, image.name);
                    Assert.That(AssetDatabase.GetAssetPath(image.sprite.texture), Does.StartWith("Assets/Resources/InkHud/"),
                        image.name + " must use the painted HUD atlas");
                    Assert.IsTrue(distinct.Add((image.sprite.texture, image.sprite.rect)), image.name);
                    Assert.IsFalse(image.raycastTarget, image.name);
                }
                var cells = (RectTransform[])Read("_buildCells");
                Assert.AreEqual(9, cells.Length);
                foreach (var cell in cells) Painted(cell.Find("StatIcon").GetComponent<Image>());
                foreach (var key in new[] { "_healthBarFill", "_barrierBarFill", "_healthGhostFill" })
                    Painted(((RectTransform)Read(key)).GetComponent<Image>());
                Assert.AreEqual(12, distinct.Count);
            }
            finally
            {
                Object.DestroyImmediate(owner);
                Object.DestroyImmediate(canvas);
            }
        }
    }
}
