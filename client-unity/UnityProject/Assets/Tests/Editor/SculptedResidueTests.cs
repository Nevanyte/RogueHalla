using System;
using System.Collections;
using System.Collections.Generic;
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
    public sealed class SculptedResidueTests
    {
        const BindingFlags Fields = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        const uint Id = 51;
        const float X = 372.5f, Y = 942.25f;
        GameObject _root;
        SpriteActorPresenter _actors;
        Func<float> _old;
        float _time;
        object Active => ((IDictionary)Get(_actors, "_active"))[Id];
        object Figure => Get(Active, "Figure");
        Transform Root => (Transform)Get(Figure, "Root");
        string Pose => (string)Figure.GetType().GetProperty("Pose", Fields).GetValue(Figure);
        static object Get(object instance, string key) => instance.GetType().GetField(key, Fields).GetValue(instance);
        static object Call(object instance, string key, params object[] args) => instance.GetType().GetMethod(key, Fields).Invoke(instance, args);
        static readonly string[] Boss = { "Wyrmling", "AshDrake", "Executioner", "Gaoler", "RatOgre",
            "PoxBehemoth", "GlacialWarden", "AvalancheTroll", "BloodSaint", "Archon" };

        [SetUp] public void Begin()
        {
            _root = new GameObject("Emblem stroke clock");
            _actors = new SpriteActorPresenter(_root.transform, Resources.Load<ShowcaseCatalog>("Showcase/Catalog"));
            _actors.EnableSculpture();
            _old = SpriteActorPresenter.FadeClock;
            _time = 200;
            SpriteActorPresenter.FadeClock = () => _time;
        }

        [TearDown] public void End()
        {
            _actors.DisposeSculpture();
            SpriteActorPresenter.FadeClock = _old;
            Object.DestroyImmediate(_root);
        }

        void Draw(MobTypeId mob, ActorStatus state = ActorStatus.Alive, float facing = .7f, float x = X)
        {
            _actors.Begin();
            _actors.Present(Id, x, Y, facing, 65, FactionId.Frost, state, WeaponId.Sword,
                ActorKind.RegionalMob, mob, 0, 0, false);
            _actors.End();
            _actors.StepFades();
        }

        static MaterialPropertyBlock ReadBlock(Renderer r)
        {
            var b = new MaterialPropertyBlock();
            r.GetPropertyBlock(b);
            return b;
        }

        [TestCaseSource(nameof(Boss))]
        public void NormalAndReducedUseOneSurfaceWithTheSameGroundClock(string key)
        {
            var mob = (MobTypeId)Enum.Parse(typeof(MobTypeId), key);
            Draw(mob);
            _time += .4f;
            Draw(mob);
            _time += .08f;
            Draw(mob, ActorStatus.Dead);
            var residue = Get(Figure, "_residue");
            var body = (Renderer)Get(Figure, "_body");
            var ground = Root.position;
            float last = 0;
            Renderer previous = null;
            for (int i = 0; i <= 48; i++)
            {
                float t = i / 30f;
                float fade = Mathf.InverseLerp(.47f, .94f, t);
                foreach (bool calm in new[] { false, true })
                {
                    float value = (float)Call(residue, "Place", true, t, calm, ground.y, 2457, .71f);
                    var r = (Renderer)Get(residue, "_surface");
                    bool live = t >= .52f && t < 1.43f;
                    // The established soft fade applies outside the active boss mark.
                    Assert.AreEqual(calm && !live ? Mathf.SmoothStep(0, 1, fade) : fade, value, .00001f);
                    Assert.AreEqual(live, r != null && r.gameObject.activeSelf);
                    if (!live) continue;
                    if (previous != null) Assert.AreSame(previous, r);
                    previous = r;
                    Assert.AreEqual(2455, r.sortingOrder);
                    var b = ReadBlock(r);
                    var v = b.GetVector("_SealStroke");
                    var contrast = b.GetVector("_Emblem");
                    Assert.AreEqual(key == "Gaoler" || key == "Executioner" ? 2f : 1f, contrast.w);
                    Assert.AreEqual(ground.y, b.GetFloat("_Floor"));
                    float alpha = Mathf.SmoothStep(0, 1, (t - .52f) * 4) *
                        Mathf.SmoothStep(0, 1, (1.43f - t) * 2.5f);
                    Assert.AreEqual(.71f * alpha, b.GetFloat("_Coverage"), .0001f);
                    if (calm || t >= .90f)
                        Assert.AreEqual(Vector4.zero, v);
                    else
                    {
                        Assert.Greater(v.z, last);
                        Assert.Less(v.z, 1);
                        Assert.AreEqual(1f, v.x * v.x + v.y * v.y, .00001f);
                        last = v.z;
                    }
                    Assert.AreEqual(Vector4.zero, b.GetVector("_Response"));
                    Assert.AreEqual(ground, Root.position);
                    Assert.AreEqual(Vector4.zero, ReadBlock(body).GetVector("_SealStroke"));
                }
            }
            Assert.Greater(last, .83f);
            Assert.IsFalse(previous.gameObject.activeSelf);
            Call(residue, "Place", true, .69f, false, ground.y, 2457, .84f);
            Assert.IsTrue(previous.gameObject.activeSelf);
            Call(residue, "Place", false, .69f, false, ground.y, 2457, .84f);
            Assert.IsFalse(previous.gameObject.activeSelf);
            _time += 2;
            Draw(mob);
            Assert.IsFalse(previous.gameObject.activeSelf);
        }

        [Test]
        public void TheTwentyFleckRigsDoNotInheritABossStroke()
        {
            int count = 0;
            foreach (MobTypeId mob in Enum.GetValues(typeof(MobTypeId)))
            {
                if (Boss.Contains(mob.ToString())) continue;
                _time += 2;
                Draw(mob);
                _time += .4f;
                Draw(mob, ActorStatus.Dead);
                _time += .23f;
                Draw(mob, ActorStatus.Dead);
                var residue = Get(Figure, "_residue");
                var mark = (Renderer)Get(residue, "_surface");
                Assert.IsTrue(mark is SkinnedMeshRenderer && mark.gameObject.activeSelf);
                Assert.AreEqual(Vector4.zero, ReadBlock(mark).GetVector("_SealStroke"));
                Call(residue, "Place", true, .23f, true, Y, 345, 1f);
                Assert.IsFalse(mark.gameObject.activeSelf);
                count++;
            }
            Assert.AreEqual(20, count);
        }

        [Test]
        public void TheFigureShaderExposesAnInactiveSealByDefault()
        {
            var shader = Resources.Load<Shader>("Sculpture/Figure");
            Assert.IsFalse(UnityEditor.ShaderUtil.ShaderHasError(shader));
            int slot = shader.FindPropertyIndex("_SealStroke");
            Assert.GreaterOrEqual(slot, 0);
            Assert.AreEqual(Vector4.zero, shader.GetPropertyDefaultVectorValue(slot));
        }

        [Test]
        public void AnUnseenDeathDoesNotBeginAnEmblem()
        {
            Draw(MobTypeId.Archon, ActorStatus.Dead);
            _time += .71f;
            Draw(MobTypeId.Archon, ActorStatus.Dead);
            Assert.IsFalse(Root.GetComponentsInChildren<Renderer>().Any(r => r.name == "Boss_Archon"));
        }
    }
}
