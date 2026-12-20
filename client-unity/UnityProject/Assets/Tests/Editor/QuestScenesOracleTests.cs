using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Roguehalla.Client.Tests
{
    public sealed class QuestScenesOracleTests
    {
        [Test]
        public void TheMinimapHasAPassiveStepCaption()
        {
            var host = new GameObject("Map fixture", typeof(RectTransform), typeof(Canvas));
            try
            {
                var map = host.AddComponent<TacticalMapController>();
                map.Initialize(null, host.transform, hudStage: host.transform);
                var caption = map.MinimapRoot.Find("QuestStep");
                Assert.IsNotNull(caption, "The minimap should name its current step.");
                Assert.IsNotEmpty(caption.GetComponentsInChildren<TMP_Text>(true));
                Assert.IsFalse(caption.GetComponentsInChildren<Graphic>(true).Any(g => g.raycastTarget));
            }
            finally { Object.DestroyImmediate(host); }
        }

        [Test]
        public void ADeliveredEmberHasMovingVolumeAndDisappearsInFog()
        {
            var type = typeof(ArenaView).Assembly.GetType("Roguehalla.Client.FieldObjects", true);
            var sites = type.GetMethod("QuestSites", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.IsNotNull(sites, "The sculpted field must present active quest objectives.");
            var handle = new QuestHandle(7);
            var source = new QuestsState { Available = true, View = new WireQuestView
            {
                Rows = new[] { new WireQuestRow { Handle = handle, Def = "ember_walk", State = QuestRowState.Open,
                    OwnerAccepted = true, Objective = "Collect ember tokens", Name = "Ember Walk" } },
                Objectives = new[] { new WireQuestObjective { Quest = handle, X = 128, Y = 320 } }
            }};
            var view = Activator.CreateInstance(typeof(QuestView), BindingFlags.Instance | BindingFlags.NonPublic, null, new object[] { source }, null);
            var host = new GameObject("Quest fixture");
            using var field = (IDisposable)Activator.CreateInstance(type, new object[] { host.transform });
            try
            {
                Matrix4x4[] Draw(float clock, bool visible = true, bool calm = false)
                {
                    Func<float, float, bool> sight = (x,y) => visible && x == 128 && y == 320;
                    type.GetMethod("Begin").Invoke(field, new object[] { calm, clock, 0d, false, Vector2.zero, Vector2.one, sight });
                    sites.Invoke(field, new[] { view });
                    type.GetMethod("End").Invoke(field, null);
                    return host.GetComponentsInChildren<MeshRenderer>().Where(r => r.enabled &&
                        r.GetComponent<MeshFilter>().sharedMesh.bounds.size.y > .05f)
                        .Select(r => r.transform.localToWorldMatrix).ToArray();
                }
                var first = Draw(.2f);
                Assert.IsNotEmpty(first);
                Assert.IsFalse(first.SequenceEqual(Draw(.63f)), "Check actual model motion in two poses.");
                Assert.IsEmpty(Draw(.75f, false));
                CollectionAssert.AreEqual(Draw(1, calm: true), Draw(1.7f, calm: true));
            }
            finally { Object.DestroyImmediate(host); }
        }
    }
}
