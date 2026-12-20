using System;
using System.Linq;
using NUnit.Framework;
using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedFieldStateTests : ObservedField
    {
        static RewardChestView Chest(bool picked)
        {
            var c = new RewardChestView();
            Assign(c, "Handle", new RewardChestHandle(4));
            Assign(c, "X", 173f);
            Assign(c, "Y", 96f);
            Assign(c, "ExpiresAt", 10500d);
            Assign(c, "CanChoose", !picked);
            Assign(c, "Picked", picked);
            return c;
        }

        [Test]
        public void PickupAndRewardWithTheSameNumberHaveIndependentLidsAndReuse()
        {
            Draw();
            var chest = new PropView { Kind = PropAppearance.Chest, X = 42, Y = 93, Handle = new PickupHandle(4) };
            var reward = Chest(true);
            void Sample(float time, bool calm = false)
            {
                Begin(time, calm);
                Brush("Item", chest, null);
                Brush("Reward", reward);
                Brush("End");
            }
            Sample(1);
            var shut = Find("CofferLid").transform.rotation;
            var raised = Find("StatCrateLid").transform.rotation;
            Assert.Greater(Quaternion.Angle(shut, raised), 85);
            var pivot = Find("CofferLid").transform.position;
            chest.Open = true;
            Sample(2);
            Assert.Less(Quaternion.Angle(shut, Find("CofferLid").transform.rotation), .1f);
            Sample(2.12f);
            float arc = Quaternion.Angle(shut, Find("CofferLid").transform.rotation);
            Assert.That(arc, Is.InRange(.1f, 110f));
            Assert.Less(Quaternion.Angle(raised, Find("StatCrateLid").transform.rotation), .1f);
            Near(Find("CofferLid").transform.position, pivot);
            Sample(3);
            Assert.Greater(Quaternion.Angle(shut, Find("CofferLid").transform.rotation), 85);
            chest.Open = false;
            reward = Chest(false);
            Sample(4);
            Assert.Less(Quaternion.Angle(shut, Find("CofferLid").transform.rotation), .1f);
            CollectionAssert.Contains(Names(), "Question");
            chest.Open = true;
            Sample(4.1f, true);
            Assert.Greater(Quaternion.Angle(shut, Find("CofferLid").transform.rotation), 85);
            chest.Open = false;
            Sample(5);
            Arena.PresentCollections(null);
            chest.Open = true;
            Sample(5.01f);
            Assert.Greater(Quaternion.Angle(shut, Find("CofferLid").transform.rotation), 85,
                "Seeing an already-open chest after losing sight must not replay it");
        }

        [Test]
        public void ServerTimeDrivesReadyLightAndExpiry()
        {
            var props = new[] {
                new PropView { Kind = PropAppearance.Heal, ReadyAt = 1600, X = 32, Y = 47 },
                new PropView { Kind = PropAppearance.Cannon, ReadyAt = 1600, X = 63, Y = 42 }
            };
            Feed("Props", props);
            Feed("RewardChests", new[] { Chest(false) });
            Draw();
            var dull = Ink(Find("Heal"));
            var waiting = Ink(Find("Cannon"));
            CollectionAssert.Contains(Names(), "StatCrate");
            Field("_sourceTimeMs", 1600d);
            Arena.PresentCollections(View);
            Assert.Greater(Ink(Find("Heal")).y, dull.y);
            Assert.Greater(Ink(Find("Cannon")).x, waiting.x);
            Field("_sourceTimeMs", 10498d);
            Arena.PresentCollections(View);
            Assert.Less(Ink(Find("StatCrate")).z, .1f);
            Field("_sourceTimeMs", 10501d);
            Arena.PresentCollections(View);
            CollectionAssert.DoesNotContain(Names(), "StatCrate");
            CollectionAssert.DoesNotContain(Names(), "Question");
        }

        [Test]
        public void EveryNeighbourMaskUsesOnlyDeliveredIceAndTheRemainingEdgesChangeOnBreak()
        {
            var wall = new AreaView { Kind = AreaKind.Wall, Key = new AreaKey(200, 189), StartedAt = 200, EndsAt = 8000 };
            var rows = new AreaView[1];
            Feed("Fields", rows);
            Draw();
            var arms = new[] { new MapTile(9, 8), new MapTile(10, 9), new MapTile(9, 10), new MapTile(8, 9) };
            var center = new MapTile(9, 9);
            for (int mask = 15; mask >= 0; mask--)
            {
                wall.Tiles = new[] { center }.Concat(arms.Where((t, i) => (mask & (1 << i)) != 0)).ToArray();
                rows[0] = wall;
                Arena.PresentCollections(View);
                var ice = Figures().Where(f => f.sharedMesh.name.StartsWith("FrostWall_", StringComparison.Ordinal)).ToArray();
                Assert.AreEqual(wall.Tiles.Length, ice.Length);
                for (int i = 0; i < ice.Length; i++)
                {
                    var t = wall.Tiles[i];
                    Near(ice[i].transform.position, ArenaView.WorldPoint(32 * t.X + 16, 32 * t.Y + 16));
                }
                StringAssert.StartsWith("FrostWall_" + mask.ToString("X") + "_", ice[0].sharedMesh.name);
                Assert.IsFalse(Host.GetComponentsInChildren<MeshRenderer>().Any(x => x.enabled && x.name == "Ice block"));
            }
            Field("_sourceTimeMs", 7850d);
            Arena.PresentCollections(View);
            var last = Figures().Single(m => m.sharedMesh.name != "Shadow");
            Assert.AreEqual(.5f, Ink(last).z, .001f);
            Assert.AreEqual(.85f, Ink(last, "_Placement").w, .001f);
            Field("_sourceTimeMs", 8000d);
            Arena.PresentCollections(View);
            Assert.IsEmpty(Figures());
        }

        [Test]
        public void FenceRailsRunAlongTheActualCageWithoutFillingTheCentre()
        {
            var cage = new AreaView { Kind = AreaKind.Wall, Radius = 88, X = 336, Y = 336,
                Tiles = new[] { new MapTile(10, 7), new MapTile(7, 10), new MapTile(13, 10) } };
            Feed("Fields", new[] { cage });
            Draw();
            var rails = Figures().Where(f => f.sharedMesh.name.StartsWith("QuestCageRail_", StringComparison.Ordinal)).ToArray();
            Assert.AreEqual(3, rails.Length);
            Near(rails[0].transform.position, ArenaView.WorldPoint(336, 240));
            Near(rails[1].transform.position, ArenaView.WorldPoint(240, 336));
            Near(rails[2].transform.position, ArenaView.WorldPoint(432, 336));
            Assert.AreEqual(1f, rails[0].transform.right.x, .001f);
            Assert.AreEqual(0f, rails[1].transform.right.x, .001f);
            Assert.AreEqual(ArenaView.GroundSquash, Mathf.Abs(rails[2].transform.right.y), .001f);
            Assert.AreEqual(0, ((FrostWallPresenter)Get("_frostWall")).WallCount);
        }

        [Test]
        public void AnonymousCuesDoNotPredictTargetsAndOnlyFalconFacesTheSuppliedEnd()
        {
            var cues = new[] { AreaKind.QuestTurret, AreaKind.QuestWard, AreaKind.QuestBolas, AreaKind.QuestHook,
                AreaKind.QuestSeed, AreaKind.QuestFalcon }.Select((kind, i) => new AreaView {
                    Kind = kind, X = 141 + 32 * i, Y = 102, X2 = 467, Y2 = 102, EndsAt = 3800
                }).ToArray();
            Feed("Fields", cues);
            Draw();
            Assert.AreEqual(19, Figures().Count(m => m.sharedMesh.name != "Shadow"));
            Assert.Greater(Find("ScoutFalcon_Body").transform.forward.x, .999f);
            var origin = Find("ScoutFalcon_Body").transform.position;
            cues[5].X2 = 0;
            Arena.PresentCollections(View);
            Assert.Less(Find("ScoutFalcon_Body").transform.forward.x, -.999f);
            Near(Find("ScoutFalcon_Body").transform.position, origin);
            Quaternion Sample(float clock, bool calm)
            {
                Begin(clock, calm);
                foreach (var cue in cues) Assert.IsTrue((bool)Brush("Cue", cue));
                Assert.IsFalse((bool)Brush("Cue", new AreaView { Kind = AreaKind.QuestTornado }));
                Brush("End");
                return Find("ScoutFalcon_Wing_L").transform.rotation;
            }
            Assert.Greater(Quaternion.Angle(Sample(0, false), Sample(.14f, false)), 21);
            Assert.Less(Quaternion.Angle(Sample(0, true), Sample(.14f, true)), .01f);
            Feed("Fields", Array.Empty<AreaView>());
            Arena.PresentCollections(View);
            Assert.IsEmpty(Figures());
        }

        [Test]
        public void CampsNeedCorrectIndexAndTradersLeaveWithSight()
        {
            var map = new MapBlob(28, 23, new byte[28 * 23]).WithPublic(
                new[] { new MapCamp(191, 200, 45, 4) }, null, null, null, null);
            Field("_terrainMap", map);
            var rows = new[] { new CampView { Alive = 1 } };
            var traders = new[] { new WireMerchant { Kind = TradeKind.Stats, X = 95, Y = 201, Name = "Broker" },
                new WireMerchant { Kind = TradeKind.Barter, X = 336, Y = 257, Name = "Trader" } };
            void Shops() => Feed("Trade", Read<TradeView>(new TradeState {
                Available = true, Value = new WireTradeView { Merchants = traders }
            }));
            Shops();
            Draw();
            CollectionAssert.DoesNotContain(Names(), "frost.ordinary.camp.layout");
            Feed("Camps", rows);
            Arena.PresentCollections(View);
            Near(Find("frost.ordinary.camp.layout").transform.position, ArenaView.WorldPoint(191, 200));
            CollectionAssert.Contains(Names(), "frost.ordinary.camp.pennant");
            Vector3 stock = Find("BrokerStock").transform.position;
            Array.Reverse(traders);
            Shops();
            rows[0].Alive = 0;
            Arena.PresentCollections(View);
            Near(Find("BrokerStock").transform.position, stock);
            CollectionAssert.Contains(Names(), "BarterStock");
            CollectionAssert.DoesNotContain(Names(), "frost.ordinary.camp.pennant");
            CollectionAssert.Contains(Names(), "frost.ordinary.camp.layout");
            rows[0].Elite = (MobTypeId)1;
            rows[0].Alive = 2;
            Arena.PresentCollections(View);
            CollectionAssert.Contains(Names(), "frost.elite.camp.pennant");
            Sight = false;
            Arena.PresentCollections(View);
            Assert.IsEmpty(Figures());
            Assert.IsFalse(Host.GetComponentsInChildren<SkinnedMeshRenderer>().Any(m => m.enabled));
        }
    }
}
