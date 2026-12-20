using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedLanternsTests
    {
        const BindingFlags Own = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
        GameObject _canvas, _room;
        Component _stage;
        HubAtriumView _view;
        Transform Fitting(string name) => _room.transform.Find(name);
        MeshRenderer Arcade => Fitting("Lantern arcade").GetComponent<MeshRenderer>();

        [SetUp] public void SetUp()
        {
            _canvas = new GameObject("Test hall", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
            _view = _canvas.AddComponent<HubAtriumView>();
            _view.Initialize(_canvas.transform, _ => { });
            _view.ApplyArea(12, 12, 971, 613);
            _view.SetVisible(true);
            _stage = _view.Room.GetComponentInChildren<RawImage>().GetComponent("HallStage");
            _room = (GameObject)_stage.GetType().GetField("_root", Own).GetValue(_stage);
        }

        [TearDown] public void TearDown()
        {
            if (_canvas) Object.DestroyImmediate(_canvas);
        }

        [Test] public void TrainingRoofFollowsTheOfferEvenWhenEntryIsDisabled()
        {
            var lintel = Fitting("Practice lintel").GetComponent<MeshRenderer>();
            var door = Fitting("Training door").GetComponent<MeshRenderer>();
            Assert.AreSame(Arcade.sharedMaterial, lintel.sharedMaterial);
            foreach (var offered in new[] { false, true, false, true })
            {
                _view.SetPlayAvailable(true, "", "", false, "", "Unavailable", offered);
                Assert.AreEqual(offered, _view.Room.Find("Station_Training").gameObject.activeSelf);
                Assert.AreEqual(offered, lintel.enabled);
                Assert.AreEqual(offered, door.enabled);
                Assert.IsTrue(Arcade.enabled);
                Assert.IsFalse(_room.activeSelf);
            }
        }

        [Test] public void PaintSharesTheQuietClockAndTheLocalHouse()
        {
            var draw = _stage.GetType().GetMethod("Draw", Own);
            var mat = Arcade.sharedMaterial;
            foreach (int hero in new[] { 2, 4, 1, 3, 0 })
            {
                _view.SetFaction(hero);
                foreach (bool still in new[] { false, true })
                {
                    draw.Invoke(_stage, new object[] { _view.AvatarPosition, hero, true, 8.75f, still, true });
                    Assert.AreEqual(still ? 0f : 8.75f, mat.GetFloat("_Hour"));
                    Assert.AreEqual((float)hero, mat.GetFloat("_House"));
                    Assert.AreSame(mat, Arcade.sharedMaterial);
                    Assert.IsFalse(_room.activeSelf);
                }
            }
        }

        [Test] public void ClosingTheMenuReleasesTheStageAndBothMeshes()
        {
            var paint = Arcade.sharedMaterial;
            var fixedPart = Arcade.GetComponent<MeshFilter>().sharedMesh;
            var offer = Fitting("Practice lintel").GetComponent<MeshFilter>().sharedMesh;
            Assert.AreEqual(30, Arcade.gameObject.layer);
            Assert.That(fixedPart.vertexCount, Is.InRange(1000, 65535));
            Assert.That(offer.vertexCount, Is.InRange(100, 5000));
            Assert.IsFalse(fixedPart.isReadable);
            Assert.IsFalse(offer.isReadable);
            Object.DestroyImmediate(_canvas);
            Assert.IsFalse(paint);
            Assert.IsFalse(fixedPart);
            Assert.IsFalse(offer);
            Assert.IsFalse(_room);
        }

        [Test] public void AReservedEmptyFittingDoesNotDisableTheStoneRoom()
        {
            var type = _stage.GetType().Assembly.GetType("Roguehalla.Client.HallLanterns");
            var hang = type.GetMethod("Hang", BindingFlags.NonPublic | BindingFlags.Static);
            int n = _room.transform.childCount;
            var piece = hang.Invoke(null, new object[] { _room.transform, null, null, Arcade.sharedMaterial.shader });
            Assert.IsNull(piece);
            Assert.AreEqual(n, _room.transform.childCount);
            Assert.NotNull(Fitting("Guild Hall"));
            Assert.AreEqual(13, _view.Room.GetComponentsInChildren<Button>(true).Length);
        }

        [Test] public void ReadableLettersStayOnTheirOwnStationWhenSelectingAnotherHouse()
        {
            foreach (int house in new[] { 0, 4, 2 })
            {
                _view.SetFaction(house);
                foreach (var button in _view.Room.GetComponentsInChildren<Button>())
                {
                    var face = button.transform.Find("NameBox/Name").GetComponent<TMPro.TMP_Text>();
                    bool stone = button.name == "Station_Counters";
                    if (stone) Assert.Less(face.color.grayscale, .3f);
                    else Assert.Greater(face.color.grayscale, .8f);
                    Assert.IsTrue(button.targetGraphic.raycastTarget);
                }
            }
        }
    }
}
