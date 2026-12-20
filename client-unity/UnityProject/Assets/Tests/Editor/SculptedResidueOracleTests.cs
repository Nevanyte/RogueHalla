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
    public sealed class SculptedResidueOracleTests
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

        [TestCaseSource(nameof(Boss))]
        public void AVisibleBossMarkIsStillBeingDrawnWhileTheBodyFalls(string key)
        {
            var mob = (MobTypeId)Enum.Parse(typeof(MobTypeId), key);
            Draw(mob);
            _time += .45f;
            Draw(mob, ActorStatus.Dead);
            _time += .71f;
            Draw(mob, ActorStatus.Dead);
            var visible = Root.GetComponentsInChildren<Renderer>().Single(r => r.name == "Boss_" + key);
            var block = new MaterialPropertyBlock();
            visible.GetPropertyBlock(block);
            var stroke = block.GetVector("_SealStroke");
            Assert.That(block.GetFloat("_Coverage"), Is.GreaterThan(.7f));
            Assert.That(stroke.z, Is.InRange(.3f, .75f), key + " should have a turning brush edge");
            Assert.AreEqual(1f, Mathf.Abs(stroke.w));
            Assert.IsTrue(visible.sharedMaterial.HasProperty("_SealStroke"));
        }
    }
}
