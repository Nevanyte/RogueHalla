using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Roguehalla.Net;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedArenaOracleTests
    {
        [Test]
        public void SculptedFightersShareTheObservedGroundAndDisappearWithTheirOwner()
        {
            var root = new GameObject("Sculpted actor registration");
            var actors = new SpriteActorPresenter(root.transform, Resources.Load<ShowcaseCatalog>("Showcase/Catalog"));
            var close = typeof(SpriteActorPresenter).GetMethod("DisposeSculpture");
            try
            {
                var enter = typeof(SpriteActorPresenter).GetMethod("EnableSculpture");
                Assert.NotNull(enter, "Actor presenter needs the 3D layer");
                Assert.NotNull(close);
                enter.Invoke(actors, null);
                const float x = 683.25f, y = 1069.75f;
                void Sample(ushort effects)
                {
                    actors.Begin();
                    actors.Present(31, x, y, .76f, 87, FactionId.Frost, ActorStatus.Alive,
                        WeaponId.Axe, ActorKind.Player, null, effects, 0, false);
                    actors.End();
                }
                SkinnedMeshRenderer[] Visible() => root.GetComponentsInChildren<SkinnedMeshRenderer>()
                    .Where(s => s.enabled && !s.forceRenderingOff && s.sharedMesh != null).ToArray();
                Sample(0);
                var body = Visible().FirstOrDefault(s => s.bones.Length >= 15 && s.sharedMesh.vertexCount > 500);
                Assert.NotNull(body, "A skinned Torven must be presented");
                Assert.NotNull(body.rootBone);
                var offset = body.rootBone.position - ArenaView.WorldPoint(x, y);
                Assert.Less(new Vector2(offset.x, offset.y).magnitude, .002f);
                Sample(256); // Hidden
                Assert.IsEmpty(Visible());
                Sample(0);
                Assert.IsNotEmpty(Visible());
                actors.Retain(new HashSet<uint>());
                Assert.IsEmpty(Visible());
            }
            finally
            {
                close?.Invoke(actors, null);
                Object.DestroyImmediate(root);
            }
        }
    }
}
