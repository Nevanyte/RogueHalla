using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedHubOracleTests
    {
        [Test]
        public void ExistingLaunchPanelShowsDryEdgesAndTheTwoRelevantSeals()
        {
            var mode = typeof(Bootstrap).GetProperty("UseSculpture", BindingFlags.Static | BindingFlags.NonPublic);
            var prior = mode.GetValue(null);
            var canvas = new GameObject("Hub", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var owner = new GameObject("Launch owner");
            try
            {
                mode.SetValue(null, true);
                canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
                var menu = (RectTransform)new GameObject("JoinMenu", typeof(RectTransform)).transform;
                menu.SetParent(canvas.transform, false);
                menu.anchorMin = Vector2.zero; menu.anchorMax = Vector2.one;
                menu.offsetMin = menu.offsetMax = Vector2.zero;
                var view = owner.AddComponent<LaunchScreenView>();
                view.Build(menu);
                view.SetFaction(3);
                void Painted(Transform parent, string layer, string art)
                {
                    var mark = parent.Find(layer);
                    Assert.IsNotNull(mark, parent.name + " needs its live 3D launch art");
                    Assert.IsTrue(mark.gameObject.activeSelf);
                    var image = mark.GetComponent<Image>();
                    Assert.IsFalse(image.raycastTarget);
                    Assert.AreEqual("Assets/Resources/HubPaint/" + art + ".png",
                        AssetDatabase.GetAssetPath(image.sprite.texture));
                }
                Painted(view.Panel, "__HubEdge", "Edges");
                Painted(view.Play.transform, "__HubSeal", "Seal");
                Painted(view.Houses[3].transform, "__HubSeal", "Seal");
            }
            finally
            {
                Object.DestroyImmediate(canvas);
                Object.DestroyImmediate(owner);
                mode.SetValue(null, prior);
            }
        }
    }
}
