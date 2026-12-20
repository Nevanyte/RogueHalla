using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Roguehalla.Client.Tests
{
    /// <summary>Check the production hub at its original station and motion boundaries.</summary>
    public sealed class SculptedAtriumTests
    {
        const BindingFlags Fields = BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public;
        GameObject _canvas;
        HubAtriumView _view;
        RawImage _art;
        object _hall;
        T Read<T>(string field) => (T)_hall.GetType().GetField(field, Fields).GetValue(_hall);
        T State<T>(string key) => (T)_hall.GetType().GetProperty(key, Fields).GetValue(_hall);
        Button Control(string name) => _view.Room.Find("Station_" + name).GetComponent<Button>();

        [SetUp]
        public void Enter()
        {
            _canvas = new GameObject("Atrium", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
            _view = _canvas.AddComponent<HubAtriumView>();
            _view.Initialize(_canvas.transform, _ => { });
            Assert.IsNull(_view.Room.GetComponentInChildren<RawImage>(true), "A hidden menu should not load the hall");
            _view.ApplyArea(12, 12, 1220, 788);
            _view.SetVisible(true);
            _art = _view.Room.GetComponentInChildren<RawImage>();
            Assert.IsNotNull(_art);
            _hall = _art.GetComponent("HallStage");
            Assert.NotNull(_hall);
        }

        [TearDown]
        public void Leave()
        {
            if (_canvas) Object.DestroyImmediate(_canvas);
        }

        [Test]
        public void FiveSelectedFactionsUseTheActualArenaFigures()
        {
            string[] heroes = { "Eldra", "Varr", "Moss", "Torven", "Solvi" };
            foreach (int n in new[] { 0, 4, 2, 1, 3, 4, 0 })
            {
                _view.SetFaction(n);
                Assert.AreEqual(heroes[n], State<string>("Champion"));
                Assert.AreEqual(1, Read<Transform>("_seat").GetComponentsInChildren<SkinnedMeshRenderer>(true).Count(s => s.name == "Body"));
                Assert.AreEqual(_view.AvatarPosition, State<Vector2>("Feet"));
                Assert.IsFalse(_view.Room.Find("CosmeticAvatar").gameObject.activeSelf);
            }
            Assert.False(Read<Camera>("_lens").enabled);
            Assert.False(Read<GameObject>("_root").activeSelf);
            Assert.AreSame(_art.texture, Read<Camera>("_lens").targetTexture);
        }

        [TestCase(491, 351)]
        [TestCase(44, 390)]
        [TestCase(947, 730)]
        [TestCase(1400, 890)]
        public void WorldProjectionAndControlBoundsSurviveScaling(int width, int height)
        {
            _view.ApplyArea(0, 0, width, height);
            Assert.AreEqual(new Vector2(896, 576), _view.Room.sizeDelta);
            Assert.AreEqual(Vector2.zero, _art.rectTransform.offsetMin);
            Assert.AreEqual(Vector2.zero, _art.rectTransform.offsetMax);
            Assert.AreEqual(13, _view.Room.GetComponentsInChildren<Button>(true).Length);
            var floor = _view.Room.Find("Floor");
            Assert.True(floor.GetComponent<Image>().raycastTarget);
            Assert.NotNull(floor.GetComponent<IPointerClickHandler>());
            Assert.False(_art.raycastTarget);
            Assert.True(Control("Shop").targetGraphic.raycastTarget);
            foreach (var seat in new[] { new Vector2(480, 198), new Vector2(-42, 601), new Vector2(128, 96) })
            {
                _view.PlaceAvatar(seat.x, seat.y);
                var p = _view.AvatarPosition;
                var world = Read<Transform>("_seat").localPosition;
                Assert.AreEqual(p.x, 448 + 32 * world.x, .001);
                Assert.AreEqual(p.y, 288 - 32 * world.y, .001);
            }
        }

        [Test]
        public void FaceTheResolvedGroundDeltaInEachOctant()
        {
            _view.PlaceAvatar(408, 282);
            for (int i = 0; i < 8; i++)
            {
                float aim = i * Mathf.PI / 4;
                Vector2 p = _view.AvatarPosition + 18 * new Vector2(Mathf.Cos(aim), Mathf.Sin(aim));
                _view.PlaceAvatar(p.x, p.y);
                Assert.That(Mathf.Abs(Mathf.DeltaAngle(i * 45f, State<float>("Facing") * Mathf.Rad2Deg)), Is.LessThan(.01f));
            }
        }

        [Test]
        public void TrainingOfferAndWalkableSignChangeWithoutLosingFocusTargets()
        {
            _view.SetPlayAvailable(true, "", "", false, "", "Unavailable", false);
            Assert.False(Control("Training").gameObject.activeSelf);
            Assert.False(State<bool>("Training"));
            _view.PlaceAvatar(785, 288);
            Assert.AreEqual(785, _view.AvatarPosition.x, .01);
            _view.SetPlayAvailable(true, "", "", true, "", "", true);
            Assert.True(Control("Training").gameObject.activeSelf);
            Assert.True(State<bool>("Training"));
            Assert.Greater(Vector2.Distance(_view.AvatarPosition, new Vector2(785, 288)), HubAtriumView.AvatarRadius);
            _view.PlaceAvatar(448, 288);
            var counter = Control("Counters");
            var group = counter.GetComponent<CanvasGroup>();
            Assert.True(group.interactable && group.blocksRaycasts && counter.interactable);
            Assert.Less(group.alpha, .25f);
            _view.PlaceAvatar(448, 408);
            Assert.Greater(group.alpha, .95f);
        }

        [Test]
        public void AHiddenOrReducedRoomDoesNoIdleDraws()
        {
            var draw = _hall.GetType().GetMethod("Draw", Fields);
            void Still(float t) => draw.Invoke(_hall, new object[] { _view.AvatarPosition, 4, true, t, true, false });
            Still(10);
            int first = State<int>("Draws");
            Still(11); Still(14);
            Assert.AreEqual(first, State<int>("Draws"));
            _view.SetVisible(false);
            _view.SetFaction(1);
            _view.ReadInput(false);
            _view.PlaceAvatar(380, 114);
            Assert.AreEqual(first, State<int>("Draws"));
            Assert.IsFalse(Read<RenderTexture>("_texture").IsCreated());
            _view.SetVisible(true);
            Assert.AreEqual("Varr", State<string>("Champion"));
            Assert.AreEqual(_view.AvatarPosition, State<Vector2>("Feet"));
        }

        [Test]
        public void ClosingTheMenuDestroysItsOffscreenResources()
        {
            var root = Read<GameObject>("_root");
            var texture = Read<RenderTexture>("_texture");
            var pigment = Read<Material>("_pigment");
            var door = Read<Mesh>("_training");
            var stone = Read<Mesh>("_stone");
            Assert.AreEqual(42959, door.vertexCount + stone.vertexCount);
            Assert.AreEqual(62149, (door.GetIndexCount(0) + stone.GetIndexCount(0)) / 3);
            Object.DestroyImmediate(_canvas);
            Assert.False(root || texture || pigment || door || stone);
        }
    }
}
