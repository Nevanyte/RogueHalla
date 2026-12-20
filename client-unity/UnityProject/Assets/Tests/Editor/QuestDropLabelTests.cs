using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using Roguehalla.Net.Ui;
using TMPro;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    /// <summary>Exercise the delivered drops through the actual ground marker pool, text meshes and clearance fades.</summary>
    public sealed class QuestDropLabelTests
    {
        // Grand04 Lost Brother, after choosing to put both draughts on the ground.
        const double X = 144, Y = 5028.499811992897;
        const float Step = .05f;
        const string Glyph = "World marker", Back = "World marker plate", Plate = "World marker label plate";
        GameObject _root;
        WorldMarks _marks;
        UiTheme _theme;
        bool _hidden;
        bool? _reduced;
        Rect _cluster;

        [SetUp]
        public void Open()
        {
            _theme = UiTheme.Current;
            _hidden = WorldLabelVisibility.Hidden;
            _reduced = UiMotion.ReducedOverride;
            WorldLabelVisibility.Hidden = false;
            UiMotion.ReducedOverride = false;
            UiTheme.Current = UiTheme.Skin();
            ShowcaseSprites.Initialize();
            _root = new GameObject("Quest reward labels");
            _marks = new WorldMarks(_root.transform);
        }

        [TearDown]
        public void Close()
        {
            try { UnityEngine.Object.DestroyImmediate(_root); }
            finally
            {
                WorldLabelVisibility.Hidden = _hidden;
                UiMotion.ReducedOverride = _reduced;
                UiTheme.Current = _theme;
            }
        }

        static WireQuestDrop Drop(int index, int reward, double x = X, double y = Y) =>
            new WireQuestDrop { Index = (byte)index, Reward = (byte)reward, Charges = 1, ReadyAt = 155550, X = x, Y = y };

        static CollectionsView View(params WireQuestDrop[] drops)
        {
            var item = new QuestsState { Available = true, View = new WireQuestView { Drops = drops } };
            var state = new ServerMsg.State { Tick = 6225, Items = new StateItem[] { item } };
            var view = new CollectionsView();
            typeof(CollectionsView).GetMethod("Apply", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(view, new object[] { state });
            return view;
        }

        static Vector3 Anchor(double x = X, double y = Y) =>
            ArenaView.WorldPoint((float)x, (float)y) + Vector3.up * .9f;

        TextMeshPro[] Labels() => _root.GetComponentsInChildren<TextMeshPro>(true)
            .Where(t => t.gameObject.activeSelf).ToArray();

        SpriteRenderer[] Sprites(string name) => _root.GetComponentsInChildren<SpriteRenderer>(true)
            .Where(t => t.name == name && t.enabled).ToArray();

        void Count(int expected)
        {
            Assert.That(Sprites(Glyph).Length, Is.EqualTo(expected), "one crate glyph at each visible drop point");
            Assert.That(Sprites(Back).Length, Is.EqualTo(expected));
            Assert.That(Sprites(Plate).Length, Is.EqualTo(expected), "one opaque plate for the names at each point");
            Assert.That(Labels().Length, Is.EqualTo(expected), "no superimposed labels or stale pooled text");
        }

        static Rect Box(SpriteRenderer plate)
        {
            Vector2 centre = plate.transform.position;
            Vector2 size = plate.transform.localScale;
            return new Rect(centre - size * .5f, size);
        }

        TextMeshPro AtDrop(string text)
        {
            Count(1);
            Assert.That(Sprites(Glyph).Single().transform.position, Is.EqualTo(Anchor()));
            var label = Labels().Single();
            Assert.That(label.text, Is.EqualTo(text));
            Assert.That(label.transform.position.x, Is.EqualTo(Anchor().x).Within(.001f));
            return label;
        }

        void ReadPair(string text)
        {
            var label = AtDrop(text);
            label.ForceMeshUpdate();
            var info = label.textInfo;
            Assert.That(info.lineCount, Is.EqualTo(2), "names on separate, bounded lines");
            Assert.That(label.fontSize, Is.GreaterThanOrEqualTo(2f));
            Assert.That(info.characterCount, Is.EqualTo(text.Length));
            Rect plate = Box(Sprites(Plate).Single()), back = Box(Sprites(Back).Single());
            Assert.That(plate.Overlaps(back), Is.False, "letters below the crate");
            Assert.That(plate.width, Is.LessThan(6f));
            Assert.That(plate.height, Is.LessThan(1.25f));
            Assert.That(back.yMin - plate.yMax, Is.InRange(-.001f, .2f));
            for (int i = 0; i < info.characterCount; i++)
            {
                var c = info.characterInfo[i];
                if (char.IsWhiteSpace(c.character)) continue;
                Assert.That(c.isVisible, Is.True, "missing character " + i);
                var left = label.transform.TransformPoint(c.bottomLeft);
                var right = label.transform.TransformPoint(c.topRight);
                Assert.That(left.x, Is.AtLeast(plate.xMin - .01f));
                Assert.That(right.x, Is.AtMost(plate.xMax + .01f));
                Assert.That(left.y, Is.AtLeast(plate.yMin - .01f));
                Assert.That(right.y, Is.AtMost(plate.yMax + .01f));
            }
        }

        [TestCase(21, "BlindRage")]
        [TestCase(7, "Warhorn")]
        [TestCase(12, "Forget-Me-Not Seed")]
        [TestCase(22, "StillMind")]
        public void BothDraughtsOrAReplacementShareOnePoint(int first, string name)
        {
            var a = Drop(0, first);
            var b = Drop(1, 22);
            _marks.Update(View(a, b), null, Step);
            ReadPair(name + "\nStillMind");
            var marker = Sprites(Glyph).Single();
            var label = Labels().Single();
            _marks.Update(View(b, a), null, Step);
            ReadPair(name + "\nStillMind");
            Assert.That(Sprites(Glyph).Single(), Is.SameAs(marker));
            Assert.That(Labels().Single(), Is.SameAs(label));
        }

        [Test]
        public void SingleDropKeepsItsOriginalPlacementAndFont()
        {
            _marks.Update(View(Drop(0, 12)), null, Step);
            var label = AtDrop("Forget-Me-Not Seed");
            Assert.That(label.fontSize, Is.EqualTo(2f));
            Assert.That(label.transform.position.y, Is.EqualTo(Anchor().y - .37f).Within(.001f));
            Assert.That(Sprites(Plate).Single().transform.localScale.y, Is.EqualTo(.26f).Within(.001f));
            Assert.That(Sprites(Glyph).Single().transform.localScale.x, Is.EqualTo(.42f).Within(.001f));
        }

        [Test]
        public void PickingUpOneThenBothRestoresASingleAndClearsThePool()
        {
            var a = Drop(0, 7);
            var b = Drop(1, 22);
            _marks.Update(View(a, b), null, Step);
            var first = AtDrop("Warhorn\nStillMind");
            _marks.Update(View(b), null, Step);
            var single = AtDrop("StillMind");
            Assert.That(single, Is.SameAs(first));
            Assert.That(single.fontSize, Is.EqualTo(2f));
            Assert.That(single.transform.position.y, Is.EqualTo(Anchor().y - .37f).Within(.001f));
            Assert.That(Sprites(Plate).Single().transform.localScale.y, Is.EqualTo(.26f).Within(.001f));
            _marks.Update(View(), null, Step);
            Count(0);
            _marks.Update(View(Drop(0, 21), b), null, Step);
            ReadPair("BlindRage\nStillMind");
            _marks.Update(null, null, Step);
            Count(0);
        }

        [Test]
        public void NonAdjacentDropsStayWithTheirOwnGroupEvenAfterReordering()
        {
            var a = Drop(9, 12);
            var b = Drop(5, 22, X + 128);
            var c = Drop(17, 22);
            var d = Drop(4, 7, X + 128);
            foreach (var view in new[] { View(a, b, c, d), View(d, c, b, a) })
            {
                _marks.Update(view, null, Step);
                Count(2);
                var ordered = Labels().OrderBy(q => q.transform.position.x).ToArray();
                Assert.That(ordered[0].text, Is.EqualTo("Forget-Me-Not Seed\nStillMind"));
                Assert.That(ordered[1].text, Is.EqualTo("Warhorn\nStillMind"));
                CollectionAssert.AreEquivalent(new[] { Anchor(), Anchor(X + 128) },
                    Sprites(Glyph).Select(t => t.transform.position).ToArray());
            }
        }

        [Test]
        public void DistinctSpotsNeverMergeThroughFloatRounding()
        {
            const double almost = X + .000001;
            Assert.That((float)almost, Is.EqualTo((float)X));
            var a = Drop(0, 21);
            foreach (var b in new[] { Drop(1, 21, X + 128), Drop(1, 21, almost), Drop(1, 21, X, Y + .000001) })
            {
                _marks.Update(View(a, b), null, Step);
                Count(2);
                Assert.That(Labels().All(t => t.text == "BlindRage"), Is.True);
            }
        }

        [TestCase(3)]
        [TestCase(256)]
        public void ExtraItemsAddACountAndKeepTwoFullNames(int count)
        {
            var rows = new WireQuestDrop[count];
            for (int i = 0; i < count; i++) rows[i] = Drop(i, i == 0 ? 3 : i == 1 ? 12 : 22);
            Array.Reverse(rows);
            _marks.Update(View(rows), null, Step);
            ReadPair("Shoulder Charge\nForget-Me-Not Seed +" + (count - 2));
        }

        [Test]
        public void FogPreventsOldAndNewLabelsAtTheHiddenPoint()
        {
            var a = Drop(0, 21);
            var b = Drop(1, 22);
            var c = Drop(2, 12, X + 64);
            var view = View(a, c, b);
            _marks.Update(view, (x, y) => x > X, Step);
            Count(1);
            Assert.That(Labels().Single().text, Is.EqualTo("Forget-Me-Not Seed"));
            _marks.Update(view, (x, y) => x == X, Step);
            ReadPair("BlindRage\nStillMind");
            _marks.Update(view, (x, y) => false, Step);
            Count(0);
            _marks.Update(View(Drop(0, 7), c, b), (x, y) => x > X, Step);
            Count(1);
            Assert.That(Labels().Single().text, Is.EqualTo("Forget-Me-Not Seed"));
            _marks.Update(View(Drop(0, 7), c, b), (x, y) => x == X, Step);
            ReadPair("Warhorn\nStillMind");
        }

        bool Cluster(out Rect rect) { rect = _cluster; return true; }

        void ExpectAlpha(float alpha)
        {
            Assert.That(Labels().Single().color.a, Is.EqualTo(alpha).Within(.003f));
            Assert.That(Sprites(Plate).Single().color.a, Is.EqualTo(alpha).Within(.003f));
            Assert.That(Sprites(Glyph).Single().color.a, Is.EqualTo(1f).Within(.003f));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ClearanceAndPausedFramesSurvivePickupWithoutFlashing(bool viaFlag)
        {
            var view = View(Drop(0, 21), Drop(1, 22));
            _marks.Update(view, null, Step);
            AtDrop("BlindRage\nStillMind");
            _cluster = Box(Sprites(Plate).Single());
            _marks.LocalCluster = Cluster;
            _marks.Update(view, null, Step);
            ExpectAlpha(2f / 3);
            var remaining = View(Drop(1, 22));
            _marks.Update(remaining, null, Step);
            AtDrop("StillMind");
            ExpectAlpha(1f / 3);
            _marks.Update(remaining, null, Step);
            ExpectAlpha(0);
            _cluster = new Rect(200, 200, 2, 1);
            if (viaFlag) WorldLabelVisibility.Hidden = true;
            else _root.SetActive(false);
            for (int i = 0; i < 5; i++) _marks.Update(view, null, Step);
            ExpectAlpha(0);
            if (viaFlag) WorldLabelVisibility.Hidden = false;
            else _root.SetActive(true);
            _marks.Update(view, null, Step);
            AtDrop("BlindRage\nStillMind");
            ExpectAlpha(1f / 3);
        }

        [Test]
        public void CombatAtTheBottomOfTheStackHidesTheWholePlateWithReducedMotion()
        {
            UiMotion.ReducedOverride = true;
            var view = View(Drop(0, 7), Drop(1, 22));
            _marks.Update(view, null, Step);
            AtDrop("Warhorn\nStillMind");
            var box = Box(Sprites(Plate).Single());
            _cluster = new Rect(box.center.x, box.yMin - .06f, .1f, .07f);
            _marks.LocalCluster = Cluster;
            _marks.Update(view, null, Step);
            ExpectAlpha(0);
            _cluster = new Rect(200, 200, 2, 1);
            _marks.Update(view, null, Step);
            ExpectAlpha(1);
        }

        [Test]
        public void WarmedStacksAllocateNothingAcrossEquivalentDeliveries()
        {
            var a = Drop(0, 7);
            var b = Drop(1, 22);
            var c = Drop(2, 12, X + 128);
            var d = Drop(3, 22, X + 128);
            var e = Drop(4, 21, X + 128);
            var v = View(a, c, e, b, d);
            var reordered = View(e, b, d, a, c);
            Func<float, float, bool> visible = (x, y) => true;
            _marks.Update(v, visible, Step);
            Count(2);
            var labels = Labels();
            CollectionAssert.AreEquivalent(new[] { "Warhorn\nStillMind", "Forget-Me-Not Seed\nStillMind +1" },
                labels.Select(t => t.text).ToArray());
            int tick = 0;
            Action frame = () => _marks.Update((tick++ & 1) == 0 ? reordered : v, visible, Step);
            AllocationMeter.AssertNone(frame, 200, "two stable groups in changing delivery order");
            Count(2);
        }
    }
}
