using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using Roguehalla.Net.Ui;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedInkTests
    {
        const BindingFlags Member = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        const uint Id = 42;
        const float X = 308, Y = 520;
        static readonly WireArchetype[] Body = { new WireArchetype { Id = 1, Hull = 1, Chest = 30 } };
        GameObject _root;
        SpriteActorPresenter _actors;
        InkCanvas _ink;
        float _time;
        Func<float> _old;
        readonly List<WeaponShape> _prior = new List<WeaponShape>();
        object _figure;
        Vector3 _foot;
        float _aim;
        InkMove _key;
        WeaponId _gear;
        FactionId _role;

        delegate bool Brush(InkCanvas brush, uint id, InkMove move, Vector3 origin, float angle,
            float phase, bool prepare, int pigment, uint seed, bool crowded);
        Brush _paint;
        static object Field(object o, string key) => o.GetType().GetField(key, Member).GetValue(o);
        static object Call(object o, string key, params object[] args)
            => o.GetType().GetMethod(key, Member).Invoke(o, args);
        static object Property(object o, string key) => o.GetType().GetProperty(key, Member).GetValue(o);

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("Moving blade");
            _time = 8;
            _old = SpriteActorPresenter.FadeClock;
            SpriteActorPresenter.FadeClock = () => _time;
            _actors = new SpriteActorPresenter(_root.transform, Resources.Load<ShowcaseCatalog>("Showcase/Catalog"));
            _actors.EnableSculpture();
            _paint = (Brush)Delegate.CreateDelegate(typeof(Brush), _actors,
                typeof(SpriteActorPresenter).GetMethod("PaintFigure", Member));
            _ink = new InkCanvas(_root.transform, false, 1200);
            _prior.Clear();
            var flags = BindingFlags.NonPublic | BindingFlags.Static;
            var rows = (Dictionary<byte, WeaponShape>)typeof(WeaponShapes).GetField("Rows", flags).GetValue(null);
            _prior.AddRange(rows.Values);
            WeaponShapes.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            WeaponShapes.Set(_prior);
            SpriteActorPresenter.FadeClock = _old;
            _ink?.Dispose();
            _actors?.DisposeSculpture();
            Object.DestroyImmediate(_root);
        }

        void Present(float x, float y, bool chest = true, bool dead = false)
        {
            _foot = ArenaView.WorldPoint(x, y);
            _actors.Begin();
            _actors.Present(Id, x, y, -.14f, 92, _role, dead ? ActorStatus.Dead : ActorStatus.Alive,
                _gear, ActorKind.Player, null, 0, 0, true);
            _actors.End();
            Call(_actors, "FigureOrigin", Id, Body, (byte)(chest ? 1 : 0));
            var art = ((IDictionary)Field(_actors, "_active"))[Id];
            _figure = Field(art, "Figure");
            Assert.Less(Vector3.Distance(_foot, ((Transform)Field(_figure, "Root")).position), .0005f);
        }

        void Wield(WeaponId weapon, int faction, float aim, bool height = true)
        {
            _aim = aim; _role = (FactionId)faction; _gear = weapon; _key = MoveBook.Weapon((byte)weapon);
            _time += 1.3f;
            Present(X, Y, height);
        }

        void Cue(bool preparing = false)
            => Call(_actors, "SculptureCue", Id, _key, _aim, preparing ? .44f : 0f, false);

        int Paint(float phase, bool prep = false, bool low = false, bool calm = false)
        {
            _ink.Begin(calm, low);
            Assert.IsTrue(_paint(_ink, Id, _key, _foot, -_aim, phase, prep, (int)_role, 31, low));
            Assert.Zero(_ink.Dropped);
            return _ink.Used;
        }

        [Test]
        public void AllSixGripsRemainRegisteredDuringOpposingTravelAndThreeSuccessiveReleases()
        {
            for (int role = 0; role < 5; role++)
            for (int gear = 0; gear < 6; gear++)
            {
                Wield((WeaponId)gear, role, -.86f);
                for (int n = 0; n < 3; n++)
                {
                    Cue(true); _time += .29f;
                    Present(X - 3, Y + 4);
                    Assert.Positive(Paint(.7f, true));
                    _time += .15f; Cue();
                    _time += .031f; Present(X - 6, Y + 8);
                    Assert.AreEqual(n, Property(_figure, "Ordinal"));
                    Assert.AreEqual(_aim, (float)Property(_figure, "Heading"), .00001f);
                    int full = Paint(.16f);
                    Assert.Positive(full);
                    Assert.LessOrEqual(Paint(.16f, false, true), full);
                    Assert.Positive(Paint(.16f, false, false, true));
                    _time += 1; Present(X, Y);
                }
            }
        }

        [Test]
        public void ShortAndNarrowWelcomeRowsConfineTheProjectedMeshAroundTheRightOrigin()
        {
            const float arc = .49f, radius = 36;
            WeaponShapes.Set(new[] { new WeaponShape { Weapon = 0, Kind = 1, Reach = radius, HalfArc = arc } });
            foreach (bool chest in new[] { false, true })
            for (int n = 0; n < 8; n++)
            {
                Wield(WeaponId.Sword, n % 5, n * Mathf.PI * .25f, chest);
                Cue(); _time += .03f; Present(X - 1, Y + 3, chest);
                int count = Paint(.15f);
                Assert.Positive(count);
                var positions = (Vector3[])Field(_ink, "_position");
                float c = Mathf.Cos(_aim), s = Mathf.Sin(_aim);
                for (int j = 0; j < count; j++)
                {
                    var v = (positions[j] - _foot) / ArenaView.Scale;
                    float y = -v.y / ArenaView.GroundSquash + (chest ? 30 : 0);
                    Assert.LessOrEqual(v.x * v.x + y * y, radius * radius + .02f);
                    Assert.LessOrEqual(Mathf.Abs(y * c - v.x * s), (v.x * c + y * s) * Mathf.Tan(arc) + .001f);
                }
            }
        }

        [Test]
        public void InterruptedStaleAndDeadWeaponsDoNotPaint()
        {
            Wield(WeaponId.Axe, 3, .71f);
            Cue(true); _time += .13f; Present(X, Y);
            Assert.Positive(Paint(.29f, true));
            Assert.Zero(Paint(.29f, true, false, true));
            _actors.ConfirmedCue(Id, FxKind.Cancel);
            Assert.Zero(Paint(.31f, true));
            Assert.Zero(Paint(.01f));
            Cue(); _time += .03f; Present(X, Y);
            Assert.Positive(Paint(.23f));
            _gear = WeaponId.Sword;
            Present(X, Y);
            Assert.Zero(Paint(.26f));
            Wield(WeaponId.Wand, 3, .71f);
            Cue(); _time += .02f; Present(X, Y, dead: true);
            Assert.Zero(Paint(.03f));
        }

        [Test]
        public void TheStrongKeyIsNeutralThenBurstsIntoTheAttackingPigment()
        {
            var tip = new int[5];
            for (int role = 0; role < 5; role++)
            {
                int Range(float time, bool reduced)
                {
                    _ink.Begin(reduced, false);
                    _ink.Paint(InkMove.Critical, Vector3.zero, 0, time / MoveBook.Seconds(InkMove.Critical), 1, role, 79);
                    var palette = (Color32[])Field(_ink, "_color");
                    int chroma = 0;
                    for (int i = 0; i < _ink.Used; i++)
                    {
                        var c = palette[i];
                        int peak = Math.Max(c.r, Math.Max(c.g, c.b));
                        chroma = Math.Max(chroma, peak - Math.Min(c.r, Math.Min(c.g, c.b)));
                    }
                    return chroma;
                }
                Assert.LessOrEqual(Range(.042f, false), 32);
                Assert.Greater(Range(.06f, false), 103);
                Assert.Greater(Range(0, true), 103, "With reduced motion skip the black-and-white key.");
                _ink.Begin(false, false);
                _ink.Paint(InkMove.Block, Vector3.zero, 0, .25f, 1, role, 6);
                var colour = ((Color32[])Field(_ink, "_color"))[0];
                int signature = colour.r * 65536 + colour.g * 256 + colour.b;
                for (int n = 0; n < role; n++) Assert.AreNotEqual(tip[n], signature);
                tip[role] = signature;
            }
        }

        [Test]
        public void TorvensBladeHasAPaintedEdgeAndRetainsItsLengthAndContactPose()
        {
            WeaponShapes.Set(new[] { new WeaponShape { Weapon = 0, Kind = 1, Reach = 112, HalfArc = Mathf.PI / 4 } });
            Wield(WeaponId.Sword, 3, .91f);
            Cue(); Present(X, Y);
            var blade = (WeaponPose)Field(_figure, "_stride");
            var hero = (BrushFighter)Field(_figure, "_hero");
            var weapon = Array.Find(hero.equipment, item => item && item.name == "Sword").GetComponent<Renderer>();
            float width = Vector3.Distance(blade.Tip, hero.right.position);
            var hit = blade.Tip;
            var block = new MaterialPropertyBlock();
            weapon.GetPropertyBlock(block);
            Assert.Positive(block.GetVector("_Response").z, "blade glaze");
            hero.body.GetPropertyBlock(block);
            Assert.Zero(block.GetVector("_Response").z, "no whole-body exposure on release");
            hero.Show(blade.Clip, blade.Clip.Release);
            Assert.Less(Vector3.Distance(hit, blade.Tip), .0003f);
            _time += .061f; Present(X, Y);
            Assert.AreEqual(width, Vector3.Distance(blade.Tip, hero.right.position), .00025f);
            float Spill(Vector3 tip)
            {
                var v = (tip - _foot) / ArenaView.Scale;
                float y = -v.y / ArenaView.GroundSquash + 30;
                float c = Mathf.Cos(_aim), s = Mathf.Sin(_aim);
                return Mathf.Abs(y * c - v.x * s) - (v.x * c + y * s);
            }
            float swept = Spill(blade.Tip);
            hero.Show(blade.Clip, blade.Clip.Release + .061f);
            Assert.LessOrEqual(swept, Spill(blade.Tip) + .01f);
            _time += .34f; Present(X, Y);
            weapon.GetPropertyBlock(block);
            Assert.Zero(block.GetVector("_Response").z);
        }

        [Test]
        public void InkUsesOneSharedBatchAndDoesNotAllocateForWarmAttacks()
        {
            Wield(WeaponId.Axe, 4, .72f);
            Cue(); _time += .03f; Present(X, Y);
            void Frame()
            {
                _ink.Begin(false, true);
                for (int j = 0; j < 64; j++) _paint(_ink, Id, _key, _foot, -_aim, .22f, false, 4, (uint)j, true);
            }
            for (int k = 0; k < 8; k++) Frame();
            long min = long.MaxValue;
            for (int i = 0; i < 4; i++)
            {
                long before = GC.GetAllocatedBytesForCurrentThread();
                for (int j = 0; j < 6; j++) Frame();
                min = Math.Min(min, GC.GetAllocatedBytesForCurrentThread() - before);
            }
            Assert.Zero(min);
            Assert.Zero(_ink.Dropped);
            Assert.Greater(_ink.Used, 64);
            Assert.Less(_ink.Used, InkCanvas.VertexLimit);
            _ink.End();
            Assert.AreEqual(1, _root.GetComponentsInChildren<InkMeshOwner>().Length);
        }
    }
}
