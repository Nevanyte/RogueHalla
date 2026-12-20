using System;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using Roguehalla.Net.Ui;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Roguehalla.Client.Tests
{
    public sealed class QuestBonusInputOracleTests
    {
        // Reuse the active match and preference isolation of the left edge tests.
        const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        readonly LeftEdgeFoldEditModeTests _rig = new LeftEdgeFoldEditModeTests();
        MatchHud _hud;

        [SetUp]
        public void SetUp()
        {
            _rig.SetUp();
            _hud = (MatchHud)_rig.GetType().GetField("_hud", Private).GetValue(_rig);
            _rig.GetType().GetMethod("DeliverSummary", Private).Invoke(_rig, new object[] { Array.Empty<int>() });
            _hud.ShowTerrain(true, 4, MapBlob.GroundTerrainAll, FactionId.Sentenced);
        }

        [TearDown]
        public void TearDown() => _rig.TearDown();

        static void Click(Transform target)
        {
            var point = RectTransformUtility.WorldToScreenPoint(null,
                target.TransformPoint(((RectTransform)target).rect.center));
            var pointer = new PointerEventData(EventSystem.current) { position = point, button = PointerEventData.InputButton.Left };
            var image = target.GetComponent<Image>();
            Assert.IsTrue(image.isActiveAndEnabled && image.raycastTarget, target.name + " must intercept the click before combat");
            Assert.IsFalse(image.canvasRenderer.cullTransparentMesh, target.name + " must keep a transparent target");
            Assert.IsTrue(image.Raycast(point, null), target.name + " takes a click at the middle of the row");
            Assert.AreSame(target.gameObject,
                ExecuteEvents.ExecuteHierarchy<IPointerClickHandler>(target.gameObject, pointer, ExecuteEvents.pointerClickHandler));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void BonusRowOpensAndClosesWithoutChangingGainsOrCoveringTerrain(bool folded)
        {
            var player = _hud.transform.Find("MatchUI/HudStage/PlayerHUD");
            var plate = (RectTransform)player.Find("VitalsPanel");
            var terrain = (RectTransform)player.Find("TerrainChips");
            var details = plate.Find("PlateBody/BuildDetails");
            var body = plate.Find("PlateBody/ExtrasBody");
            if (_hud.GainsFolded != folded) Click(plate.Find("PlateBody/BuildStrip/GainedLabel/HitBox"));
            Assert.AreEqual(folded, _hud.GainsFolded);
            Assert.IsTrue(terrain.gameObject.activeInHierarchy);
            Assert.IsFalse(body.gameObject.activeSelf);
            float top = terrain.anchoredPosition.y, height = plate.rect.height;

            Click(details);
            Assert.IsTrue(body.gameObject.activeInHierarchy);
            Assert.Greater(plate.rect.height, height);
            Assert.AreEqual(plate.rect.height - height, top - terrain.anchoredPosition.y, .01f, "terrain follows on the opening click");
            Assert.IsFalse(_hud.BlocksKeyboardInput);
            Click(details);
            Assert.IsFalse(body.gameObject.activeSelf);
            Assert.AreEqual(top, terrain.anchoredPosition.y, .01f);
            Assert.AreEqual(folded, _hud.GainsFolded);
        }
    }
}
