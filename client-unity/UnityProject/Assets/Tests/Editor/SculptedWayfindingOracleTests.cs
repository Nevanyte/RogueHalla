using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using Roguehalla.Net.Ui;
using UnityEngine;
using UnityEngine.UI;

namespace Roguehalla.Client.Tests
{
    /// <summary>Repeated fixed rewards belong once in a visible key on the small 3D planning map.</summary>
    public sealed class SculptedWayfindingOracleTests
    {
        [Test]
        public void ARepeatedFixedRewardLeavesThePlanningRouteClear()
        {
            var mode = typeof(Bootstrap).GetProperty("UseSculpture", BindingFlags.Static | BindingFlags.NonPublic);
            var previous = mode.GetValue(null);
            bool hidden = WorldLabelVisibility.Hidden;
            var owner = new GameObject("Wayfinding");
            var frame = new GameObject("Root", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
            try
            {
                mode.SetValue(null, true);
                var root = (RectTransform)frame.transform;
                root.sizeDelta = new Vector2(640, 400);
                var stage = (RectTransform)new GameObject("Stage", typeof(RectTransform)).transform;
                stage.SetParent(root, false);
                stage.sizeDelta = new Vector2(800, 500);
                stage.localScale = new Vector3(.8f, .8f, 1f);
                var wire = new Fix3Transport();
                var camps = new[] { new MapCamp(36, 110, 8, 1), new MapCamp(150, 80, 8, 1) };
                var map = new MapBlob(6, 6, new byte[36], null, new byte[36]).WithPublic(camps, null, null, null, null);
                var self = new WireSelf { Id = 1, Faction = 4, X = 48, Y = 48, Hp = 100, MaxHp = 100, Status = 1, Weapon = (byte)WeaponId.Wand };
                var session = Fix3Transport.Join(wire, map, self);
                var client = owner.AddComponent<MatchClient>(); client.enabled = false; client.Url = "ws://localhost/wayfinding";
                var view = owner.AddComponent<TacticalMapController>();
                view.Initialize(client, root, new UiDisplayPreferences(), stage);
                view.Bind(session);
                var row = new WireCamp { MobType = 0, Alive = 3, Reward = new WireCampReward { Stat = 2, Amount = 100 } };
                wire.Deliver(new ServerMsg.State { Tick = 2, Items = new StateItem[] { new CampsState { Rows = new[] { row, row } } } });
                wire.Deliver(new ServerMsg.Snapshot { Tick = 3, ServerTimeOverrideMs = 150, Phase = (byte)MatchPhase.Planning, Me = self });
                var plan = new WirePlan { EndsAt = 10000, Spawn0 = 5, Spawn1 = 8, Pick = 1, Boon = 0, Boons = new[] { "First boon", "Second boon" },
                    Option0 = new WirePlanOption { Index = 5, X = 64, Y = 64, Zone = 1 },
                    Option1 = new WirePlanOption { Index = 8, X = 96, Y = 96, Zone = 2 } };
                wire.Deliver(new ServerMsg.State { Tick = 3, Items = new StateItem[] { new PlanState { Value = plan } } });
                view.Tick();
                Canvas.ForceUpdateCanvases();
                Assert.IsTrue(view.IsPlanning);
                var panel = root.Find("TacticalMap");
                var marks = panel.Find("MapFrame").GetComponentInChildren<TacticalMapMarks>(true);
                Assert.IsTrue(marks.CampKey.IsFixed(2), "the two public camp rows agree");
                Assert.IsTrue(marks.CampFactsInKey, "shared amounts are still repeated over the planning route");
                var text = marks.CampKey.CellText(2);
                int occurrences = 0;
                foreach (var label in panel.GetComponentsInChildren<TMPro.TMP_Text>())
                    if (label.text == text) occurrences++;
                Assert.AreEqual(1, occurrences, "show the exact public amount once in an active key");
            }
            finally
            {
                Object.DestroyImmediate(owner);
                Object.DestroyImmediate(frame);
                mode.SetValue(null, previous);
                WorldLabelVisibility.Hidden = hidden;
            }
        }
    }
}
