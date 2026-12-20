using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedCompanyTests : ObservedField
    {
        const BindingFlags Members = Hidden | BindingFlags.Public;
        static object Member(object o, string name) => o.GetType().GetField(name, Members).GetValue(o);
        static string Pose(object figure) => (string)figure.GetType().GetProperty("Pose", Members).GetValue(figure);
        object Fieldwork => Get("_fieldwork");

        [TestCase("Pardoner", "Nocked pigment arrow", 12)]
        [TestCase("RotMonk", "Nocked pigment arrow", 12)]
        [TestCase("FrostbowSentry", "Frost arrow", 14)]
        [TestCase("RatOgre", "Launcher bolt", 14)]
        public void AllThreeVolleysGiveTheShaftToTheObservedProjectile(string id, string bone, int mark)
        {
            var rig = new FieldRig(Resources.Load<TextAsset>("Sculpture/" + id).bytes);
            var root = new GameObject("Launch keys");
            try
            {
                rig.Create(root.transform, null, out var bones);
                int arrow = Array.IndexOf(rig.info.nodes, bone);
                Assert.GreaterOrEqual(arrow, 0);
                Assert.AreEqual(mark, rig.info.releaseFrame);
                foreach (string name in new[] { "AttackFirst", "AttackSecond", "AttackThird" })
                {
                    var clip = rig.Find(name);
                    rig.Sample(clip, (mark - 1) / 30f, bones);
                    Assert.Greater(bones[arrow].localScale.magnitude, 1f, name + " draw");
                    // Sentry grows a replacement frost arrow. The siege bow reloads a bolt.
                    // The archers with an empty idle keep their hands clear until the next draw.
                    int next = id == "RatOgre" ? 18 : id == "FrostbowSentry" ? 19 : clip.frames;
                    float previous = 0;
                    for (int t = mark; t < clip.frames; t++)
                    {
                        rig.Sample(clip, t / 30f, bones);
                        float size = bones[arrow].localScale.magnitude;
                        if (t < next) Assert.Less(size, .002f, name + " frame " + t);
                        else Assert.GreaterOrEqual(size, previous, name + " reload " + t);
                        previous = size;
                    }
                    var rest = bones[arrow].localPosition;
                    rig.Sample(rig.Find("Idle"), 0, bones);
                    Assert.AreEqual(bones[arrow].localScale.magnitude, previous, .0001f);
                    Assert.Less(Vector3.Distance(bones[arrow].localPosition, rest), .0001f);
                }
            }
            finally
            {
                Object.DestroyImmediate(root);
                Object.DestroyImmediate(rig.mesh);
            }
        }

        [Test]
        public void RatOgreDrawAndLaunchKeepBothPalmsOnTheRootHandles()
        {
            var rig = new FieldRig(Resources.Load<TextAsset>("Sculpture/RatOgre").bytes);
            var root = new GameObject("Launcher palms");
            try
            {
                rig.Create(root.transform, null, out var bones);
                var bow = bones[Array.IndexOf(rig.info.nodes, "Root launcher grip")];
                foreach (string key in new[] { "AttackFirst", "AttackSecond", "AttackThird" })
                {
                    var shot = rig.Find(key);
                    var last = Vector3.zero;
                    for (int t = 0; t <= (shot.frames - 1) * 4; t++)
                    {
                        rig.Sample(shot, t / 120f, bones);
                        foreach (int side in new[] { -1, 1 })
                        {
                            var hand = bones[Array.IndexOf(rig.info.nodes, side < 0 ? "Giant arm" : "Giant arm.001")];
                            var palm = hand.TransformPoint(side * .1f, -.555f, .335f);
                            var grip = bow.TransformPoint(side * .25f, -.1f, .05f);
                            Assert.Less(Vector3.Distance(palm, grip), .006f, key + " palm " + t);
                        }
                        if (t == 4 * rig.info.releaseFrame)
                        {
                            Assert.Less(Vector3.Distance(last, bow.position), .07f, key + " recoil");
                            Assert.Less(Vector3.Angle(Vector3.forward, bow.TransformVector(0, .06f, .75f)), .12f);
                        }
                        if (t % 4 == 0) last = bow.position;
                    }
                }
            }
            finally
            {
                Object.DestroyImmediate(root);
                Object.DestroyImmediate(rig.mesh);
            }
        }

        uint _seat;
        object _welcome;
        void Shops()
        {
            _seat = 1;
            _welcome = new object();
            Draw();
        }

        string Market(float time, TradeKind kind, bool used = false, double? deadline = null,
            bool reduced = false, bool duplicate = false, float x = 80)
        {
            var trader = new WireMerchant { Kind = kind, X = x, Y = 110, Name = "Merchant" };
            var facts = new WireTradeView { TradeUsed = used, BarterReadyAt = deadline,
                Merchants = duplicate ? new[] { trader, trader } : new[] { trader } };
            Feed("Trade", Read<TradeView>(new TradeState { Available = true, Value = facts }));
            Begin(time, reduced);
            Fieldwork.GetType().GetField("Welcome", Members).SetValue(Fieldwork, _welcome);
            Fieldwork.GetType().GetField("Viewer", Members).SetValue(Fieldwork, _seat);
            ((WorldMarks)Get("_worldMarks")).Update(View, (xx, yy) => Sight, .05f);
            Brush("End");
            var shop = (IList)Member(Fieldwork, "_shops");
            return shop.Count == 0 || shop[0] == null ? null : Pose(shop[0]);
        }

        [Test]
        public void NewStatReceiptInterruptsTheOfferAndDismissesExactlyOnce()
        {
            Shops();
            const TradeKind kind = TradeKind.Stats;
            for (int i = 0; i < 7; i++) Assert.AreEqual("Idle", Market(.05f * i, kind));
            Assert.AreEqual("Offer", Market(.35f, kind));
            for (int i = 0; i < 15; i++) Assert.AreEqual("Trade", Market(.4f + .05f * i, kind, true));
            for (int i = 0; i < 5; i++) Market(1.15f + .05f * i, kind, true);
            Assert.AreEqual("Dismiss", Market(1.4f, kind, true));
            for (int i = 0; i < 13; i++) Market(1.45f + .05f * i, kind, true);
            Assert.AreEqual("Idle", Market(2.1f, kind, true));
        }

        [Test]
        public void NoExchangeOnHistoryNewViewerAmbiguousShopOrFog()
        {
            Shops();
            const TradeKind kind = TradeKind.Barter;
            Assert.AreEqual("Idle", Market(0, kind, deadline: 5000));
            Assert.AreEqual("Idle", Market(.05f, kind, true, 5000));
            Assert.AreEqual("Trade", Market(.1f, kind, true, 6000));
            Sight = false;
            Assert.IsNull(Market(.15f, kind, true, 7000));
            Sight = true;
            Assert.AreEqual("Idle", Market(.2f, kind, true, 7000));
            _welcome = new object();
            Assert.AreEqual("Idle", Market(.25f, kind, true, 8000));
            _seat++;
            Assert.AreEqual("Idle", Market(.3f, kind, true, 9000));
            Assert.AreEqual("Idle", Market(.35f, kind, true, 10000, duplicate: true));
            Assert.AreEqual("Idle", Market(.4f, kind, true, 11000));
            Assert.AreEqual("Idle", Market(.45f, kind, true, 12000, reduced: true));
            Assert.AreEqual("Idle", Market(.5f, kind, true, 12000));
            Assert.AreEqual("Trade", Market(.55f, kind, true, 13000));
            Assert.AreEqual("Walk", Market(.6f, kind, true, 13000, x: 84));
            Assert.AreEqual("Idle", Market(1.6f, kind, true, 14000, x: 242));
            Assert.AreEqual("Idle", Market(1.65f, TradeKind.Stats, true, 14000));
        }
    }
}
