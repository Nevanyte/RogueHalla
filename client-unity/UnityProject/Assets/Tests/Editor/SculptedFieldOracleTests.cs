using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedFieldOracleTests
    {
        [Test]
        public void ADeliveredSwordStandsOnItsGroundAndLeavesWithItsHandle()
        {
            ShowcaseSprites.Initialize();
            const float x = 285.125f, y = 439.75f;
            var host = new GameObject("Observed item check");
            var arena = host.AddComponent<ArenaView>();
            try
            {
                typeof(ArenaView).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(arena, null);
                arena.EnableSculpture();
                var view = new CollectionsView();
                var row = new PropView {
                    Kind = PropAppearance.Ground, Weapon = WeaponId.Sword, X = x, Y = y, Handle = new PickupHandle(19)
                };
                var props = typeof(CollectionsView).GetProperty("Props");
                props.SetValue(view, new[] { row });
                arena.PresentCollections(view);
                MeshFilter[] Swords() => host.GetComponentsInChildren<MeshFilter>().Where(m =>
                    m.sharedMesh != null && m.sharedMesh.vertexCount > 100 && m.sharedMesh.name.Contains("Sword") &&
                    m.GetComponent<MeshRenderer>() != null && m.GetComponent<MeshRenderer>().enabled).ToArray();
                Assert.AreEqual(1, Swords().Length, "The observed weapon needs a visible 3D sword");
                var at = Swords().Single().transform.position;
                Assert.Less(Vector2.Distance(at, ArenaView.WorldPoint(x, y)), .002f);
                props.SetValue(view, new PropView[0]);
                arena.PresentCollections(view);
                Assert.IsEmpty(Swords());
            }
            finally
            {
                arena.ReleasePresentation();
                Object.DestroyImmediate(host);
            }
        }
    }
}
