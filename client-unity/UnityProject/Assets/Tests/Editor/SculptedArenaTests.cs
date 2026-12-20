using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedArenaTests
    {
        const BindingFlags Fields = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        const uint Id = 8;
        const float X = 783.25f, Y = 1370.75f;
        GameObject _root;
        SpriteActorPresenter _actors;
        float _now;
        Func<float> _clock;
        static T Read<T>(object host, string name) => (T)host.GetType().GetField(name, Fields).GetValue(host);
        static T Value<T>(object host, string name) => (T)host.GetType().GetProperty(name, Fields).GetValue(host);
        static object Invoke(object host, string name, params object[] args)
            => host.GetType().GetMethod(name, Fields).Invoke(host, args);
        object Art(uint id = Id) => Read<IDictionary>(_actors, "_active")[id];
        object Figure(uint id = Id) => Read<object>(Art(id), "Figure");
        string Pose(uint id = Id) => Value<string>(Figure(id), "Pose");
        int Ordinal => Value<int>(Figure(), "Ordinal");
        float Heading => Value<float>(Figure(), "Heading");

        [SetUp] public void Open()
        {
            _root = new GameObject("Arena figure tests");
            _clock = SpriteActorPresenter.FadeClock;
            _now = 50;
            SpriteActorPresenter.FadeClock = () => _now;
            _actors = new SpriteActorPresenter(_root.transform, Resources.Load<ShowcaseCatalog>("Showcase/Catalog"));
            _actors.EnableSculpture();
        }

        [TearDown] public void Close()
        {
            SpriteActorPresenter.FadeClock = _clock;
            _actors?.DisposeSculpture();
            Object.DestroyImmediate(_root);
        }

        void Cue(InkMove move, float aim = 0, float prep = 0, bool strong = false, uint id = Id)
            => Invoke(_actors, "SculptureCue", id, move, aim, prep, strong);

        void Draw(FactionId role = FactionId.Fire, WeaponId weapon = WeaponId.Sword, float angle = .29f,
            float x = X, float y = Y, ActorStatus status = ActorStatus.Alive, bool local = true,
            ActorKind kind = ActorKind.Player, MobTypeId? mob = null, ushort effects = 0)
        {
            _actors.Begin();
            _actors.Present(Id, x, y, angle, 76, role, status, weapon, kind, mob, effects, 0, local);
            _actors.End();
        }

        [Test]
        public void AllFiveRigsSupportThreeReleasesForEachWeaponAndFists()
        {
            var found = new HashSet<string>();
            for (int i = 0; i < 5; i++)
            foreach (WeaponId weapon in Enum.GetValues(typeof(WeaponId)))
            {
                var role = (FactionId)i;
                void Show() => Draw(role, weapon);
                Show();
                object figure = Figure();
                var root = Read<Transform>(figure, "Root");
                Assert.IsTrue(Read<SpriteRenderer>(Art(), "Body").forceRenderingOff);
                Assert.IsTrue(Read<SpriteRenderer>(Art(), "Weapon").forceRenderingOff);
                Assert.IsFalse(Read<SpriteRenderer>(Art(), "HpBack").forceRenderingOff);
                Assert.Less((root.position - ArenaView.WorldPoint(X,Y)).magnitude, .002f);
                var skin = root.GetComponentInChildren<SkinnedMeshRenderer>();
                Assert.IsNotNull(skin);
                Assert.IsTrue(skin.sharedMaterial.shader.isSupported);
                Assert.AreEqual("RogueHalla/Sculpture/Figure", skin.sharedMaterial.shader.name);
                Assert.IsFalse(UnityEditor.ShaderUtil.ShaderHasError(skin.sharedMaterial.shader));
                var move = MoveBook.Weapon((byte)weapon);
                for (int n = 0; n < 3; n++)
                {
                    float aim = (n - 1) * 2.75f;
                    Cue(move, aim, .31f);
                    _now += .06f; Show();
                    var key = weapon + (n == 0 ? "" : n == 1 ? "Second" : "Third");
                    Assert.AreEqual(key, Pose(), role + " prepares " + key);
                    Assert.AreEqual(n, Ordinal);
                    Assert.AreEqual(aim, Heading, .0001f);
                    _now += .25f;
                    Cue(move, aim);
                    Cue(move, aim);
                    Show();
                    Assert.AreEqual(key, Pose());
                    Assert.AreEqual(n, Ordinal, "Repeating one delivery consumed another attack");
                    Assert.AreEqual(n == 2, (bool)Invoke(_actors, "IsFinishingStroke", Id));
                    found.Add(role + "-" + key);
                    _now += 1.5f;
                    Show();
                    Assert.AreEqual("Idle", Pose());
                }
            }
            Assert.AreEqual(90, found.Count);
        }

        [Test]
        public void AimStaysIndependentOfStrafingAndAStallPreservesTheReceipt()
        {
            Draw();
            _now += .05f;
            Draw(x: X - 6, angle: -1);
            Cue(InkMove.Sword, 0, .3f);
            _now += .06f;
            Draw(x: X - 12, angle: 1.5f);
            Assert.AreEqual("SwordBack", Pose());
            Assert.AreEqual(0, Heading);
            _actors.ConfirmedCue(Id, FxKind.Cancel);
            Draw(x: X - 12);
            Assert.IsFalse(Pose().StartsWith("Sword"));
            _now += .2f;
            Cue(InkMove.Sword, .7f);
            Draw(x: X - 12);
            Assert.IsTrue(Pose().StartsWith("Sword"));
            Assert.AreEqual(0, Ordinal);
            Assert.AreEqual(.7f, Heading, .0001f);
            _now += .02f;
            Draw(x: X - 12);
            Assert.AreEqual(.7f, Heading, .0001f);
            _actors.ConfirmedCue(Id, FxKind.Teleport);
            Draw(x: X + 500);
            Assert.AreEqual("Idle", Pose());
        }

        [Test]
        public void OnlyTheDeliveredTargetReceivesTheInkFrameThenItRecovers()
        {
            void Pair()
            {
                _actors.Begin();
                for (uint i = Id; i <= Id + 1; i++)
                    _actors.Present(i, X + 42 * (i - Id), Y, .2f, 90, FactionId.Holy,
                        ActorStatus.Alive, WeaponId.Wand, ActorKind.Player, null, 0, 0, i == Id);
                _actors.End();
            }
            Vector4 Response(uint id)
            {
                var b = new MaterialPropertyBlock();
                Read<Transform>(Figure(id), "Root").GetComponentInChildren<SkinnedMeshRenderer>().GetPropertyBlock(b);
                return b.GetVector("_Response");
            }
            Pair();
            _now += .3f; Pair();
            Cue(InkMove.Hit, strong:true, id:Id + 1);
            Pair();
            Assert.AreEqual(0, Response(Id).x);
            Assert.AreEqual(1, Response(Id + 1).x);
            _now += .057f; Pair();
            Assert.Zero(Response(Id + 1).x);
            Assert.Positive(Response(Id + 1).y);
            _now += .16f; Pair();
            Assert.Zero(Response(Id + 1).y);
        }

        [Test]
        public void TheRegistryHasEveryEnemyAndTheObservedSupportRoles()
        {
            var keys = new HashSet<string>();
            foreach (MobTypeId mob in Enum.GetValues(typeof(MobTypeId)))
            {
                void Stage(ActorStatus state) => Draw(kind: ActorKind.RegionalMob, mob: mob, status: state, local: false);
                Stage(ActorStatus.Alive);
                var model = Figure();
                Assert.IsNotNull(model, mob.ToString());
                Assert.AreEqual(mob.ToString(), Read<string>(model, "Key"));
                Assert.IsTrue(keys.Add(mob.ToString()));
                var mesh = Read<Transform>(model, "Root").GetComponentInChildren<SkinnedMeshRenderer>();
                Assert.IsNotNull(mesh, mob.ToString());
                Assert.IsTrue(mesh.sharedMesh.vertexCount > 120, mob.ToString());
                _now += .05f;
                Cue(InkMove.Sword, .85f, .4f);
                Stage(ActorStatus.Alive);
                StringAssert.Contains("Attack", Pose());
                _now += .38f;
                Cue(InkMove.Sword, .66f);
                Stage(ActorStatus.Alive);
                Assert.AreEqual(.66f, Heading, .0001f);
                _now += .05f;
                Stage(ActorStatus.Dead);
                StringAssert.Contains("Defeat", Pose());
                _now += 1f;
            }
            Assert.AreEqual(30, keys.Count);
            Draw(kind:ActorKind.Zombie, local:false);
            Assert.AreEqual("Zombie", Read<string>(Figure(), "Key"));
            Draw(kind:ActorKind.QuestGiver, local:false);
            Assert.AreEqual("QuestArchivist", Read<string>(Figure(), "Key"));
            Draw(kind:ActorKind.TrainingDummy, local:false);
            Assert.AreEqual("TrainingDummy", Read<string>(Figure(), "Key"));
            Draw(kind:ActorKind.TrainingDummy, local:false, weapon:WeaponId.Shield);
            Assert.AreEqual("TrainingDummy_Shield", Read<string>(Figure(), "Key"));
        }

        [Test]
        public void CameraMovesSuspendDistantSkinsAndNeverCarryAnOldStrokeAcrossHiding()
        {
            Vector3 origin = ArenaView.WorldPoint(X,Y);
            void View(Vector3 centre, ushort flags = 0)
            {
                Invoke(_actors, "SculptureViewport", true, centre, new Vector2(16,9));
                Draw(local:false, effects:flags);
            }
            View(origin);
            var original = Figure();
            Cue(InkMove.Sword);
            View(origin);
            Assert.AreEqual("Sword", Pose());
            View(origin, 256);
            Cue(InkMove.Sword);
            View(origin);
            Assert.AreEqual("Idle", Pose());
            View(origin + 30 * Vector3.right);
            Assert.IsNull(Figure());
            Assert.IsTrue(Read<SpriteRenderer>(Art(), "Body").forceRenderingOff);
            View(origin);
            Assert.AreSame(original, Figure());
            Assert.AreEqual("Idle", Pose());
            _actors.DisposeSculpture();
            Assert.IsFalse(Read<SpriteRenderer>(Art(), "Body").forceRenderingOff);
            Assert.IsEmpty(_root.GetComponentsInChildren<SkinnedMeshRenderer>(true));
        }

        [Test]
        public void AcceptedWishesUseTheirRespectiveCastIncludingTheAlternativeFrostRule()
        {
            var spells = new[] { AbilityId.Blaze, AbilityId.Trial, AbilityId.Swarm, AbilityId.Freeze, AbilityId.LastStand };
            for (int i = 0; i <= 5; i++)
            {
                var role = (FactionId)(i == 5 ? 3 : i);
                var ability = spells[(int)role];
                Draw(role);
                _actors.GetType().GetField("WallGesture", Fields).SetValue(_actors, i == 5);
                Assert.IsTrue(_actors.WishCue(Id, ability));
                _now += .035f;
                Draw(role);
                Assert.AreEqual(MoveBook.Wish((byte)ability, i == 5).ToString(), Pose());
                _now += 3;
            }
        }

        [Test]
        public void HoldTracksAimAndOnlyANearbyMatchingLaunchReleasesEvenOnTheEquipFrame()
        {
            var callback = new Action<uint, WeaponId, float>((id, weapon, angle) =>
                Cue(MoveBook.Weapon((byte)weapon), angle, id:id));
            _actors.GetType().GetField("OnRangedRelease", Fields).SetValue(_actors, callback);
            void Drawn(float aim, uint draw)
            {
                _actors.Begin();
                _actors.Present(Id, X, Y, aim, 75, FactionId.Holy, ActorStatus.Alive,
                    WeaponId.Bow, ActorKind.Player, null, 0, 0, true, drawStartedAt:draw, sampleTickMs:3900);
                _actors.End();
            }
            Drawn(-1.3f, 3700);
            Assert.AreEqual("Draw", Pose());
            _now += .45f;
            Drawn(.3f, 3700);
            Assert.AreEqual(.3f, Heading, .0001f);
            Assert.AreEqual("Draw", Pose());
            Drawn(.4f, 0);
            Assert.AreEqual("Idle", Pose(), "A cleared draw is not evidence of an arrow");
            Invoke(_actors, "QueueProjectile", Id, ProjectileKind.Arrow, X+210f, Y, -1f);
            Drawn(.4f, 0);
            Assert.AreEqual("Idle", Pose());
            Draw(FactionId.Holy, WeaponId.Shield);
            Invoke(_actors, "QueueProjectile", Id, ProjectileKind.Arrow, X+13f, Y, -.82f);
            Drawn(.4f, 0);
            Assert.AreEqual("Bow", Pose());
            Assert.AreEqual(-.82f, Heading, .0001f);
            _now += 2;
            Invoke(_actors, "QueueProjectile", Id, ProjectileKind.Ball, X, Y, 0f);
            Drawn(.4f, 0);
            Assert.AreEqual("Idle", Pose());
            Invoke(_actors, "QueueProjectile", Id, ProjectileKind.Arrow, X, Y, .31f);
            Drawn(.3f, 0);
            Assert.AreEqual("BowSecond", Pose());
        }

        [Test]
        public void ArenaForwardsOnlyAcceptedMotionAndCancellationClearsIt()
        {
            _actors.DisposeSculpture();
            var arena = _root.AddComponent<ArenaView>();
            Invoke(arena, "Awake");
            arena.EnableSculpture();
            _actors = Read<SpriteActorPresenter>(arena, "_actors");
            try
            {
                var me = new SelfView { Id = Id, Weapon = WeaponId.Axe, Faction = FactionId.Fire,
                    Hp = 100, MaxHp = 100, Status = ActorStatus.Alive };
                var others = new List<InterpActor>();
                void Frame() => arena.Present(others, me, null, .33f);
                void Send(WireFx cue) => arena.ConfirmedFx(new ServerMsg.Fx { List = new List<WireFx> { cue } });
                Frame();
                arena.LocalAttackCue(Id);
                Frame();
                Assert.AreEqual("Idle", Pose());
                Send(new WireFx { Kind = FxKind.Windup, By = Id, Ms = 450, Weapon = 4 });
                _now += .07f;
                Frame();
                Assert.AreEqual("Axe", Pose());
                Send(new WireFx { Kind = FxKind.Cancel, Id = Id });
                Frame();
                Assert.AreEqual("Idle", Pose());
                Send(new WireFx { Kind = FxKind.Swing, By = Id, Weapon = 4 });
                Frame();
                Assert.AreEqual("Axe", Pose());
                arena.ResetTransientPresentation();
                Frame();
                Assert.AreEqual("Idle", Pose());
            }
            finally { arena.ReleasePresentation(); }
        }
    }
}
