using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net;
using UnityEngine;
using UnityEngine.UI;
using Roguehalla.Client;
using System.Threading;
using System.Threading.Tasks;

public sealed class SculptedTailorTests
{
    const BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
    static Type TypeOf(string name) => typeof(Roguehalla.Client.HubArtworkAssets).Assembly
        .GetType("Roguehalla.Client." + name, true);
    static object Call(object target, string name, params object[] args) =>
        (target as Type ?? target.GetType()).GetMethod(name, All).Invoke(target is Type ? null : target, args);
    static T Field<T>(object target, string name) => (T)target.GetType().GetField(name, All).GetValue(target);
    static void Set(object target, string name, object value) => target.GetType().GetField(name, All).SetValue(target, value);

    [Serializable] sealed class Catalog { public Item[] items = null; }
    [Serializable] sealed class Item
    {
        public string id = null, slot = null;
        public float blend = 0;
    }
    static Item[] Items() => JsonUtility.FromJson<Catalog>(
        Resources.Load<TextAsset>("Wardrobe/Fits").text).items;
    static object Look(params Item[] items)
    {
        var ids = items.Where(x => x != null).Select(x => x.id).ToArray();
        var equipped = items.Where(x => x != null).ToDictionary(x => x.slot, x => x.id);
        return Call(TypeOf("WardrobeLook"), "Fit", new AccountFullCosmetics(ids, equipped));
    }

    [Test] public void EveryOwnedHouseAndToolUsesOnlyItsMatchingMaskStrength()
    {
        var items = Items().Where(x => x.slot.StartsWith("gold-", StringComparison.Ordinal)).ToDictionary(x => x.slot);
        string[] houses = { "gold-fire", "gold-sentenced", "gold-plague", "gold-frost", "gold-holy" };
        string[] tools = { "gold-sword", "gold-bow", "gold-wand", "gold-shield", "gold-axe" };
        var choicesH = new Item[] { null }.Concat(houses.Select(s => items[s]));
        var choicesT = new Item[] { null }.Concat(tools.Select(s => items[s]));
        var block = new MaterialPropertyBlock();
        int cases = 0;
        foreach (var h in choicesH)
        foreach (var t in choicesT)
        {
            object look = Look(h, t);
            for (int role = 0; role < 5; role++)
            for (int tool = 0; tool < 6; tool++)
            {
                Call(TypeOf("WardrobeLook"), "Paint", block, look, role, (WeaponId)tool);
                var blend = block.GetVector("_DyeBlend");
                Assert.That(blend.z, Is.EqualTo(h != null && h.slot == houses[role] ? h.blend : 0f).Within(.00001f));
                Assert.That(blend.w, Is.EqualTo(t != null && tool < 5 && t.slot == tools[tool] ? t.blend : 0f).Within(.00001f));
                cases++;
            }
        }
        Assert.AreEqual(1080, cases);
        Call(TypeOf("WardrobeLook"), "Paint", block, null, 0, (WeaponId?)null);
        Assert.AreEqual(Vector4.zero, block.GetVector("_DyeBlend"));
        Assert.AreEqual(Vector4.zero, block.GetVector("_GoldLow"));
    }

