using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedTailorOracleTests
    {
        [Test]
        public void EquippedFittingHasAnEntryButNeverClaimsAnUnverifiedLook()
        {
            var use = typeof(Bootstrap).GetProperty("UseSculpture", BindingFlags.NonPublic | BindingFlags.Static);
            var saved = use.GetValue(null);
            var ui = new GameObject("Wardrobe", typeof(RectTransform), typeof(Canvas));
            try
            {
                use.SetValue(null, true);
                var clothes = ui.AddComponent<HubCosmeticsView>();
                clothes.Initialize(ui.transform, null);
                clothes.Show(HubCosmeticsTab.Wardrobe);
                var entry = clothes.Root.Find("FittingPreview");
                Assert.IsNotNull(entry, "Give the wearer a way to inspect their equipped sculpture.");
                Assert.IsFalse(entry.GetComponent<Button>().interactable);
                Assert.IsFalse(clothes.Root.Find("Equipped fitting").gameObject.activeSelf);
                clothes.Show(HubCosmeticsTab.Shop);
                Assert.IsFalse(entry.gameObject.activeSelf);
            }
            finally
            {
                Object.DestroyImmediate(ui);
                use.SetValue(null, saved);
            }
        }
    }
}
