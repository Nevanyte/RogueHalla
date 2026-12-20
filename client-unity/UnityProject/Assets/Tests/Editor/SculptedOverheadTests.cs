using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using Roguehalla.Net.Ui;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedOverheadTests
    {
        [Test]
        public void WorldPagesFitAndAreSampledWithoutMipOrCpuCopies()
        {
            foreach (var entry in new[] { ("marks", 256), ("strokes", 512) })
            {
                var tex = Resources.Load<Texture2D>("MatchInk/" + entry.Item1);
                var import = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(tex));
                Assert.That(import.textureType, Is.EqualTo(TextureImporterType.Default));
                Assert.That(import.sRGBTexture && import.alphaIsTransparency, Is.True);
                Assert.That(import.textureCompression, Is.EqualTo(TextureImporterCompression.Uncompressed));
                Assert.That(import.wrapMode, Is.EqualTo(TextureWrapMode.Clamp));
                Assert.That(import.filterMode, Is.EqualTo(FilterMode.Bilinear));
                Assert.That(import.isReadable || import.mipmapEnabled, Is.False);
                Assert.That(tex.width, Is.EqualTo(entry.Item2));
                Assert.That(tex.height, Is.EqualTo(entry.Item2));
            }
        }

        [Test]
        public void AllCuesHaveCentredCachedViewsWithIndependentCells()
        {
            var keys = new HashSet<(Texture2D, Rect)>();
            void Take(Sprite s)
            {
                Assert.That(s, Is.Not.Null);
                Assert.That(s.name, Does.StartWith("Match ink / "));
                Assert.That(s.pixelsPerUnit, Is.EqualTo(s.rect.width));
                Assert.That(s.pivot, Is.EqualTo(s.rect.size * .5f));
                Assert.That(keys.Add((s.texture, s.rect)), Is.True, s.name);
            }
            foreach (WeaponId id in Enum.GetValues(typeof(WeaponId)))
            {
                Take(MatchInkArt.Weapon(id));
                Assert.That(MatchInkArt.WeaponColour(id).name, Does.StartWith("Paper Hall"));
            }
            foreach (StatKey key in Enum.GetValues(typeof(StatKey))) Take(MatchInkArt.Stat(key));
            foreach (StatusKind kind in Enum.GetValues(typeof(StatusKind))) Take(MatchInkArt.Status(kind));
            foreach (AbilityId id in Enum.GetValues(typeof(AbilityId)))
            {
                Take(MatchInkArt.Ability(id));
                Assert.That(MatchInkArt.Wish((byte)id), Is.SameAs(MatchInkArt.Ability(id)));
            }
            foreach (string name in new[] { "bang", "query", "diamond", "dashring", "crate", "xmark" })
                Take(MatchInkArt.WorldMark(name));
            Take(MatchInkArt.Wish(255));
            Take(MatchInkArt.Elite);
            Take(MatchInkArt.Crown);
            Take(MatchInkArt.Stroke);
            Take(MatchInkArt.Halo);
            Take(MatchInkArt.Spark);
            Assert.That(keys.Count, Is.EqualTo(44));
            Assert.That(MatchInkArt.WorldMark("private"), Is.Null);
            Assert.That(MatchInkArt.Status((StatusKind)255), Is.Null);
            Assert.That(MatchInkArt.Weapon((WeaponId)6), Is.Null);
            Assert.That(MatchInkArt.Ability((AbilityId)5), Is.Null);
            Assert.That(MatchInkArt.Stat((StatKey)0), Is.Null);
        }

        [Test]
        public void EveryObservedOffhandUsesTheNewCutAndClearsOnReturnToThePool()
        {
            var root = new GameObject("Observed build");
            var actors = new SpriteActorPresenter(root.transform, null);
            try
            {
                actors.EnableSculpture();
                actors.Begin();
                actors.Present(29, 400, 500, .4f, 70, FactionId.Plague, ActorStatus.Alive, WeaponId.Wand,
                    ActorKind.Player, null, 0, 0, true);
                actors.End();
                var icon = root.GetComponentsInChildren<SpriteRenderer>(true).Single(r => r.name == "Secondary weapon icon");
                foreach (WeaponId id in Enum.GetValues(typeof(WeaponId)))
                {
                    actors.PresentIndicators(29, 0, true, id, false);
                    Assert.That(icon.enabled, Is.True);
                    float badge = root.GetComponentsInChildren<SpriteRenderer>(true)
                        .Single(r => r.name == "Secondary weapon backer").transform.localScale.x;
                    Assert.That(icon.transform.localScale.x * icon.sprite.rect.width / icon.sprite.pixelsPerUnit,
                        Is.LessThanOrEqualTo(badge));
                    Assert.That(icon.sprite, Is.SameAs(MatchInkArt.Weapon(id)));
                    Assert.That(icon.transform.localPosition.x, Is.EqualTo(-18 * OverheadStack.UnitsPerPx).Within(.001f));
                }
                actors.PresentMarks(29, new OverheadIndicators.Marks { Name = "Moss", Top1 = 4, Top2 = 2 });
                foreach (int amount in new[] { 1, 100, 300, 1010 })
                {
                    actors.PresentIndicators(29, amount, true, WeaponId.Bow, false);
                    var number = root.GetComponentsInChildren<TMPro.TextMeshPro>().Single(r => r.name == "Bounty number");
                    number.ForceMeshUpdate();
                    var glyphs = root.GetComponentsInChildren<SpriteRenderer>()
                        .Where(r => r.enabled && (r.name == "Secondary weapon edge" || r.name.StartsWith("Stat mark edge "))).ToArray();
                    Assert.That(glyphs.Length, Is.EqualTo(3));
                    foreach (var edge in glyphs)
                        Assert.That(edge.bounds.min.y, Is.GreaterThan(number.GetComponent<MeshRenderer>().bounds.max.y));
                }
                actors.PresentIndicators(29, 0, false, WeaponId.Fists, false);
                Assert.That(icon.enabled, Is.False);
                actors.Begin();
                actors.End();
                Assert.That(icon.enabled && icon.gameObject.activeInHierarchy, Is.False);
            }
            finally
            {
                actors.DisposeSculpture();
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void OneSealPerLandingEvenWhenSeveralWishesArriveInOneObservation()
        {
            var root = new GameObject("Spell seals");
            var actors = new SpriteActorPresenter(root.transform, null);
            try
            {
                actors.EnableSculpture();
                var marks = new ConfirmedWishPresenter(root.transform, actors);
                foreach (AbilityId id in Enum.GetValues(typeof(AbilityId)))
                    marks.Accept(new WireFx
                    {
                        Kind = FxKind.WishLanded, Ability = (byte)id, EventTime = 400, HasAnchor = true,
                        AnchorX = 400, AnchorY = 500, HasDestination = id == AbilityId.Blaze,
                        DestinationX = 700, DestinationY = 300
                    });
                SpriteRenderer[] Visible() => root.GetComponentsInChildren<SpriteRenderer>()
                    .Where(r => r.enabled && r.name.StartsWith("Confirmed Wish shape ", StringComparison.Ordinal)).ToArray();
                marks.Tick(390);
                Assert.That(Visible(), Is.Empty);
                marks.Tick(410);
                var labels = Visible();
                Assert.That(labels.Length, Is.EqualTo(5));
                foreach (AbilityId id in Enum.GetValues(typeof(AbilityId)))
                {
                    var label = labels.Single(x => x.sprite == MatchInkArt.Ability(id));
                    var at = id == AbilityId.Blaze ? ArenaView.WorldPoint(700, 300) : ArenaView.WorldPoint(400, 500);
                    Assert.That(label.transform.position, Is.EqualTo(at + Vector3.up * .08f));
                }
                marks.Tick(900);
                Assert.That(Visible(), Is.Empty);
                Assert.That(marks.ActiveCount, Is.Zero);
            }
            finally
            {
                actors.DisposeSculpture();
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void WorldViewsCanBeReleasedAndRebuiltAlongsideTheUi()
        {
            var crown = MatchInkArt.Crown;
            var halo = MatchInkArt.Halo;
            var star = MatchInkArt.Elite;
            PaperHallArt.ReleaseAfterUiTeardown();
            Assert.That(crown == null && halo == null && star == null, Is.True);
            Assert.That(MatchInkArt.Crown.texture != null && MatchInkArt.Halo.texture != null &&
                MatchInkArt.Elite.texture != null, Is.True);
        }
    }
}
