using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Roguehalla.Client.Tests
{
    /// <summary>Exercise the real arena switches and verify the active art, timing and fallback.</summary>
    public sealed class ResourceStageRuntimeTests
    {
        const BindingFlags Fields = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        const BindingFlags Class = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        static T Read<T>(object value, string key) => (T)value.GetType().GetField(key, Fields).GetValue(value);
        GameObject _root;
        ArenaView _view;
        SpriteActorPresenter _actors;
        int _before;

        [SetUp] public void Start()
        {
            _before = LegacyVisualCatalog.LoadAttempts;
            _root = new GameObject("Independent resources");
            _view = _root.AddComponent<ArenaView>();
            typeof(ArenaView).GetMethod("Awake", Fields).Invoke(_view, null);
            _actors = Read<SpriteActorPresenter>(_view, "_actors");
        }

        [TearDown] public void Close()
        {
            _actors?.DisposeSculpture();
            if (_root) Object.DestroyImmediate(_root);
        }

        object Show(ActorKind kind, FactionId faction, MobTypeId? mob, WeaponId weapon)
        {
            _actors.Begin();
            _actors.Present(8, 452, 512, .36f, 77, faction, ActorStatus.Alive, weapon, kind, mob, 0, 0, kind == ActorKind.Player);
            _actors.End();
            return Read<IDictionary>(_actors, "_active")[8u];
        }

        [Test] public void SculpturesCarryTimingWithoutLoadingAnyFrames()
        {
            _view.EnableSculpture();
            var bank = SculptureActorFacts.Load();
            void Check(object actor)
            {
                var look = Read<ShowcaseCatalog.Appearance>(actor, "Appearance");
                Assert.IsNotNull(Read<object>(actor, "Figure"));
                Assert.IsTrue(Read<SpriteRenderer>(actor, "Body").forceRenderingOff);
                Assert.IsTrue(Read<SpriteRenderer>(actor, "Weapon").forceRenderingOff);
                if (look == null) return;
                Assert.IsTrue(bank.TryHeadTop(look, out float top));
                Assert.Greater(top, 0f);
                Assert.IsTrue(look.Idle.All(sprite => sprite == null));
                Assert.IsTrue(look.Attack.All(sprite => sprite == null));
            }
            for (int f = 0; f < 5; f++)
                for (int w = 0; w < 6; w++)
                    Check(Show(ActorKind.Player, (FactionId)f, null, (WeaponId)w));
            for (int i = 0; i < 30; i++)
                Check(Show(ActorKind.RegionalMob, (FactionId)(i / 6), (MobTypeId)i, WeaponId.Fists));
            foreach (var kind in new[] { ActorKind.Zombie, ActorKind.TrainingDummy, ActorKind.QuestGiver })
                Check(Show(kind, FactionId.Holy, null, WeaponId.Fists));
            Assert.AreEqual(_before, LegacyVisualCatalog.LoadAttempts);
        }

        [Test] public void ClassicBodyStillUsesTheOriginalFrames()
        {
            var actor = Show(ActorKind.Player, FactionId.Frost, null, WeaponId.Wand);
            var bank = Read<ShowcaseCatalog.Appearance>(actor, "Appearance");
            Assert.AreSame(LegacyVisualCatalog.Load().Find(bank.Key), bank);
            Assert.IsFalse(Read<SpriteRenderer>(actor, "Body").forceRenderingOff);
            Assert.IsTrue(bank.Idle.Any(sprite => sprite));
            Assert.IsNull(Read<object>(actor, "Figure"));
        }

        [Test] public void AudioAndTheRightHandStillHaveIndependentLifetimes()
        {
            _view.EnableSculpture();
            var sound = ShowcaseSoundBank.Load();
            var actors = SculptureActorFacts.Load();
            var hero = Show(ActorKind.Player, FactionId.Fire, null, WeaponId.Axe);
            _actors.ConfirmedCue(8, FxKind.Swing, WeaponId.Axe, .4f);
            Assert.Greater(Read<float>(hero, "AttackUntil"), Read<float>(hero, "AttackAt"));
            Assert.AreSame(sound, ShowcaseSoundBank.Load());
            Assert.AreSame(actors, SculptureActorFacts.Load());
            Assert.AreEqual(_before, LegacyVisualCatalog.LoadAttempts);
        }

        [Test] public void SculptedRoomKeepsThePointerSurfaceWithoutTheOldIllustration()
        {
            var mode = typeof(Bootstrap).GetProperty("UseSculpture", Class);
            var old = mode.GetValue(null);
            var host = new GameObject("Test hall", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
            try
            {
                mode.SetValue(null, true);
                var room = host.AddComponent<HubAtriumView>();
                room.Initialize(host.transform, _ => { });
                room.ApplyArea(8, 8, 960, 600);
                room.SetVisible(true);
                var floor = room.Room.Find("Floor").GetComponent<Image>();
                Assert.IsTrue(floor.raycastTarget);
                Assert.IsFalse(Read<bool>(room, "_flatHallAttached"));
                Assert.IsNotNull(room.Room.GetComponentInChildren<RawImage>());
                typeof(HubAtriumView).GetMethod("ShowFlatHall", Fields).Invoke(room, null);
                Assert.IsTrue(Read<bool>(room, "_flatHallAttached"));
                Assert.AreSame(Resources.Load<Sprite>(HubArtworkContract.GuildHallResource), floor.sprite);
            }
            finally { Object.DestroyImmediate(host); mode.SetValue(null, old); }
        }
    }
}
