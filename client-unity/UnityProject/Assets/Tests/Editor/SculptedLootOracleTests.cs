using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedLootOracleTests
    {
        [Test]
        public void NativeRewardPanelAndEachChoiceCarryPaintWithoutInterceptingPresses()
        {
            var art = typeof(Bootstrap).GetProperty("UseSculpture", BindingFlags.Static | BindingFlags.NonPublic);
            var before = art.GetValue(null);
            var canvas = new GameObject("Loot", typeof(RectTransform), typeof(Canvas));
            const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Instance;
            try
            {
                art.SetValue(null, true);
                var hud = canvas.AddComponent<MatchHud>();
                typeof(MatchHud).GetField("_showcaseSettings", flags).SetValue(hud, canvas.AddComponent<ShowcaseSettings>());
                typeof(MatchHud).GetField("_root", flags).SetValue(hud, canvas.transform);
                typeof(MatchHud).GetMethod("CreateCombatHud", flags).Invoke(hud, null);
                typeof(MatchHud).GetMethod("CreateChestPanel", flags).Invoke(hud, null);
                var panel = (RectTransform)typeof(MatchHud).GetField("_rewards", flags).GetValue(hud);
                void Painted(string path, string resource)
                {
                    var child = panel.Find(path);
                    Assert.IsNotNull(child, "Missing live reward art at " + path);
                    var graphic = child.GetComponent<Image>();
                    Assert.IsFalse(graphic.raycastTarget);
                    Assert.AreEqual("Assets/Resources/LootInk/" + resource + ".png",
                        AssetDatabase.GetAssetPath(graphic.sprite.texture));
                }
                Painted("Loot seal", "Seal");
                Painted("Loot ink edge", "Edge");
                foreach (string key in new[] { "Option0", "Option1", "Option2", "Skip" })
                    Painted(key + "/Loot ink edge", "Edge");
            }
            finally
            {
                Object.DestroyImmediate(canvas);
                art.SetValue(null, before);
            }
        }
    }
}
