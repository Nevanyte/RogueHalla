using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using NUnit.Framework;
using Roguehalla.Net;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedWardrobeTests
    {
        GameObject _root;
        IDisposable _models;
        const BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
        static Type Class(string name) => typeof(HubArtworkAssets).Assembly.GetType("Roguehalla.Client." + name, true);
        static object Build(string type, params object[] args) => Activator.CreateInstance(Class(type), All, null, args, null);
        static T Field<T>(object item, string field) => (T)item.GetType().GetField(field, All).GetValue(item);
        static T Property<T>(object item, string name) => (T)item.GetType().GetProperty(name, All).GetValue(item);
        static object Call(object target, string method, params object[] args) =>
            (target as Type ?? target.GetType()).GetMethod(method, All).Invoke(target is Type ? null : target, args);
        static object Recipe(string id) => Call(Class("WardrobeCatalog"), "ById", id);
        static object Model(int role) => Call(Class("WardrobeCatalog"), "For", role);
        static Sprite Preview(string id) => (Sprite)Call(Class("WardrobeCatalog"), "Preview", id);
        static object Fit(AccountFullCosmetics owned) => Call(Class("WardrobeLook"), "Fit", owned);
        static Transform Root(object actor) => Field<Transform>(actor, "Root");
        static bool Visible(Component stream) => Property<bool>(stream, "Visible");
        static Component Thread(object actor) => Root(actor).GetComponentInChildren(Class("WalkingInk"), true);
        [SetUp] public void Stage() { _root = new GameObject("Fittings"); }
        [TearDown] public void Close()
        {
            _models?.Dispose();
            _models = null;
            UnityEngine.Object.DestroyImmediate(_root);
        }

        static AccountFullCosmetics Items(params string[] ids)
        {
            var equipped = ids.ToDictionary(id => Field<string>(Recipe(id), "slot"));
            return new AccountFullCosmetics(ids, equipped);
        }

        static AccountHubSnapshot View(AccountFullCosmetics inventory, string selected = "elm", string name = "elm",
            AccountHubState state = AccountHubState.Owned, string summary = "elm")
        {
            AccountFullProfile Entry(string id) => new AccountFullProfile(id, 0, 0, new Dictionary<string, long>(),
                new AccountFullStats(0, 0, 0, 0, 0), inventory, new Dictionary<string, long>(),
                new AccountFullProgress(0, 0, 0, new Dictionary<string, long>(), new Dictionary<string, long>()));
            var flags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
            var profile = (AccountHubProfile)Activator.CreateInstance(typeof(AccountHubProfile), flags,
                null, new object[] { Entry(summary) }, null);
            return (AccountHubSnapshot)Activator.CreateInstance(typeof(AccountHubSnapshot), flags, null,
                new object[] { selected, state, AccountFailure.None, AccountConnectionFailure.None,
                    default(AccountCredentialRecovery), profile, AccountRefreshReason.User,
                    name == null ? null : Entry(name), AccountFailure.None }, null);
        }

        [Test] public void CatalogueAndAllCardsMatchExactlyIncludingTitles()
        {
            var data = Resources.Load<TextAsset>("Account/cosmetics");
            Assert.True(AccountFullJson.TryCosmeticCatalog(data.text, out var catalogue));
            Assert.AreEqual(57, catalogue.Count());
            var boxes = new HashSet<Rect>();
            foreach (var item in catalogue)
            {
                var entry = Recipe(item.Id);
                Assert.NotNull(entry, item.Id);
                Assert.AreEqual(item.Slot, Field<string>(entry, "slot"));
                var image = Preview(item.Id);
                Assert.NotNull(image);
                Assert.AreSame(image, HubArtworkAssets.EquipmentPreview(item.Id));
                Assert.That(boxes.Add(image.rect), Is.True, item.Id);
                var look = Fit(Items(item.Id));
                Assert.NotNull(look, item.Id);
                if (Field<string>(entry, "slot") == "title") Assert.AreEqual(item.Text, Property<string>(look, "Title"), item.Id);
                if (Field<string>(entry, "slot") == "trail") Assert.AreEqual(item.Id, Property<string>(look, "Trail"));
            }
            Assert.IsNull(Recipe("skin-CRIMSON"));
            Assert.IsNull(Preview("unknown"));
            Assert.IsNull(Preview(null));
            Assert.IsNull(Fit(new AccountFullCosmetics(new[] {"skin-crimson","unknown"},
                new Dictionary<string,string> { ["skin"] = "unknown", ["outline"] = "skin-crimson" })));
            Assert.IsNull(Fit(new AccountFullCosmetics(Array.Empty<string>(),
                new Dictionary<string,string> { ["skin"] = "skin-crimson" })));
        }

        [TestCase(HubCosmeticsTab.Shop, 57)]
        [TestCase(HubCosmeticsTab.Wardrobe, 37)]
        [TestCase(HubCosmeticsTab.Titles, 20)]
        public void CompactControlsRemainLegibleWithFullTextScale(HubCosmeticsTab tab, int count)
        {
            var ui = new GameObject("Compact shop", typeof(RectTransform), typeof(Canvas), typeof(UnityEngine.UI.GraphicRaycaster));
            ui.transform.SetParent(_root.transform, false);
            ui.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            ((RectTransform)ui.transform).sizeDelta = new Vector2(1024, 640);
            var shop = ui.AddComponent<HubCosmeticsView>();
            shop.Initialize(ui.transform, null);
            shop.Show(tab);
            shop.ApplyViewport(new HudViewport(1, 1024, 640));
            Call(shop, "RebuildCards");
            shop.RefreshScale(1.5f);
            Canvas.ForceUpdateCanvases();
            var cards = shop.Root.GetComponentsInChildren<UnityEngine.UI.Image>(true)
                .Where(x => x.name == "EquipmentPreview").ToArray();
            Assert.AreEqual(count, cards.Length);
            Assert.That(cards.All(c => c.sprite && !c.raycastTarget && c.preserveAspect), Is.True);
            var words = shop.Root.GetComponentsInChildren<TMPro.TMP_Text>().Where(x => x.name == "Label").ToArray();
            Assert.That(words.Length, Is.GreaterThanOrEqualTo(5));
            foreach (var t in words)
            {
                t.ForceMeshUpdate();
                Assert.That(t.textInfo.lineCount, Is.EqualTo(1), t.text);
                Assert.IsFalse(t.isTextOverflowing || t.isTextTruncated, t.text);
                Assert.LessOrEqual(t.textBounds.size.x, t.rectTransform.rect.width + 2, t.text);
            }
        }

        [Test] public void ObservationsExpireWithTheOwnerOrWhenAnItemIsRemoved()
        {
            var observer = Build("WardrobeObserver");
            object Read(AccountHubSnapshot snapshot, string name) => Call(observer, "Read", snapshot, name);
            var clothes = Items("skin-lime", "trail-sparks", "title-victor");
            var a = View(clothes);
            var look = Read(a, "elm");
            Assert.AreEqual("Victor", Property<string>(look, "Title"));
            Assert.AreSame(look, Read(a, "elm"));
            Assert.IsNull(Read(a, "different"));
            Assert.IsNull(Read(View(clothes, selected:"reed"), "elm"));
            Assert.IsNull(Read(View(clothes, name:"reed"), "elm"));
            Assert.IsNull(Read(View(clothes, summary:"reed"), "elm"));
            Assert.IsNull(Read(View(clothes, name:null), "elm"));
            Assert.IsNull(Read(View(clothes, state:AccountHubState.Refreshing), "elm"));
            Assert.NotNull(Read(a, "elm"));
            Assert.IsNull(Read(View(Items()), "elm"));
            Assert.IsNull(Read(null, "elm"));
        }

        static string Digest(TextAsset asset)
        {
            using var sha = SHA256.Create();
            return BitConverter.ToString(sha.ComputeHash(asset.bytes)).Replace("-", "").ToLowerInvariant();
        }

        [Test] public void TheDyeRegionsMatchTheExactFiveChampionBanks()
        {
            int total = 0;
            for (int role = 0; role < 5; role++)
            {
                var model = Model(role);
                var bank = Resources.Load<TextAsset>("Sculpture/" + Field<string>(model, "name"));
                var pattern = Resources.Load<TextAsset>("Wardrobe/Masks/" + Field<string>(model, "name"));
                Assert.AreEqual(Field<string>(model, "runtimeSha256"), Digest(bank));
                Assert.AreEqual(Field<string>(model, "maskSha256"), Digest(pattern));
                byte[] bits = pattern.bytes;
                int offset = 0;
                foreach (var p in Field<Array>(model, "sections"))
                {
                    Assert.AreEqual(offset, Field<int>(p, "offset"));
                    offset += Field<int>(p, "vertices");
                }
                Assert.AreEqual(offset, bits.Length);
                for (int flag = 1; flag <= 8; flag *= 2)
                    Assert.IsTrue(bits.Any(b => (b & flag) != 0), Field<string>(model, "name") + " " + flag);
                total += bits.Length;
            }
            Assert.AreEqual(225755, total);
        }

        static void Show(object figure, float now, WeaponId? tool = null, bool still = false,
            bool dead = false, float reveal = 1)
        {
            Call(figure, "Present", now, .09f, tool, dead, false, still, 19, 1f, reveal, Color.white, 0f, -1f, null);
        }

        static Vector4 Vector(object a, string id)
        {
            var body = Root(a).GetComponentsInChildren<SkinnedMeshRenderer>(true).First(x => x.name == "Body");
            var brush = new MaterialPropertyBlock();
            body.GetPropertyBlock(brush);
            return brush.GetVector(id);
        }

        [Test] public void GildingFollowsTheMatchingHouseAndFittingOnly()
        {
            var look = Fit(Items("gilded-plague", "gilded-wand", "skin-coral", "outline-cyan"));
            _models = (IDisposable)Build("SculptureCache", _root.transform);
            for (int i = 0; i < 5; i++)
            {
                var a = Call(_models, "Take", _root.transform, Field<string>(Model(i), "name"), true);
                Call(a, "Dress", look);
                for (int n = 0; n <= 5; n++)
                {
                    Show(a, n * .05f, (WeaponId)n);
                    var v = Vector(a, "_DyeBlend");
                    Assert.Greater(v.x, 0);
                    Assert.Greater(Vector(a, "_Line").w, 0);
                    Assert.AreEqual(i == 2, v.z > 0);
                    Assert.AreEqual(n == 2, v.w > 0);
                }
                Call(_models, "Rest", a);
            }
        }

        [Test] public void TheLocalIdentityAloneCanWearTheProfileInTheActorPresenter()
        {
            var prior = SpriteActorPresenter.FadeClock;
            bool map = WorldLabelVisibility.Hidden;
            WorldLabelVisibility.Hidden = false;
            float time = 30;
            var actors = new SpriteActorPresenter(_root.transform, Resources.Load<ShowcaseCatalog>("Showcase/Catalog"));
            try
            {
                SpriteActorPresenter.FadeClock = () => time;
                actors.EnableSculpture();
                var look = typeof(SpriteActorPresenter).GetProperty("OwnerLook", All);
                look.SetValue(actors, Fit(Items("outline-neon","skin-bone","gilded-axe","title-victor")));
                void Draw()
                {
                    actors.Begin();
                    for (uint i = 1; i <= 2; i++)
                        actors.Present(i, 1200 + i * 128, 1600, .9f, 60, FactionId.Frost, ActorStatus.Alive,
                            WeaponId.Axe, ActorKind.Player, null, 0, 0, i == 1);
                    actors.End();
                }
                Draw(); time += .45f; Draw();
                var active = Field<System.Collections.IDictionary>(actors, "_active");
                object a = Field<object>(active[1u], "Figure"), b = Field<object>(active[2u], "Figure");
                Assert.That(Vector(a,"_DyeBlend").w, Is.GreaterThan(.5f));
                Assert.AreEqual(Vector4.zero, Vector(b,"_DyeBlend"));
                Assert.AreEqual(Vector4.zero, Vector(b,"_Line"));
                var tag = Root(a).Find("Equipped title");
                Assert.NotNull(tag);
                Assert.IsTrue(tag.gameObject.activeSelf);
                Assert.AreEqual("Victor", tag.GetComponent<TMPro.TMP_Text>().text);
                Assert.IsNull(Root(b).Find("Equipped title"));
                WorldLabelVisibility.Hidden = true;
                time += .05f; Draw();
                Assert.IsFalse(tag.gameObject.activeSelf);
                WorldLabelVisibility.Hidden = false;
                time += .05f; Draw(); time += .35f; Draw();
                Assert.IsTrue(tag.gameObject.activeSelf);
                Call(actors, "SculptureCue", 1u, InkMove.Axe, .91f, .26f, false);
                time += .04f; Draw();
                Assert.IsFalse(tag.gameObject.activeSelf);
                look.SetValue(actors, null);
                Assert.AreEqual("", tag.GetComponent<TMPro.TMP_Text>().text);
                Assert.AreEqual(Vector4.zero, Vector(a,"_Line"));
                Assert.AreEqual(Vector4.zero, Vector(a,"_DyeBlend"));
            }
            finally
            {
                WorldLabelVisibility.Hidden = map;
                actors.DisposeSculpture();
                SpriteActorPresenter.FadeClock = prior;
            }
        }

        [Test] public void SameMeshSeparateMaterialsAndPoolReset()
        {
            _models = (IDisposable)Build("SculptureCache", _root.transform);
            var a = Call(_models, "Take", _root.transform, "Torven", true);
            var b = Call(_models, "Take", _root.transform, "Torven", true);
            Call(a, "Dress", Fit(Items("skin-teal", "gilded-frost", "outline-neon", "trail-comet")));
            Show(a, 0);
            Show(b, 0);
            Assert.AreNotEqual(Vector4.zero, Vector(a, "_DyeBlend"));
            Assert.AreEqual(Vector4.zero, Vector(b, "_DyeBlend"));
            Call(_models, "Rest", a);
            var c = Call(_models, "Take", _root.transform, "Torven", true);
            Assert.AreSame(a, c);
            Assert.AreEqual(Vector4.zero, Vector(c, "_DyeBlend"));
            Assert.AreEqual(Vector4.zero, Vector(c, "_Line"));
            Show(c, .05f);
            Assert.IsFalse(Visible(Thread(c)));
        }

        [TestCase("ember"), TestCase("mist"), TestCase("sparks"), TestCase("toxic")]
        [TestCase("frost"), TestCase("void"), TestCase("comet")]
        public void TrailTurnsWithFootprintsAndNeverBridgesACut(string name)
        {
            _models = (IDisposable)Build("SculptureCache", _root.transform);
            var a = Call(_models, "Take", _root.transform, "Solvi", true);
            var look = Fit(Items("trail-" + name));
            Call(a, "Dress", look);
            var thread = Thread(a);
            Assert.NotNull(thread);
            Show(a, 0);
            for (int k = 1; k <= 10; k++)
            {
                Root(a).position += k <= 6 ? Vector3.right * .2f : Vector3.up * .156f;
                Show(a, k * .05f);
            }
            var mesh = thread.GetComponent<MeshFilter>().sharedMesh;
            Assert.IsTrue(Visible(thread));
            Assert.Less(mesh.bounds.min.y, -.37f);
            Assert.Less(mesh.bounds.min.x, -.39f);
            Assert.AreEqual(17, thread.GetComponent<MeshRenderer>().sortingOrder);
            Root(a).position += Vector3.right * 1.6f;
            Show(a, .55f);
            Assert.IsFalse(Visible(thread));
            Root(a).position += Vector3.right * .21f;
            Show(a, .6f);
            Assert.IsTrue(Visible(thread));
            for (int i = 1; i <= 6; i++) Show(a, .6f + i * .05f);
            Assert.IsFalse(Visible(thread));
            Root(a).position += Vector3.right * .3f;
            Show(a, .95f, still:true);
            Assert.IsFalse(Visible(thread));
            Show(a, 1f);
            Root(a).position += Vector3.right * .27f;
            Show(a, 1.05f);
            Assert.IsTrue(Visible(thread));
            Show(a, 1.1f, dead:true);
            Assert.IsFalse(Visible(thread));
            Show(a, 1.15f);
            Root(a).position += Vector3.right * .24f;
            Show(a, 1.2f);
            Assert.IsTrue(Visible(thread));
            Show(a, 1.25f, reveal:0);
            Assert.IsFalse(Visible(thread));
            Assert.AreEqual(Vector4.zero, Vector(a, "_Line"));
        }
    }
}
