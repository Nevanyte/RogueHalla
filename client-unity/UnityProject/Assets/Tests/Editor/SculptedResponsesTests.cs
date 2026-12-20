using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using Roguehalla.Net.Ui;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Roguehalla.Client.Tests
{
    /// <summary>Check body-local ink, order, reuse, and the separate amount plate under controlled receipts.</summary>
    public sealed class SculptedResponsesTests
    {
        const BindingFlags Fields = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        const uint Id = 8;
        GameObject _root;
        SpriteActorPresenter _actors;
        float _now;
        Func<float> _clock;
        InkCanvas _ink;
        Vector3 _feet;
        static T Read<T>(object host, string name) => (T)host.GetType().GetField(name, Fields).GetValue(host);
        static void Set(object host, string name, object value) => host.GetType().GetField(name, Fields).SetValue(host, value);
        static object Run(object host, string name, params object[] args) =>
            host.GetType().GetMethod(name, Fields).Invoke(host, args);
        object Art => Read<IDictionary>(_actors, "_active")[Id];
        object Figure => Read<object>(Art, "Figure");

        [SetUp] public void Open()
        {
            _root = new GameObject("Recipient ink");
            _clock = SpriteActorPresenter.FadeClock;
            _now = 30;
            SpriteActorPresenter.FadeClock = () => _now;
            _actors = new SpriteActorPresenter(_root.transform, Resources.Load<ShowcaseCatalog>("Showcase/Catalog"));
            _ink = new InkCanvas(_root.transform, false, 1530);
        }

        [TearDown] public void Close()
        {
            SpriteActorPresenter.FadeClock = _clock;
            _ink?.Dispose();
            _actors?.DisposeSculpture();
            Object.DestroyImmediate(_root);
        }

        void Draw(int i = 0, int role = 0, bool hidden = false, bool dead = false)
        {
            float x = 475 + i * 2.4f, y = 910 - i * 1.7f;
            _feet = ArenaView.WorldPoint(x, y);
            _actors.Begin();
            _actors.Present(Id, x, y, .45f + .22f * i, 76, (FactionId)role,
                dead ? ActorStatus.Dead : ActorStatus.Alive, WeaponId.Sword,
                ActorKind.Player, null, hidden ? (ushort)256 : (ushort)0, 0, false);
            _actors.End(.05f);
        }

        bool Paint(InkMove move, byte kind = 0, float p = .27f, bool reduced = false, uint id = Id)
        {
            _ink.Begin(reduced, false);
            return (bool)Run(_actors, "PaintResponse", _ink, id, move, kind, _feet, -.45f, p, .91f, 2, 41u);
        }

        [TestCase(0)] [TestCase(1)] [TestCase(2)] [TestCase(3)] [TestCase(4)]
        public void ChestMovesWithAChampionWithoutRepositioningTheBody(int role)
        {
            _actors.EnableSculpture();
            for (int i = 0; i < 16; i++)
            {
                _now += .05f;
                Draw(i, role);
                var joint = Read<BrushFighter>(Figure, "_hero").joints.Single(t => t.name == "Chest");
                var expected = joint.position;
                expected.z = _feet.z;
                Assert.True(Paint(InkMove.Hit));
                Assert.Greater(_ink.Used, 0);
                Assert.Less((Read<Vector3>(_ink, "_origin") - expected).magnitude, .0001f);
                Assert.Less((Read<Transform>(Figure, "Root").position - _feet).magnitude, .0001f);
            }
        }

        [Test] public void NoRecipientInkForTheHiddenDeadMissingOrRetired()
        {
            _actors.EnableSculpture();
            Draw();
            Assert.False(Paint(InkMove.Hit, id: 91));
            Assert.Zero(_ink.Used);
            Assert.True(Paint(InkMove.Critical));
            Assert.Positive(_ink.Used);
            Draw(hidden: true);
            Paint(InkMove.Critical);
            Assert.Zero(_ink.Used);
            Draw(dead: true);
            Paint(InkMove.Heal);
            Assert.Zero(_ink.Used);
            _actors.Begin();
            _actors.End();
            Paint(InkMove.Block);
            Assert.Zero(_ink.Used);
        }

        [Test] public void TheSpriteAndUnsupportedRoutesKeepTheirFallback()
        {
            Draw();
            Assert.False(Paint(InkMove.Heal));
            _actors.EnableSculpture();
            Draw(1);
            Assert.False(Paint(InkMove.Heal, p: float.NaN));
            Assert.False(Paint(InkMove.Burn, 5));
            Assert.False(Paint(InkMove.Bleed, 5));
            Assert.False(Paint(InkMove.Block, 3));
            Assert.False(Paint(InkMove.Fall));
            Assert.False(Paint(InkMove.Sword));
            Assert.False(Paint(InkMove.Hit, p: 1));
            Assert.Zero(_ink.Used);
        }

        [Test] public void OneBodyHostsAllNamedContactsAndStandingResponses()
        {
            _actors.EnableSculpture();
            Draw();
            void Check(InkMove move, byte each)
            {
                Assert.True(Paint(move, each, .07f, true));
                Assert.Positive(_ink.Used);
                var start = Read<Vector3[]>(_ink, "_position").Take(_ink.Used).ToArray();
                Assert.True(Paint(move, each, .86f, true));
                Assert.AreEqual(start.Length, _ink.Used);
                CollectionAssert.AreEqual(start, Read<Vector3[]>(_ink, "_position").Take(_ink.Used));
                Assert.True(Paint(move, each, .64f));
                Assert.Positive(_ink.Used);
                Assert.Zero(_ink.Dropped);
            }
            foreach (byte b in new byte[] { 1, 2, 3, 4, 16, 17, 18, 19, 20 }) Check(MoveBook.Signature(b), b);
            foreach (var move in new[] { InkMove.Hit, InkMove.Critical, InkMove.Glance,
                InkMove.Stagger, InkMove.Block, InkMove.Heal }) Check(move, 0);
        }
        [Test] public void TheWitchKeepsTheContactOnHerBodiceAsHerReedsSway()
        {
            _actors.EnableSculpture();
            for (int k = 0; k < 8; k++)
            {
                _now += .05f;
                float x = 511 + k, y = 677 - k * 2;
                _actors.Begin();
                _actors.Present(Id, x, y, k * Mathf.PI / 4, 80, FactionId.Plague, ActorStatus.Alive, WeaponId.Wand,
                    ActorKind.RegionalMob, MobTypeId.MiasmaWitch, 0, 0, false);
                _actors.End(.05f);
                _feet = ArenaView.WorldPoint(x, y);
                var tunic = Read<Transform[]>(Figure, "_joints").Single(t => t.name == "Wardrobe");
                var expected = tunic.TransformPoint(0f, 1.017f, -.015f);
                expected.z = _feet.z;
                Assert.True(Paint(InkMove.Disease, 2));
                Assert.Positive(_ink.Used);
                Assert.Less((Read<Vector3>(_ink, "_origin") - expected).magnitude, .0005f);
            }
        }

        [Test] public void CrowdingKeepsThePointUnderTheSameArmour()
        {
            _actors.EnableSculpture();
            Draw();
            _ink.Begin(false, true);
            var centre = _feet + new Vector3(.1f, .9f);
            for (int i = 0; i < 24; i++)
                Assert.True((bool)Run(_ink, "Recipient", InkMove.Hit, (byte)0, _feet, centre,
                    -.48f, .29f, .72f, i % 5, (uint)(i + 5)));
            Assert.AreEqual(centre, Read<Vector3>(_ink, "_origin"));
            Assert.Zero(_ink.Dropped);
            Assert.Greater(_ink.Used, 0);
        }

        [TestCase(true)] [TestCase(false)]
        public void AConfirmedHealKeepsItsNumberAndOnlyTheFallbackUsesTheSheet(bool fitted)
        {
            if (fitted) _actors.EnableSculpture();
            Draw();
            var go = new GameObject("Receipt route");
            go.SetActive(false);
            go.transform.SetParent(_root.transform, false);
            var arena = go.AddComponent<ArenaView>();
            Set(arena, "_actors", _actors);
            Set(arena, "_fxRoot", _root.transform);
            var receipt = Activator.CreateInstance(typeof(ArenaView).GetNestedType("PendingFx", BindingFlags.NonPublic));
            Set(receipt, "Kind", FxKind.Heal);
            Set(receipt, "Subject", Id);
            Set(receipt, "Amount", .5f);
            Run(arena, "PresentFx", receipt);
            Assert.Zero(arena.DiagFlashes);
            Set(receipt, "Amount", 14f);
            Run(arena, "PresentFx", receipt);
            Assert.AreEqual(1, arena.DiagFlashes);
            var first = Read<IList>(arena, "_flashes")[0];
            Assert.AreEqual(!fitted, Read<bool>(first, "InkMark"));
            Assert.True(Read<SpriteRenderer>(first, "Plate").gameObject.activeSelf);
            var text = Read<TMPro.TMP_Text>(first, "Text");
            Assert.True(text.gameObject.activeSelf);
            Assert.AreEqual(Indicators.HealText(14), text.text);
            Assert.AreEqual(1, Read<int>(arena, "_strokeCount"));
            Assert.False(Read<SpriteRenderer>(first, "Sprite").gameObject.activeSelf);
        }
    }
}