    [Test] public void PreviewUsesTheSameActorAndReleasesItsStageOnClose()
    {
        var root = new GameObject("Fitting test", typeof(RectTransform), typeof(Canvas));
        object view = null;
        try
        {
            var type = TypeOf("WardrobeFittingView");
            view = Activator.CreateInstance(type, All, null, new object[] { (RectTransform)root.transform }, null);
            var items = Items().Where(x => x.slot.StartsWith("gold-", StringComparison.Ordinal)).ToDictionary(x => x.slot);
            object look = Look(items["gold-plague"], items["gold-wand"]);
            Call(view, "Open", look);
            Set(view, "_house", 2);
            Set(view, "_tool", 2);
            Call(view, "Draw");
            var actor = Field<object>(view, "_actor");
            Assert.NotNull(actor);
            var block = Field<MaterialPropertyBlock>(actor, "_paint");
            Assert.That(block.GetVector("_DyeBlend").z, Is.GreaterThan(0));
            Assert.That(block.GetVector("_DyeBlend").w, Is.GreaterThan(0));
            Set(view, "_house", 0);
            Call(view, "Draw");
            Assert.AreEqual(Vector4.zero, block.GetVector("_DyeBlend"), "Returned figure must lose its old look.");
            Set(view, "_house", 2);
            Call(view, "Draw");
            Assert.AreSame(actor, Field<object>(view, "_actor"));
            Assert.That(block.GetVector("_DyeBlend").z, Is.GreaterThan(0));
            Set(view, "_tool", 0);
            Call(view, "Draw");
            Assert.AreEqual(0, block.GetVector("_DyeBlend").w);
            Call(view, "Close");
            Assert.IsNull(Field<object>(view, "_actor"));
            Assert.IsNull(Field<object>(view, "_look"));
            Assert.IsNull(Field<object>(view, "_target"));
            Call(view, "Open", Look(items["gold-fire"]));
            Set(view, "_house", 2);
            Call(view, "Draw");
            block = Field<MaterialPropertyBlock>(Field<object>(view, "_actor"), "_paint");
            Assert.AreEqual(0, block.GetVector("_DyeBlend").z);
            Assert.AreEqual(0, block.GetVector("_DyeBlend").w);
        }
        finally
        {
            if (view != null) Call(view, "Dispose");
            UnityEngine.Object.DestroyImmediate(root);
        }
    }

    sealed class Owner : IAccountTransport, IAccountApiTransport, IAccountCredentialStore
    {
        public int Profiles, Changes;
        public string Read(string scope, string name) => null;
        public bool WriteConfirmed(string scope, string name, string token) => false;
        public Task<AccountHttpResponse> GetProfileAsync(string url, string token, string code, CancellationToken stop)
        {
            Profiles++;
            var outfit = new Dictionary<string, string> { ["skin"] = "skin-teal", ["outline"] = "outline-white" };
            foreach (var key in "fire sentenced plague frost holy sword bow wand shield axe".Split(' '))
                outfit["gold-" + key] = "gilded-" + key;
            var inventory = new AccountFullCosmetics(outfit.Values.Concat(new[] { "skin-crimson", "skin-slate" }), outfit);
            var full = new AccountFullProfile("ink", 600, 800, new Dictionary<string, long>(), new AccountFullStats(0,0,0,0,0),
                inventory, new Dictionary<string, long>(),
                new AccountFullProgress(0, 0, 0, new Dictionary<string, long>(), new Dictionary<string, long>()));
            return Task.FromResult(new AccountHttpResponse(200, new AccountReply
            {
                profile = new AccountProfile { name = "ink", gv = 600, gvLifetime = 800,
                    stats = new AccountStats { runs = 0, wins = 0, draws = 0, deaths = 0, kills = 0 } },
                token = new string('a', 64), created = true, FullProfile = full
            }));
        }
        public Task<AccountApiResponse> SendAsync(AccountApiRequest request, CancellationToken stop)
        {
            Changes++;
            throw new InvalidOperationException("A fitting must never send a request.");
        }
    }

