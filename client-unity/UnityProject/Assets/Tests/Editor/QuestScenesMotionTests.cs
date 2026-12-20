using System;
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
    /// <summary>Exercise the actual rendered parts, including fog, recycling and owner changes.</summary>
    public sealed class QuestScenesMotionTests
    {
        static readonly string[] Board =
        {
            "the_warden", "hold_the_fort", "bounty_hunter", "smugglers_run", "two_banners",
            "ember_walk", "the_burning_crown", "let_him_cook", "elite_slayer", "tuber_eats",
            "barrow_run", "the_bargain", "a_cruel_joke", "a_bone_to_pick", "feed_or_hunt",
            "rime_hunt", "watchtowers", "whispers_in_the_brush", "even_skeletons_get_cold", "lost_brother",
            "pilgrims_path", "gatecrasher", "letters", "stay_a_while", "trade_up"
        };
        const BindingFlags Instance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        static readonly Type Type = typeof(ArenaView).Assembly.GetType("Roguehalla.Client.FieldObjects", true);
        GameObject _host;
        IDisposable _objects;

        [SetUp]
        public void SetUp()
        {
            _host = new GameObject("Field test");
            _objects = (IDisposable)Activator.CreateInstance(Type, new object[] { _host.transform });
        }

        [TearDown]
        public void TearDown()
        {
            _objects?.Dispose();
            Object.DestroyImmediate(_host);
        }

        [Test]
        public void EnlargedMinimapLeavesBothQuestSlotsVisibleAndRestoresTheRowOnResize()
        {
            var previous = UnityEngine.EventSystems.EventSystem.current;
            var events = new GameObject("Slot events", typeof(UiInputRoutingEventSystem));
            try
            {
                UnityEngine.EventSystems.EventSystem.current = events.GetComponent<UiInputRoutingEventSystem>();
                var client = _host.AddComponent<MatchClient>();
                client.enabled = false;
                var hud = _host.AddComponent<MatchHud>();
                hud.Initialize(client);
                object Field(string name) => typeof(MatchHud).GetField(name, Instance).GetValue(hud);
                var prefs = (UiDisplayPreferences)Field("_uiPrefs");
                var row = (RectTransform)Field("_weaponBar");
                var panel = (RectTransform)Field("_championHud");
                var prompt = (RectTransform)Field("_questRewardHud");
                var hint = typeof(MatchHud).GetField("FirstRunHint", BindingFlags.Static | BindingFlags.NonPublic);
                var feedback = typeof(MatchHud).GetField("_feedback", Instance);
                var lane = ((ToastLane)Field("_feedbackLane")).Root;
                void Fit() => typeof(MatchHud).GetMethod("ClearQuestMap", Instance).Invoke(hud, null);
                feedback.SetValue(hud, hint.GetRawConstantValue());
                // Set the review instance only. No writes to the player's preferences.
                foreach (float size in new[] { 2f, 1.5f, 1.25f, 1f, .75f })
                {
                    typeof(UiDisplayPreferences).GetProperty("MinimapScale").SetValue(prefs, size);
                    var viewport = HudLayout.Viewport(640, 400);
                    typeof(MatchHud).GetMethod("ApplyLegacyViewport", Instance).Invoke(hud, new object[] { viewport });
                    typeof(MatchHud).GetMethod("UpdatePromptLane", Instance).Invoke(hud, null);
                    float mid = viewport.UiWidth / 2f + row.anchoredPosition.x;
                    float half = row.rect.width * row.localScale.x / 2f;
                    float right = viewport.UiWidth - HudLayout.MinimapGutter - hud.TacticalMap.MinimapRoot.rect.width;
                    Assert.Less(mid + half, right, "Q is clear at " + size);
                    Assert.Greater(mid - half, panel.anchoredPosition.x + panel.rect.width * panel.localScale.x);
                    Assert.AreEqual(row.anchoredPosition.x, prompt.anchoredPosition.x, .01f);
                    Fit();
                    var launcher = ((UnityEngine.UI.Button)Field("_questActionLauncher")).GetComponent<RectTransform>();
                    float bottom = Roguehalla.Net.Ui.HudRegions.FeedbackBottom + lane.anchoredPosition.y;
                    float top = prompt.anchoredPosition.y + launcher.rect.height * prompt.localScale.y;
                    Assert.Greater(bottom, top, "Hint covers the action at " + size);
                    Assert.Less(lane.anchoredPosition.y, 0f, "Hint covers the quest stand at " + size);
                }
                feedback.SetValue(hud, "");
                Fit();
                Assert.AreEqual(0f, lane.anchoredPosition.y);
                Assert.AreEqual(0f, row.anchoredPosition.x);
                Assert.AreEqual(Vector3.one, panel.localScale);
            }
            finally
            {
                Object.DestroyImmediate(events);
                if (previous != null) UnityEngine.EventSystems.EventSystem.current = previous;
            }
        }

        static QuestView View(string id, bool point = true, bool accepted = true, uint progress = 0,
            string text = null, bool ready = false)
        {
            var handle = new QuestHandle(1);
            var wire = new QuestsState { Available = true, View = new WireQuestView
            {
                Rows = id == null ? Array.Empty<WireQuestRow>() : new[] { new WireQuestRow
                {
                    Handle = handle, Def = id, Name = id, State = QuestRowState.Open,
                    OwnerAccepted = accepted, OwnerProgress = progress, Objective = text ?? "", OwnerReady = ready
                } },
                Objectives = !point || id == null ? Array.Empty<WireQuestObjective>() :
                    new[] { new WireQuestObjective { Quest = handle, X = 32, Y = 64 } }
            }};
            return (QuestView)Activator.CreateInstance(typeof(QuestView), Instance, null, new object[] { wire }, null);
        }

        void Call(string name, params object[] args) => Type.GetMethod(name, Instance).Invoke(_objects, args);

        MeshFilter[] Frame(QuestView view, float at, bool calm = false, bool visible = true, bool outside = false)
        {
            Func<float, float, bool> sight = (x, y) => visible && x == 32 && y == 64;
            Call("Begin", calm, at, 0d, outside, Vector2.one * 3000, Vector2.one, sight);
            Call("QuestSites", view);
            Call("End");
            return _host.GetComponentsInChildren<MeshFilter>().Where(m => m.GetComponent<MeshRenderer>().enabled).ToArray();
        }

        [Test]
        public void BrushSymbolsRepresentEveryPublicPatchEvenWhenIdsAreSparse()
        {
            var method = typeof(TacticalMapMarks).GetMethod("BrushAreas", BindingFlags.Static | BindingFlags.NonPublic);
            Vector2[] From(byte[] tiles, int width) => (Vector2[])method.Invoke(null, new object[] { tiles, width });
            CollectionAssert.AreEqual(new[] { new Vector2(32, 16), new Vector2(80, 48) },
                From(new byte[] { 2, 2, 0, 0, 0, 255 }, 3));
            Assert.IsEmpty(From(null, 3));
            Assert.IsEmpty(From(new byte[] { 0 }, 1));
        }

        [Test]
        public void NamedArcherSharesTheExistingBowRigAndLosesItsCostumeOnReuse()
        {
            var type = typeof(ArenaView).Assembly.GetType("Roguehalla.Client.SculptureCache", true);
            using var cache = (IDisposable)Activator.CreateInstance(type, new object[] { _host.transform });
            object Take() => type.GetMethod("Take", Instance).Invoke(cache, new object[] { _host.transform, "RatOgre", false });
            var actor = Take();
            var dress = actor.GetType().GetMethod("DressArcher", Instance);
            Assert.NotNull(dress, "The named skeleton archer has only the normal elite model");
            var rig = (FieldRig)actor.GetType().GetField("_field", Instance).GetValue(actor);
            var skin = _host.GetComponentInChildren<SkinnedMeshRenderer>();
            var material = skin.sharedMaterial;
            var joints = skin.bones;
            void Choose(bool named, bool falling = false) => dress.Invoke(actor, new object[] { _objects, named, falling });
            Choose(true);
            var costume = skin.sharedMesh;
            Assert.AreEqual("The Barrow Archer", costume.name);
            Assert.Less(costume.vertexCount, rig.mesh.vertexCount);
            Assert.AreSame(material, skin.sharedMaterial);
            CollectionAssert.AreEqual(joints, skin.bones);
            var baked = new Mesh();
            try
            {
                foreach (var pose in new[] { "Idle", "Move", "AttackFirst", "Hit", "Defeat" })
                {
                    rig.Sample(rig.Find(pose), .12f, joints);
                    skin.BakeMesh(baked);
                    Assert.AreEqual(costume.vertexCount, baked.vertexCount, pose);
                    Assert.That(baked.bounds.size.magnitude, Is.InRange(.5f, 5.2f), pose);
                }
            }
            finally { Object.DestroyImmediate(baked); }
            Choose(false, true);
            Assert.AreSame(costume, skin.sharedMesh, "Finish the confirmed death pose");
            Choose(false);
            Assert.AreSame(rig.mesh, skin.sharedMesh);
            Choose(false, true);
            Assert.AreSame(rig.mesh, skin.sharedMesh, "An ordinary corpse cannot gain the quest costume");
            Choose(true);
            Assert.AreSame(costume, skin.sharedMesh);
            type.GetMethod("Rest", Instance).Invoke(cache, new[] { actor });
            Assert.AreSame(actor, Take());
            Assert.AreSame(rig.mesh, skin.sharedMesh, "The next occupant must be a regular regional elite");
            type.GetMethod("Rest", Instance).Invoke(cache, new[] { actor });
            _objects.Dispose();
            _objects = null;
            Assert.IsTrue(costume == null, "Release the skin with the arena");
        }

        [TestCase("a_bone_to_pick", MobTypeId.RatOgre, "Kill the Barrow Archer", "The Barrow Archer")]
        [TestCase("the_warden", MobTypeId.Gaoler, "Shoot Warden across fence", "The Warden")]
        [TestCase("feed_or_hunt", MobTypeId.Bloatfly, "Feed the Warren Forager", "Warren Forager")]
        public void QuestNamesRequireOneVisibleActorAtTheCurrentContact(string id, MobTypeId type, string step, string name)
        {
            var method = typeof(SpriteActorPresenter).GetMethod("QuestTargetLabel", BindingFlags.Static | BindingFlags.NonPublic);
            var a = new InterpActor { Id = 2, X = 32.07f, Y = 64, MobType = type,
                Kind = ActorKind.RegionalMob, Status = ActorStatus.Alive };
            var present = new List<InterpActor> { a };
            string Label(QuestView v) => (string)method.Invoke(null, new object[] { a, present, v });
            var current = View(id, text: step);
            Assert.AreEqual(name, Label(current));
            Assert.IsNull(Label(View(id, text: step, point: false)));
            Assert.IsNull(Label(View(id, text: step, accepted: false)));
            Assert.IsNull(Label(View(id, text: step, ready: true)));
            var other = a;
            other.Id = 3;
            present.Add(other);
            Assert.IsNull(Label(current), "ambiguous location");
            present.Clear();
            a.X += 2;
            present.Add(a);
            Assert.IsNull(Label(current), "a prior name must not follow a moving actor");
        }

        [Test]
        public void CombatSignsLeaveSpaceForTheOwnerOnEitherSide()
        {
            var site = ArenaView.WorldPoint(32, 64);
            var view = View("a_bone_to_pick");
            foreach (int side in new[] { -1, 1 })
            {
                Call("QuestOwner", 1u, site + Vector3.right * (1.6f * side));
                var stand = Frame(view, 1.2f).Single(f => f.sharedMesh.name == "Quest stand a_bone_to_pick");
                Assert.Less((stand.transform.position.x - site.x) * side, -1f);
            }
        }

        [TestCase("hold_the_fort")]
        [TestCase("ember_walk")]
        public void SignCaptionFollowsTheStandAtTheCentreAndClearsWithSight(string id)
        {
            var site = ArenaView.WorldPoint(32, 64);
            var view = View(id);
            Call("QuestOwner", 1u, site);
            var stand = Frame(view, 1f).Single(f => f.sharedMesh.name == "Quest stand " + id);
            object[] args = { new QuestHandle(1), 32f, 64f, Vector3.zero };
            var lookup = Type.GetMethod("TrySign", Instance);
            Assert.AreEqual(true, lookup.Invoke(_objects, args));
            Assert.That((Vector3)args[3], Is.EqualTo(stand.transform.position));
            Assert.Less(stand.transform.position.y, site.y - 1.7f);
            Frame(view, 1.1f, visible: false);
            Assert.AreEqual(false, lookup.Invoke(_objects, args));
        }

        [Test]
        public void CentredStandLiftsToKeepItsCaptionClearOnShortScreensAndReturnsOnResize()
        {
            var site = ArenaView.WorldPoint(32, 64);
            var view = View("ember_walk");
            Call("QuestOwner", 1u, site);
            float StandAt(int height)
            {
                Call("FitQuestViewport", height);
                var stand = Frame(view, 1f).Single(f => f.sharedMesh.name == "Quest stand ember_walk");
                return stand.transform.position.y - site.y;
            }
            float normal = StandAt(900);
            float shortScreen = StandAt(400);
            Assert.Greater(shortScreen - normal, .28f);
            Assert.Less(shortScreen, -1.45f);
            Assert.AreEqual(normal, StandAt(900), .01f);
        }

        [Test]
        public void OnlyVisibleLivingGuardsDisplaceAQuestSign()
        {
            var contacts = new List<InterpActor>();
            Type.GetField("QuestContacts", Instance).SetValue(_objects, contacts);
            var contact = new InterpActor { Kind = ActorKind.RegionalMob, Status = ActorStatus.Alive, X = 32, Y = 64 };
            contacts.Add(contact);
            var site = ArenaView.WorldPoint(32, 64);
            var clearance = Type.GetMethod("ClearNeighbour", Instance);
            float Room() => (float)clearance.Invoke(_objects, new object[] { site });
            Frame(View("elite_slayer"), .1f, visible: false);
            Assert.AreEqual(0, Room());
            Frame(View("elite_slayer"), .2f);
            Assert.Greater(Room(), 1f);
            contact.Status = ActorStatus.Dead;
            contacts[0] = contact;
            Assert.AreEqual(0, Room());
        }

        [Test]
        public void EachQuestHasArticulatedVolumeAndRespectsSightPoseAndLifetime()
        {
            var meshes = new HashSet<Mesh>();
            foreach (string id in Board)
            {
                var active = View(id);
                var parts = Frame(active, .13f);
                MeshFilter Find(string kind) => parts.Single(f => f.sharedMesh.name == "Quest " + kind + " " + id);
                var support = Find("stand");
                var moving = Find("token");
                foreach (var filter in new[] { support, moving })
                {
                    var mesh = filter.sharedMesh;
                    Assert.IsTrue(meshes.Add(mesh), id);
                    Assert.That(mesh.bounds.size.x * mesh.bounds.size.y * mesh.bounds.size.z, Is.GreaterThan(.001f), id);
                    Assert.IsFalse(mesh.isReadable, id);
                }
                var anchor = support.transform.localToWorldMatrix;
                var first = moving.transform.localToWorldMatrix;
                Frame(active, .61f);
                Assert.AreEqual(anchor, support.transform.localToWorldMatrix, id);
                Assert.AreNotEqual(first, moving.transform.localToWorldMatrix, id);
                Frame(active, .8f, calm: true);
                var fixedPose = moving.transform.localToWorldMatrix;
                Frame(active, 1.51f, calm: true);
                Assert.AreEqual(fixedPose, moving.transform.localToWorldMatrix, id);
                Assert.IsEmpty(Frame(active, 1.55f, visible: false), id);
                Assert.IsEmpty(Frame(active, 1.57f, outside: true), id);
                Assert.IsEmpty(Frame(View(id, accepted: false), 1.58f), id);
                Assert.AreSame(moving, Frame(active, 2f).Single(f => f == moving), id);
                Assert.IsEmpty(Frame(View(null), 2.1f), id);
            }
            Assert.AreEqual(50, meshes.Count);
            Assert.LessOrEqual(_host.GetComponentsInChildren<MeshRenderer>(true).Length, 3);
            _objects.Dispose();
            _objects = null;
            Assert.IsTrue(meshes.All(mesh => !mesh));
            Assert.AreEqual(0, _host.transform.childCount);
        }

        [Test]
        public void UnmarkedProgressHasAShortOwnerCueAndDoesNotReplayAcrossEpochs()
        {
            Call("QuestOwner", 1u, Vector3.zero);
            var active = View("gatecrasher", point: false);
            Assert.IsEmpty(Frame(View("gatecrasher", point: false, accepted: false), 1f));
            Frame(active, 2f);
            Assert.AreEqual(2, Frame(active, 2.28f).Length);
            Assert.IsEmpty(Frame(active, 3f));
            var firstHit = View("gatecrasher", point: false, progress: 1);
            Frame(firstHit, 4f);
            Assert.AreEqual(2, Frame(firstHit, 4.24f).Length);
            Call("QuestOwner", 2u, Vector3.zero);
            Assert.IsEmpty(Frame(firstHit, 4.28f));
            Assert.IsEmpty(Frame(View("unknown_quest"), 4.35f));
        }

        [Test]
        public void OnlyAConfirmedOwnerAwardProducesAReceiptAndLostBrotherShowsBothSeals()
        {
            var empty = View(null);
            Call("QuestOwner", 1u, Vector3.zero);
            Frame(View("letters"), 1f);
            Assert.IsEmpty(Frame(empty, 1.1f));
            Call("AwardNotice", "Reward received: Hook (pending)", 1.1f);
            Assert.IsEmpty(Frame(empty, 1.24f));
            Call("AwardNotice", "Reward received: Hook", 2f);
            Assert.AreEqual(1, Frame(empty, 2.28f).Length);
            Assert.IsEmpty(Frame(empty, 3f));
            Call("AwardNotice", "Reward received: BlindRage and StillMind", 4f);
            var pair = Frame(empty, 4.22f, calm: true);
            CollectionAssert.AreEquivalent(new[] { "Seal21", "Seal22" }, pair.Select(f => f.sharedMesh.name));
            Assert.AreNotEqual(pair[0].transform.position, pair[1].transform.position);
            Call("QuestOwner", 1u, null);
            Assert.IsEmpty(Frame(empty, 4.32f));
        }
    }
}
