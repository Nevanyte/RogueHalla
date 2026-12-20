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
    /// <summary>Inspect the marks that back the offer, the articulated site geometry and the timed receipt.</summary>
    public sealed class QuestEnamelTests
    {
        static readonly string[] Board =
        {
            "the_warden", "hold_the_fort", "bounty_hunter", "smugglers_run", "two_banners",
            "ember_walk", "the_burning_crown", "let_him_cook", "elite_slayer", "tuber_eats",
            "barrow_run", "the_bargain", "a_cruel_joke", "a_bone_to_pick", "feed_or_hunt",
            "rime_hunt", "watchtowers", "whispers_in_the_brush", "even_skeletons_get_cold", "lost_brother",
            "pilgrims_path", "gatecrasher", "letters", "stay_a_while", "trade_up"
        };

        const BindingFlags Member = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        const BindingFlags Static = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        static Type Client(string name) => typeof(ArenaView).Assembly.GetType("Roguehalla.Client." + name);

        [Test]
        public void BoardMarksUseSeparateCropsFromOneCompactSheet()
        {
            var art = Client("QuestEnamel");
            Assert.NotNull(art, "The journal still uses the generic paper symbols.");
            var method = art.GetMethod("Illustration", Static);
            Assert.NotNull(method);
            Sprite Mark(string id) => (Sprite)method.Invoke(null, new object[] { id });
            var source = Resources.Load<Texture2D>("QuestArt/Illustrations");
            Assert.IsNotNull(source);
            Assert.That(source.width * source.height, Is.LessThanOrEqualTo(1024 * 512));
            var crops = new HashSet<Rect>();
            foreach (string id in Board)
            {
                var sprite = Mark(id);
                Assert.NotNull(sprite, id);
                Assert.AreSame(source, sprite.texture, id);
                Assert.IsTrue(crops.Add(sprite.rect), id);
                Assert.That(sprite.rect.width, Is.GreaterThanOrEqualTo(48), id);
                Assert.AreSame(sprite, Mark(id), "Recreating the sprite per refresh");
                StringAssert.EndsWith("G.quest." + id.Replace('_', '.'), sprite.name);
            }
            Assert.IsNull(Mark("undisclosed"));
            Assert.IsNull(Mark(null));
        }

        [Test]
        public void EveryStageHasTwoFittedPartsInItsOwnResource()
        {
            var extras = "gallows_standard rival_standard apple berries stew tunnel forager light_bay palisade waystone";
            using var book = (IDisposable)Activator.CreateInstance(Client("FieldBook"));
            var make = Client("QuestCarving").GetMethod("Build", Static);
            var lookup = book.GetType().GetMethod("Get", Member);
            foreach (string id in Board.Concat(extras.Split(' ')))
            {
                var source = Resources.Load<TextAsset>("QuestArt/" + id);
                Assert.NotNull(source, "Missing sculpt " + id);
                Assert.That(source.bytes.Length, Is.LessThan(220000), id);
                Resources.UnloadAsset(source);
                Assert.NotNull(make.Invoke(null, new object[] { book, id }), id);
                foreach (var name in new[] { "Quest stand " + id, "Quest token " + id })
                {
                    var entry = lookup.Invoke(book, new object[] { name });
                    var mesh = (Mesh)entry.GetType().GetField("Mesh", Member).GetValue(entry);
                    Assert.False(mesh.isReadable, name);
                    Assert.That(mesh.vertexCount, Is.InRange(16, 23000), name);
                    Assert.That(mesh.bounds.size.magnitude, Is.InRange(.1f, 2.85f), name);
                    Assert.That(mesh.bounds.size.z, Is.GreaterThan(.02f), name);
                }
            }
        }

        [Test]
        public void ConfirmedPermanentGrantsUseASeparateSculptAndReleaseItWithTheArena()
        {
            string[] awards = { "Crown Power", "The Bargain", "Trade Up", "Chef's Kiss", "Feed or Hunt", "Warm Coat", "Breaker's Helm" };
            var host = new GameObject("Award marks");
            var marks = new HashSet<Mesh>();
            try
            {
                var type = Client("FieldObjects");
                using var field = (IDisposable)Activator.CreateInstance(type, new object[] { host.transform });
                void Call(string name, params object[] args) => type.GetMethod(name, Member).Invoke(field, args);
                var wire = new QuestsState { Available = true, View = new WireQuestView
                {
                    Rows = Array.Empty<WireQuestRow>(), Objectives = Array.Empty<WireQuestObjective>()
                }};
                var view = Activator.CreateInstance(typeof(QuestView), Member, null, new object[] { wire }, null);
                Mesh[] Paint(float t)
                {
                    Call("Begin", false, t, 0d, false, Vector2.zero, Vector2.one, new Func<float, float, bool>((x, y) => true));
                    Call("QuestSites", view);
                    Call("End");
                    return host.GetComponentsInChildren<MeshFilter>().Where(x => x.GetComponent<MeshRenderer>().enabled)
                        .Select(x => x.sharedMesh).ToArray();
                }
                Call("QuestOwner", 1u, Vector3.zero);
                Paint(.1f);
                Call("AwardNotice", "Reward received: Trade Up (pending)", .15f);
                Assert.IsEmpty(Paint(.31f));
                float at = 1;
                foreach (var award in awards)
                {
                    Call("AwardNotice", "Reward received: " + award, at);
                    var mesh = Paint(at + .24f).Single();
                    Assert.AreEqual("Quest award " + award, mesh.name);
                    Assert.IsTrue(marks.Add(mesh), award);
                    Assert.IsFalse(mesh.isReadable);
                    Assert.That(mesh.bounds.size.z, Is.GreaterThan(.07f), award);
                    Assert.That(mesh.bounds.size.magnitude, Is.InRange(.5f, 1.16f), award);
                    Assert.IsEmpty(Paint(at + .87f));
                    at++;
                }
                Call("AwardNotice", "Reward received: Turret", at);
                Assert.AreEqual("Seal5", Paint(at + .25f).Single().name);
            }
            finally { Object.DestroyImmediate(host); }
            Assert.IsTrue(marks.All(m => !m));
        }
    }
}
