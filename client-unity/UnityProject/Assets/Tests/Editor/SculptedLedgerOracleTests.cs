using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedLedgerOracleTests
    {
        [Test]
        public void BuildAndTraderUseInkPagesWithoutCoveringNativeButtons()
        {
            var mode = typeof(Bootstrap).GetProperty("UseSculpture", BindingFlags.Static | BindingFlags.NonPublic);
            var prior = mode.GetValue(null);
            var host = new GameObject("Ledger", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
            try
            {
                mode.SetValue(null, true);
                var canvas = (RectTransform)host.transform;
                canvas.sizeDelta = new Vector2(1280, 800);
                var build = host.AddComponent<BuildDrawer>();
                build.Initialize(canvas);
                var trade = host.AddComponent<TraderDialogView>();
                trade.Initialize(canvas);
                foreach (var panel in new[] { canvas.Find("BuildDrawer"), trade.Root })
                {
                    Assert.IsNotNull(panel);
                    var edge = panel.Find("Ledger brush edge");
                    Assert.IsNotNull(edge, panel.name + " needs its ink border");
                    var mark = edge.GetComponent<Image>();
                    Assert.AreEqual("Assets/Resources/LedgerInk/Edge.png", AssetDatabase.GetAssetPath(mark.sprite.texture));
                    Assert.AreEqual("Assets/Resources/LedgerInk/Wash.png", AssetDatabase.GetAssetPath(panel.GetComponent<Image>().sprite.texture));
                    Assert.IsFalse(mark.raycastTarget);
                    Assert.IsFalse(panel.Find("Ledger seal").GetComponent<Image>().raycastTarget);
                    Assert.IsNotNull(panel.Find("Close").GetComponent<Button>());
                }
            }
            finally
            {
                Object.DestroyImmediate(host);
                mode.SetValue(null, prior);
            }
        }
    }
}