    [Test] public async Task FitIsLocalAndClosesOnProfileChangeWithoutSendingAnyCommands()
    {
        var use = typeof(Bootstrap).GetProperty("UseSculpture", BindingFlags.NonPublic | BindingFlags.Static);
        var previous = use.GetValue(null);
        var root = new GameObject("Test closet", typeof(RectTransform), typeof(Canvas));
        var hostObject = new GameObject("Test wearer");
        try
        {
            use.SetValue(null, true);
            var transport = new Owner();
            var host = hostObject.AddComponent<AccountCoordinator>();
            host.Initialize(AccountEndpoint.FromPage("https://local-test.invalid/"), transport, transport);
            Assert.True(await host.Flow.OpenProfileAsync("ink"));
            var view = root.AddComponent<HubCosmeticsView>();
            view.Initialize(root.transform, host);
            view.Show(HubCosmeticsTab.Wardrobe);
            var entry = view.Root.Find("FittingPreview").GetComponent<Button>();
            var filter = view.Root.Find("WardrobeSlotFilter").GetComponent<Button>();
            var panel = view.Root.Find("Equipped fitting");
            var scroll = view.Root.Find("CosmeticsScroll");
            var initial = host.Snapshot;
            Assert.IsTrue(entry.interactable);
            entry.onClick.Invoke();
            Assert.IsTrue(panel.gameObject.activeSelf);
            Assert.IsFalse(scroll.gameObject.activeSelf || filter.interactable);
            var fitting = Field<object>(view, "_fitting");
            Camera lens = Field<Camera>(fitting, "_camera");
            Assert.IsNotNull(lens);
            Assert.IsFalse(lens.enabled || lens.gameObject.activeInHierarchy);
            Assert.IsFalse(panel.GetComponentInChildren<RawImage>(true).raycastTarget);
            foreach (string key in new[] { "Fitting house", "Fitting tool", "Fitting turn" })
            {
                panel.Find(key).GetComponent<Button>().onClick.Invoke();
                Assert.AreSame(initial, host.Snapshot);
                Assert.AreSame(lens, Field<Camera>(fitting, "_camera"));
            }
            Assert.AreEqual(1, Field<int>(fitting, "_turn"));
            Assert.AreEqual(1, Field<int>(fitting, "_tool"));
            Assert.AreEqual(1, Field<int>(fitting, "_house"));
            Assert.IsTrue(view.HandleEscape());
            Assert.IsTrue(view.IsVisible && scroll.gameObject.activeSelf && filter.interactable);
            Assert.IsNull(Field<object>(fitting, "_target"));
            Assert.IsNull(Field<object>(fitting, "_pose"));
            Assert.IsNull(Field<object>(fitting, "_stage"));
            entry.onClick.Invoke();
            view.Show(HubCosmeticsTab.Titles);
            Assert.IsFalse(entry.gameObject.activeSelf || panel.gameObject.activeSelf);
            view.Show(HubCosmeticsTab.Wardrobe);
            entry.onClick.Invoke();
            host.Flow.SelectName("visitor");
            Assert.IsFalse(entry.interactable || panel.gameObject.activeSelf);
            Assert.IsNull(Field<object>(fitting, "_look"));
            Assert.IsNull(Field<object>(fitting, "_actor"));
            Assert.IsNull(Field<object>(fitting, "_target"));
            Assert.AreEqual(0, transport.Changes);
            Assert.AreEqual(1, transport.Profiles);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
            UnityEngine.Object.DestroyImmediate(hostObject);
            use.SetValue(null, previous);
        }
    }

    [Test]
    public void ComparisonLayoutKeepsItsSlotHelpAndNoPreviewButton()
    {
        var use = typeof(Bootstrap).GetProperty("UseSculpture", BindingFlags.NonPublic | BindingFlags.Static);
        var previous = use.GetValue(null);
        var root = new GameObject("Reference closet", typeof(RectTransform), typeof(Canvas));
        try
        {
            use.SetValue(null, false);
            var view = root.AddComponent<HubCosmeticsView>();
            view.Initialize(root.transform, null);
            view.Show(HubCosmeticsTab.Wardrobe);
            Assert.IsTrue(view.Root.Find("WardrobeSlotFilterHelp").gameObject.activeSelf);
            Assert.IsNull(view.Root.Find("FittingPreview"));
            Assert.IsNull(view.Root.Find("Equipped fitting"));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
            use.SetValue(null, previous);
        }
    }
}
