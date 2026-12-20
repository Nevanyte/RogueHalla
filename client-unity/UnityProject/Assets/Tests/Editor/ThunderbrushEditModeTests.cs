using System;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Roguehalla.Client.Tests
{
    public sealed class ThunderbrushEditModeTests
    {
        GameObject _root;
        InkCanvas _brush;
        ArenaView _arena;

        [SetUp]
        public void Open()
        {
            _root = new GameObject("Combat ink test");
            _brush = new InkCanvas(_root.transform, false, 1500);
        }

        [TearDown]
        public void Close()
        {
            if (_arena != null) _arena.ReleasePresentation();
            _brush.Dispose();
            Object.DestroyImmediate(_root);
        }

        Mesh Sample(InkMove move, float p, bool reduced = false)
        {
            _brush.Begin(reduced, false);
            _brush.Paint(move, Vector3.zero, .62f, p, 1, 1, 79);
            _brush.End();
            Assert.Greater(_brush.Used, 0, move.ToString());
            return _root.GetComponentInChildren<MeshFilter>().sharedMesh;
        }

        [Test]
        public void EveryDrawingIsFiniteReproducibleAndUsesOneRecycledMesh()
        {
            var unique = new HashSet<int>();
            Mesh first = null;
            foreach (InkMove move in Enum.GetValues(typeof(InkMove)))
            {
                if (move == InkMove.None) continue;
                Assert.Positive(MoveBook.Seconds(move));
                var mesh = Sample(move, .37f);
                if (first == null) first = mesh;
                Assert.AreSame(first, mesh);
                Assert.IsTrue(mesh.vertices.All(v => v.z == 0 && v.sqrMagnitude < 100));
                Assert.IsTrue(mesh.triangles.All(i => i >= 0 && i < mesh.vertexCount));
                var points = mesh.vertices;
                int hash = points.Aggregate(1, (a, b) => unchecked(a * 193 + b.GetHashCode()));
                foreach (var c in mesh.colors32) hash = unchecked(hash * 151 + c.GetHashCode());
                Assert.IsTrue(unique.Add(hash), move.ToString());
                CollectionAssert.AreEqual(points, Sample(move, .37f).vertices);
            }
            Assert.AreEqual(1, _root.GetComponentsInChildren<MeshRenderer>().Length);
        }

        [Test]
        public void ReducedMotionFreezesTheDrawingAtEveryPhaseAndNeverReplaysTheFlash()
        {
            foreach (InkMove move in Enum.GetValues(typeof(InkMove)))
            {
                if (move == InkMove.None) continue;
                var first = Sample(move, .01f, true);
                var points = first.vertices;
                var paint = first.colors32;
                var later = Sample(move, .83f, true);
                CollectionAssert.AreEqual(points, later.vertices, move.ToString());
                CollectionAssert.AreEqual(paint, later.colors32, move.ToString());
            }
            Assert.AreNotEqual(Sample(InkMove.Critical, 0).vertexCount, Sample(InkMove.Critical, 0, true).vertexCount);
        }

        [Test]
        public void ImpactKeyHoldsThenChangesAndASwingIsDifferent()
        {
            var first = Sample(InkMove.Critical, 0).vertices;
            CollectionAssert.AreEqual(first, Sample(InkMove.Critical, .12f).vertices);
            CollectionAssert.AreNotEqual(first, Sample(InkMove.Critical, .21f).vertices);
            CollectionAssert.AreNotEqual(first, Sample(InkMove.Sword, 0).vertices);
            Assert.AreEqual(InkMove.None, MoveBook.Wish(9, true));
            Assert.AreEqual(InkMove.None, MoveBook.Weapon(6));
            Assert.AreEqual(InkMove.None, MoveBook.Signature(15));
            for (byte j = 0; j < 6; j++) Assert.AreNotEqual(InkMove.None, MoveBook.Weapon(j));
            for (byte j = 0; j < 255; j++) Assert.AreEqual(WireFx.HitKindValid(j), MoveBook.Signature(j) != InkMove.None);
        }

        [Test]
        public void ExceedingTheBudgetKeepsWholePrimitivesAndInvalidInputsStayInvisible()
        {
            _brush.Begin(false, false);
            for (int i = 0; i < 90; i++) _brush.Paint(InkMove.Trial, Vector3.zero, 0, .44f, 1, 1, (uint)i);
            _brush.End();
            Assert.Greater(_brush.Dropped, 0);
            Assert.LessOrEqual(_brush.Used, InkCanvas.VertexLimit);
            var mesh = _root.GetComponentInChildren<MeshFilter>().sharedMesh;
            Assert.Zero(mesh.triangles.Length % 3);
            Assert.IsTrue(mesh.triangles.All(i => i >= 0 && i < mesh.vertexCount));
            _brush.Begin(false, false);
            _brush.Paint(InkMove.Blaze, Vector3.zero, float.NaN, .5f, 1, 0, 0);
            _brush.Paint(InkMove.Blaze, Vector3.zero, 0, 1, 1, 0, 0);
            _brush.Paint(InkMove.Blaze, Vector3.zero, 0, -.01f, 1, 0, 0);
            _brush.Paint(InkMove.Hit, new Vector3(0, float.PositiveInfinity), 0, .05f, 1, 0, 0);
            _brush.End();
            Assert.Zero(_brush.Used);
            Assert.False(_root.GetComponentInChildren<MeshRenderer>().enabled);
        }

        [Test]
        public void WallDrawsOnlyAtDeliveredTilesNeverAtAnInferredAnchorOrOnACage()
        {
            var actors = new SpriteActorPresenter(_root.transform, null);
            var wishes = new WishFxPresenter(_root.transform, actors) { FrostWish = FrostWishKind.Wall };
            wishes.Accept(new WireFx { Kind = FxKind.WishLanded, Ability = 0, HasAnchor = true, AnchorX = 100, AnchorY = 90, EventTime = 100 });
            wishes.Tick(200, .016f);
            Assert.Zero(wishes.StrokeVertices);
            var row = new AreaView { Kind = AreaKind.Wall, StartedAt = 100, EndsAt = 900, Tiles = new[] { new MapTile(4, 5), new MapTile(8, 5) } };
            wishes.PresentAreas(new[] { row });
            wishes.Tick(235, .016f);
            Assert.Positive(wishes.StrokeVertices);
            var mesh = _root.GetComponentsInChildren<MeshFilter>().Single(f => f.sharedMesh.name == "Brush drawing").sharedMesh;
            Assert.IsTrue(mesh.vertices.All(v => Mathf.Abs(v.x - 4.5f) < .92f || Mathf.Abs(v.x - 8.5f) < .92f));
            row.Radius = 1;
            wishes.PresentAreas(new[] { row });
            wishes.Tick(236, .016f);
            Assert.Zero(wishes.StrokeVertices);
            wishes.Reset();
            wishes.Dispose();
        }

        const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        void InitArena()
        {
            _arena = _root.AddComponent<ArenaView>();
            typeof(ArenaView).GetMethod("Awake", Private).Invoke(_arena, null);
        }
        int Count => (int)typeof(ArenaView).GetField("_strokeCount", Private).GetValue(_arena);
        void Send(WireFx cue) => _arena.ConfirmedFx(new ServerMsg.Fx { List = new List<WireFx> { cue } });

        [Test]
        public void ArenaCancelsWindupGatesContactAndClearsRemovedActorsAndClockCuts()
        {
            InitArena();
            var me = new SelfView { Id = 41, Weapon = WeaponId.Axe, Faction = FactionId.Fire, Hp = 100, MaxHp = 100, Status = ActorStatus.Alive };
            var empty = new List<InterpActor>();
            _arena.Present(empty, me, null, 0);
            _arena.LocalAttackCue(41);
            Assert.Zero(Count);
            Send(new WireFx { Kind = FxKind.Windup, By = 41, Ms = 450, Weapon = 4 });
            Assert.AreEqual(1, Count);
            Send(new WireFx { Kind = FxKind.Cancel, Id = 41 });
            Assert.Zero(Count);
            Send(new WireFx { Kind = FxKind.Hit, Victim = 41, Amount = 11 });
            Send(new WireFx { Kind = FxKind.Hit, Victim = 41, Amount = 16, Critical = true });
            Assert.AreEqual(1, Count, "Do not replay a simultaneous accent");
            _arena.Present(empty, me, null, 0);
            _arena.Present(empty, null, null, 0);
            Assert.Zero(Count);
            _arena.Present(empty, me, null, 0);
            Send(new WireFx { Kind = FxKind.Heal, Id = 41, Amount = .4f });
            Assert.Zero(Count);
            Send(new WireFx { Kind = FxKind.Heal, Id = 41, Amount = 7 });
            Assert.AreEqual(1, Count);
            _arena.ResetTransientPresentation();
            Assert.Zero(Count);
        }

        sealed class Disconnected : ITransport
        {
            public event Action Opened { add { } remove { } }
            public event Action<byte[]> Received { add { } remove { } }
            public event Action<string> Closed { add { } remove { } }
            public void Connect(string url) { }
            public void Poll() { }
            public void Send(byte[] frame) { }
            public void Close() { }
        }

        [Test]
        public void PrivateCastsRequireTheCurrentOwnerAndStopOnSessionChange()
        {
            InitArena();
            var me = new SelfView { Id = 41, Weapon = WeaponId.Sword, Faction = FactionId.Fire, Hp = 100, MaxHp = 100, Status = ActorStatus.Alive };
            _arena.Present(new List<InterpActor>(), me, null, 0);
            var vision = typeof(ArenaView).GetField("_visionSession", Private);
            var show = typeof(ArenaView).GetMethod("OnVisionEvents", Private);
            var tick = typeof(ArenaView).GetMethod("DrawStrokes", Private);
            var s = new Session(new Disconnected(), new SessionOptions());
            var identity = new ServerMsg.Welcome { PlayerId = 43 };
            typeof(Session).GetProperty("Welcome").SetValue(s, identity);
            var ev = new WireEvent { Kind = EventKind.Toast, ToastText = "Used Hook" };
            var batch = new object[] { new ServerMsg.Events { List = { ev } } };
            show.Invoke(_arena, batch);
            Assert.Zero(Count);
            vision.SetValue(_arena, s);
            show.Invoke(_arena, batch);
            Assert.Zero(Count);
            identity.PlayerId = me.Id;
            ev.ToastText = "Used Hook?";
            show.Invoke(_arena, batch);
            Assert.Zero(Count);
            ev.ToastText = "Used Hook";
            show.Invoke(_arena, batch);
            tick.Invoke(_arena, new object[] { false });
            Assert.AreEqual(1, Count);
            var root = _root.transform.Find("Combat brush");
            var art = root.GetComponentsInChildren<MeshRenderer>().Single(r => r.enabled);
            var body = _root.transform.Find("Observed actor/Authored character").GetComponent<SpriteRenderer>();
            Assert.AreEqual(body.sortingOrder - 10, art.sortingOrder);
            identity.PlayerId = 0;
            tick.Invoke(_arena, new object[] { false });
            Assert.Zero(Count);
            Assert.IsFalse(art.enabled);
            vision.SetValue(_arena, null);
        }

        [Test]
        public void RepaintingWarmWishesAndContactUsesNoManagedAllocations()
        {
            Action paint = () =>
            {
                _brush.Begin(false, false);
                _brush.Paint(InkMove.Blaze, Vector3.zero, 0, .24f, 1, 0, 34);
                _brush.Paint(InkMove.Trial, Vector3.right, .3f, .55f, 1, 1, 51);
                _brush.Paint(InkMove.Critical, Vector3.left, .6f, .1f, 1, 2, 61);
                _brush.End();
            };
            for (int n = 0; n < 5; n++) paint();
            Assert.Zero(_brush.Dropped);
            AllocationMeter.AssertNone(paint, 32, "warm brush geometry including upload");
        }

        [Test]
        public void QuestMarkersKeepOnlyThePrivateSeedAboveFogAndExpireWithTheRow()
        {
            InitArena();
            var fields = new[] { new AreaView { Kind = AreaKind.QuestFalcon, X2 = 220 }, new AreaView { Kind = AreaKind.QuestSeed } };
            var rows = new CollectionsView();
            typeof(CollectionsView).GetProperty("Fields").SetValue(rows, fields);
            _arena.PresentCollections(rows);
            var root = _root.transform.Find("Combat brush");
            var lit = root.GetComponentsInChildren<MeshRenderer>().Where(r => r.enabled).ToArray();
            Assert.AreEqual(2, lit.Length);
            Assert.AreEqual(1, lit.Count(r => r.sortingOrder > VisionFog.SortingOrder));
            _arena.PresentCollections(null);
            Assert.IsFalse(root.GetComponentsInChildren<MeshRenderer>().Any(r => r.enabled));
        }
    }
}
