using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using Roguehalla.Net.Ui;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Roguehalla.Client.Tests
{
    /// <summary>Presentation only. Pin the visible frames, source semantics, bar proportions and pooled lifetimes.</summary>
    public sealed class SculptedReadoutsTests
    {
        static readonly PropertyInfo Mode = typeof(Bootstrap).GetProperty("UseSculpture", BindingFlags.Static | BindingFlags.NonPublic);
        object _prior;
        bool _hidden;
        RectTransform _root;
        GameObject _field;
        SpriteActorPresenter _actors;

        [SetUp]
        public void Setup()
        {
            _prior = Mode.GetValue(null);
            _hidden = WorldLabelVisibility.Hidden;
            WorldLabelVisibility.Hidden = false;
            Mode.SetValue(null, true);
            _root = (RectTransform)new GameObject("Readouts", typeof(RectTransform), typeof(Canvas)).transform;
            _field = new GameObject("Actors");
        }

        [TearDown]
        public void Restore()
        {
            _actors?.DisposeSculpture(); _actors = null;
            Object.DestroyImmediate(_field);
            Object.DestroyImmediate(_root.gameObject);
            WorldLabelVisibility.Hidden = _hidden;
            Mode.SetValue(null, _prior);
        }

        [Test]
        public void NativeMasksUseFourUncompressedSingleLevelPages()
        {
            foreach (var pair in new[] { ("Rim", 256, 64), ("Tone", 64, 64), ("Edge", 64, 64), ("Hurt", 256, 256) })
            {
                var texture = Resources.Load<Texture2D>("UrgencyInk/" + pair.Item1);
                Assert.NotNull(texture);
                Assert.AreEqual(pair.Item2, texture.width); Assert.AreEqual(pair.Item3, texture.height);
                Assert.AreEqual(1, texture.mipmapCount); Assert.IsFalse(texture.isReadable);
                Assert.AreEqual(TextureWrapMode.Clamp, texture.wrapMode);
                Assert.AreEqual(TextureFormat.RGBA32, texture.format);
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        public void FourDistinctStripsTrackAnExistingSlotAndReleaseIt(bool upper)
        {
            var lane = new ToastLane(_root, "Messages", upper, 3);
            lane.SetVisible(true);
            var data = new ToastLaneModel(3);
            var chip = lane.Root.Find("Toast0/Tone").GetComponent<Image>();
            var shapes = new HashSet<Sprite>();
            for (int i = 0; i < 4; i++)
            {
                data.Clear();
                data.Push("Signal " + i, (NoticeTone)i);
                data.Tick(.16f, true, true);
                lane.Present(data, 1280f, 60f, 0f);
                Assert.IsTrue(chip.isActiveAndEnabled);
                Assert.AreSame(Resources.Load<Texture2D>("UrgencyInk/Tone"), chip.sprite.texture);
                Assert.AreEqual(i * 16f, chip.sprite.rect.x);
                Assert.IsTrue(shapes.Add(chip.sprite));
                Assert.False(chip.raycastTarget);
                Assert.AreEqual(data.Line(0).Text, lane.Root.Find("Toast0/Text").GetComponent<TMP_Text>().text);
            }
            lane.SetVisible(false);
            Assert.False(chip.isActiveAndEnabled);
            data.Clear(); lane.SetVisible(true); lane.Present(data, 1280f, 60f, 0f);
            Assert.False(chip.isActiveAndEnabled);
        }

        [Test]
        public void LegacyComparisonDoesNotCreateInkRims()
        {
            Mode.SetValue(null, false);
            var lane = new ToastLane(_root, "Comparison", true, 2);
            Assert.IsNull(lane.Root.Find("Toast0/__UrgencyRim"));
            Assert.IsNotNull(lane.Root.Find("Toast0/Frame"));
        }

        [Test]
        public void FeedbackRetainsTheReducedPulseAndNeverDestroysItsSharedPage()
        {
            var texture = Resources.Load<Texture2D>("UrgencyInk/Hurt");
            var flash = new HurtVignette(_root);
            try
            {
                var raw = (RawImage)typeof(HurtVignette).GetField("_image", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(flash);
                Assert.AreSame(texture, raw.texture);
                Assert.IsFalse(raw.raycastTarget);
                flash.Hit(50f, 100f, 1f); flash.Tick(1.02f, false);
                float full = flash.Strength;
                Assert.Greater(full, .01f);
                flash.Tick(1.02f, true);
                Assert.AreEqual(full * .5f, flash.Strength, .0001f);
                Assert.AreEqual(flash.Strength, raw.color.a, .0001f);
                flash.Clear();
                Assert.IsFalse(raw.enabled);
                Assert.AreEqual(0f, flash.Strength);
            }
            finally { flash.Dispose(); }
            Assert.IsTrue(texture != null);
        }

        [Test]
        public void ThreatsPoolAndClearWithoutAHitSurface()
        {
            var threats = new EdgeThreatView(_root);
            var view = new[] { EdgeThreat.Compute(300, -40, 285, 1280, 800, 500), EdgeThreat.Compute(-200, -10, 320, 1280, 800, 500) };
            threats.Show(view);
            Assert.AreEqual(2, threats.ActiveCount);
            var glows = threats.Root.GetComponentsInChildren<Image>();
            Assert.AreEqual(2, glows.Length);
            Assert.AreSame(glows[0].sprite, glows[1].sprite);
            Assert.AreSame(Resources.Load<Texture2D>("UrgencyInk/Edge"), glows[0].sprite.texture);
            Assert.IsTrue(glows.All(g => !g.raycastTarget));
            threats.Show(null); Assert.AreEqual(0, threats.ActiveCount);
            threats.Show(view); Assert.AreEqual(2, threats.Root.childCount);
        }

        [Test]
        public void HistoryPreservesPublicOrderAndClears()
        {
            var history = _root.gameObject.AddComponent<OrderedNoticeFeed>();
            history.Initialize(_root);
            history.SetVisible(true);
            var data = new List<WireEvent> { new WireEvent { Kind = EventKind.Toast, ToastText = "Sealed" },
                new WireEvent { Kind = EventKind.Toast, ToastText = "Open" } };
            history.Append(new ServerMsg.Events { Tick = 201, List = data });
            Assert.AreEqual(2, history.Entries.Count);
            StringAssert.Contains("Sealed", history.Entries[0].Text);
            StringAssert.Contains("Open", history.Entries[1].Text);
            var scroll = history.Root.GetComponentInChildren<ScrollRect>();
            Assert.IsNotNull(scroll);
            var title = (RectTransform)history.Root.Find("Title");
            Assert.GreaterOrEqual(title.anchorMax.y - title.anchorMin.y, .1f);
            Assert.That(title.anchorMin.y, Is.GreaterThan(((RectTransform)scroll.transform).anchorMax.y));
            history.Clear(); history.SetVisible(false);
            Assert.IsFalse(history.IsVisible); Assert.IsEmpty(history.Entries);
        }

        void Present(uint id, float x, float y, bool local)
        {
            _actors.Present(id, x, y, .4f, 62, FactionId.Frost, ActorStatus.Alive,
                WeaponId.Bow, ActorKind.Player, null, 0, 0, local, 20f);
            var marks = new OverheadIndicators.Marks { Name = "Scout " + id, Top1 = 2, Top2 = 6 };
            _actors.PresentMarks(id, in marks);
            _actors.PresentIndicators(id, id == 2 ? 150 : 0, true, WeaponId.Axe, false);
        }

        [Test]
        public void CrowdedNamesRemainSeparateAndDoNotStealAnotherPlayersBar()
        {
            _actors = new SpriteActorPresenter(_field.transform, null);
            _actors.EnableSculpture();
            for (int frame = 0; frame < 3; frame++)
            {
                _actors.Begin();
                for (uint id = 1; id <= 5; id++) Present(id, 640 + (id % 2) * 10, 640 + id * 3, id == 3);
                _actors.End(1f / 30f);
                var labels = _field.GetComponentsInChildren<TextMeshPro>().Where(t => t.name == "Name" && t.text.StartsWith("Scout")).ToList();
                Assert.AreEqual(5, labels.Count);
                foreach (var label in labels) label.ForceMeshUpdate();
                var occupied = new List<Rect>();
                foreach (var label in labels)
                {
                    var sprites = label.transform.parent.GetComponentsInChildren<SpriteRenderer>();
                    SpriteRenderer Get(string key) => sprites.Single(r => r.name == key);
                    var track = Get("Health and barrier track");
                    var health = Get("Confirmed health");
                    var shield = Get("Confirmed barrier");
                    Assert.IsTrue(track.enabled && health.enabled && shield.enabled);
                    Assert.AreEqual("Actor ink / trough", track.sprite.name);
                    Assert.AreEqual("Actor ink / pigment", shield.sprite.name);
                    Assert.AreSame(health.sprite, shield.sprite);
                    Assert.AreEqual(1f, track.sprite.bounds.size.x, .001f);
                    Assert.AreEqual(label.transform.position.x, track.transform.position.x, .01f);
                    Assert.AreEqual(track.transform.position.y, health.transform.position.y, .001f);
                    Assert.AreEqual(track.transform.position.y, shield.transform.position.y, .001f);
                    Assert.Greater(health.bounds.size.x, shield.bounds.size.x);
                    Assert.Less(health.bounds.size.x, track.bounds.size.x);
                    var b = label.GetComponent<MeshRenderer>().bounds;
                    var now = Rect.MinMaxRect(b.min.x, track.bounds.min.y, b.max.x, b.max.y);
                    foreach (var past in occupied) Assert.IsFalse(past.Overlaps(now), label.text);
                    occupied.Add(now);
                }
            }
            _actors.Begin(); _actors.End(.05f);
            Assert.AreEqual(0, _field.GetComponentsInChildren<TextMeshPro>().Count(x => x.name == "Name"));
            WorldLabelVisibility.Hidden = true;
            _actors.Begin(); Present(3, 640, 640, true); _actors.End(.05f);
            Assert.IsFalse(_actors.NameShown(3));
        }
    }
}
