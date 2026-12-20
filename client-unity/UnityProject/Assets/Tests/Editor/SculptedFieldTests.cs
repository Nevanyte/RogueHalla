using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Roguehalla.Client.Tests
{
    public abstract class ObservedField
    {
        protected const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
        protected ArenaView Arena;
        protected CollectionsView View;
        protected GameObject Host;
        protected bool Sight = true;

        [SetUp]
        public void Mount()
        {
            Sight = true;
            ShowcaseSprites.Initialize();
            Host = new GameObject("Public collection study");
            Arena = Host.AddComponent<ArenaView>();
            if (Get("_propsRoot") == null) typeof(ArenaView).GetMethod("Awake", Hidden).Invoke(Arena, null);
            View = new CollectionsView();
            Field("_markVisible", (Func<float, float, bool>)((x, y) => Sight));
            Field("_sourceTimeMs", 1000d);
        }

        [TearDown]
        public void Release()
        {
            Arena.ReleasePresentation();
            Object.DestroyImmediate(Host);
        }

        protected object Get(string key) => typeof(ArenaView).GetField(key, Hidden).GetValue(Arena);
        protected void Field(string key, object value) => typeof(ArenaView).GetField(key, Hidden).SetValue(Arena, value);
        protected void Feed(string key, object rows) => Assign(View, key, rows);
        protected static void Assign(object target, string key, object value) =>
            target.GetType().GetProperty(key).SetValue(target, value);

        protected static T Read<T>(object source) => (T)Activator.CreateInstance(
            typeof(T), Hidden, null, new[] { source }, null);

        protected MeshFilter[] Figures() => Host.GetComponentsInChildren<MeshFilter>().Where(
            f => f.transform.parent != null && f.transform.parent.name == "Painted field objects" &&
                f.sharedMesh != null && f.GetComponent<MeshRenderer>().enabled).ToArray();

        protected MeshFilter Find(string key)
        {
            var parts = Figures().Where(x => x.sharedMesh.name == key).ToArray();
            Assert.AreEqual(1, parts.Length, key + " in " + string.Join(", ", Names()));
            return parts[0];
        }
        protected string[] Names() => Figures().Select(x => x.sharedMesh.name).ToArray();
        protected static void Near(Vector3 actual, Vector3 expected) =>
            Assert.Less(Vector3.Distance(actual, expected), .00008f, actual + " should be " + expected);

        protected static Vector4 Ink(MeshFilter m, string key = "_Paint")
        {
            var data = new MaterialPropertyBlock();
            m.GetComponent<MeshRenderer>().GetPropertyBlock(data);
            return data.GetVector(key);
        }

        protected void Draw()
        {
            Arena.EnableSculpture();
            Arena.PresentCollections(View);
        }

        protected object Brush(string key, params object[] args)
        {
            var surface = Get("_fieldwork");
            return surface.GetType().GetMethod(key).Invoke(surface, args);
        }

        protected void Begin(float time, bool reduced = false) =>
            Brush("Begin", reduced, time, 1000d, false, Vector2.zero, Vector2.zero, null);
    }

    public sealed class SculptedFieldTests : ObservedField
    {
        [Test]
        public void PropsUseTheDeliveredIdentityAtTheSameFeetEvenWhenOrderChanges()
        {
            const float x = 128, y = 117;
            string[] expected = { "Sword", "Bow", "Wand", "Shield", "Axe", "Pebble", "Coffer", "Body",
                "Corpse", "WindEmblem", "Cannon", "QuestParcel", "Heal", "RebirthEgg" };
            var props = new PropView[expected.Length];
            for (int i = 0; i < props.Length; i++)
                props[i] = new PropView {
                    Kind = i < 6 ? PropAppearance.Ground : (PropAppearance)(i - 4),
                    Weapon = i < 5 ? (WeaponId?)i : null, Handle = new PickupHandle((uint)i + 1),
                    X = x + i * 8, Y = y + i, Focused = i == 4
                };
            Feed("Props", props);
            Arena.PresentCollections(View);
            Assert.IsNull(Get("_fieldwork"), "The explicit comparison path stays available");
            Draw();
            for (int i = 0; i < expected.Length; i++)
                Near(Find(expected[i]).transform.position, ArenaView.WorldPoint(x + i * 8, y + i));
            Near(Find("Focus").transform.position, Find("Axe").transform.position);
            var ids = Figures().Select(x => x.GetInstanceID()).ToArray();
            Array.Reverse(props);
            Arena.PresentCollections(View);
            CollectionAssert.AreEquivalent(ids, Figures().Select(x => x.GetInstanceID()));
            Near(Find("Sword").transform.position, ArenaView.WorldPoint(x, y));
            Assert.IsEmpty(Host.GetComponentsInChildren<Collider>());
            Arena.PresentCollections(null);
            Assert.IsEmpty(Figures());
        }

        [Test]
        public void DeliveryAcrossFogShowsOnlyTheHatchingShell()
        {
            Sight = false;
            var props = new[] {
                new PropView { Kind = PropAppearance.RebirthEgg, X = 30, Y = 35 },
                new PropView { Kind = PropAppearance.RebirthEgg, X = 70, Y = 55, Hatching = true },
                new PropView { Kind = PropAppearance.Ground, Weapon = WeaponId.Axe, Focused = true }
            };
            Feed("Props", props);
            Draw();
            CollectionAssert.AreEquivalent(new[] { "RebirthEgg", "Focus" }, Names());
            var egg = Find("RebirthEgg");
            Near(egg.transform.position, ArenaView.WorldPoint(70, 55));
            Assert.Greater(egg.GetComponent<MeshRenderer>().sortingOrder, VisionFog.SortingOrder);
            props[1].Hatching = false;
            Arena.PresentCollections(View);
            Assert.IsEmpty(Figures());
        }

        [Test]
        public void QuestObjectsRequireTheRightReferenceAndTaskKind()
        {
            string[] names = { "bloom-plague", "shards-frost", "ashcap-fire", "chains-sentenced", "tithe-holy",
                "cache", "tithe-rim", "banner-fire", "banner-frost", "banner-plague", "banner-sentenced",
                "banner-holy", "long-haul", "a-different-objective" };
            var rows = new WireQuestRow[names.Length];
            var props = new PropView[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                var key = new QuestHandle((uint)i + 1);
                rows[i] = new WireQuestRow { Handle = key, Def = names[i] };
                props[i] = new PropView { QuestRef = key, QuestFetch = i >= 7, X = 64 + i * 16,
                    Y = 62, Kind = PropAppearance.QuestItem };
            }
            Array.Reverse(rows);
            Feed("Props", props);
            Feed("Quests", Read<QuestView>(new QuestsState { Available = true, View = new WireQuestView { Rows = rows } }));
            Draw();
            for (int i = 0; i < 13; i++)
                Near(Find(names[i]).transform.position, ArenaView.WorldPoint(props[i].X, props[i].Y));
            Assert.AreEqual(1, Names().Count(x => x == "QuestParcel"));
            props[0].QuestFetch = true;
            props[7].QuestFetch = false;
            props[3].QuestRef = default;
            props[8].QuestRef = new QuestHandle(45);
            Arena.PresentCollections(View);
            Assert.AreEqual(5, Names().Count(x => x == "QuestParcel"));
            Feed("Quests", Read<QuestView>(new QuestsState()));
            Arena.PresentCollections(View);
            Assert.AreEqual(props.Length, Names().Count(x => x == "QuestParcel"));
        }

        [Test]
        public void DroppedRewardsKeepAllTwentySixIdsAndAnUnknownFallback()
        {
            var drops = Enumerable.Range(0, 27).Select(i => new WireQuestDrop {
                X = 115 + i * 10, Y = 61, Index = (byte)i, Reward = (byte)i
            }).ToArray();
            Feed("Quests", Read<QuestView>(new QuestsState { Available = true, View = new WireQuestView { Drops = drops } }));
            Draw();
            for (int i = 0; i < 26; i++)
                Near(Find("Seal" + i).transform.position, ArenaView.WorldPoint(115 + i * 10, 61) + Vector3.up * .12f);
            CollectionAssert.Contains(Names(), "QuestParcel");
            Sight = false;
            Arena.PresentCollections(View);
            Assert.IsEmpty(Figures());
        }

        [Test]
        public void ProjectilesRespectHeightAndBearingWithoutGuessingAnOwner()
        {
            var shots = new NetProjectileView[1];
            Feed("Projectiles", shots);
            Draw();
            foreach (var kind in new[] { ProjectileKind.Arrow, ProjectileKind.Ball })
            foreach (float elevation in new[] { 0f, 19f, 40f })
            for (int j = 0; j < 8; j++)
            {
                float a = Mathf.PI * j / 4;
                shots[0] = new NetProjectileView { Kind = kind, Owner = j % 2 == 0 ? 43u : (uint?)null,
                    X = 144.25f, Y = 128.5f, Facing = a, Height = elevation };
                Arena.PresentCollections(View);
                string key = kind == ProjectileKind.Arrow ? "Neutral-Arrow" : "Neutral-Orb";
                var shot = Find(key).transform;
                Near(shot.position, ArenaView.ProjectileDrawPoint(144.25f, 128.5f, elevation));
                var aim = new Vector2(Mathf.Cos(a), -Mathf.Sin(a) * ArenaView.GroundSquash);
                Assert.Greater(Vector2.Dot(aim.normalized, ((Vector2)shot.forward).normalized), .99999f);
                if (elevation <= 0) CollectionAssert.DoesNotContain(Names(), "Shadow");
                else Near(Find("Shadow").transform.position, ArenaView.WorldPoint(144.25f, 128.5f));
            }
            Arena.PresentCollections(null);
            Assert.IsEmpty(Figures());
        }
    }
}
