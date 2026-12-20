using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net.Ui;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedControlsOracleTests
    {
        [Test]
        public void LiveCooldownKeyAndChargePlateUseTheNewPaintedActionRow()
        {
            var art = typeof(Bootstrap).GetProperty("UseSculpture", BindingFlags.Static | BindingFlags.NonPublic);
            var before = art.GetValue(null);
            var canvas = new GameObject("Controls", typeof(RectTransform), typeof(Canvas));
            try
            {
                art.SetValue(null, true);
                var tile = new AbilityTile(canvas.transform, "Action", HudRegions.AbilityElement(4),
                    34f, "Shift", canvas.transform);
                tile.Show(new AbilityFace(AbilityPhase.Cooling, .5f, 3, 2, -1f), "", "Shift");
                void Painted(Image graphic)
                {
                    Assert.IsNotNull(graphic);
                    Assert.IsFalse(graphic.raycastTarget);
                    Assert.IsNotNull(graphic.sprite);
                    Assert.AreEqual("Assets/Resources/CombatControls/Atlas.png",
                        AssetDatabase.GetAssetPath(graphic.sprite.texture),
                        "A painted reference sheet alone does not change the native action bar.");
                }
                Painted(tile.Sweep);
                Painted(tile.Root.Find("CombatControlPaint").GetComponent<Image>());
                Painted(tile.Root.Find("Key/PaintedBacking").GetComponent<Image>());
                Painted(tile.Root.Find("Charges/PaintedBacking").GetComponent<Image>());
            }
            finally
            {
                Object.DestroyImmediate(canvas);
                art.SetValue(null, before);
            }
        }
    }
}
