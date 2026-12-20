using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Roguehalla.Client.Tests
{
    /// <summary>Bind the actual sculpture mode, including the new GPU path, to the same public observation fixture.</summary>
    public sealed class SculptedAdornmentTests : ObservedField
    {
        const string Glaze = "RogueHalla/SpellArt/Glaze";
        static readonly PropertyInfo Mode = typeof(Bootstrap).GetProperty("UseSculpture", BindingFlags.Static | BindingFlags.NonPublic);
        bool _prior;
        static bool Available => SystemInfo.SupportsTextureFormat(TextureFormat.RGBAHalf) &&
            Resources.Load<Shader>("SpellArt/Glaze").isSupported;

        [SetUp]
        public void Bind()
        {
            _prior = (bool)Mode.GetValue(null);
            Mode.SetValue(null, true);
        }

        [TearDown]
        public void Restore() => Mode.SetValue(null, _prior);

        static AreaView[] Spells()
        {
            var kinds = new[] { AreaKind.QuestTurret, AreaKind.QuestWard, AreaKind.QuestFalcon, AreaKind.QuestHook,
                AreaKind.QuestBolas, AreaKind.QuestSeed, AreaKind.QuestTornado };
            return kinds.Select((k, i) => new AreaView { Kind = k, X = 144 + i * 32, Y = 120, X2 = 487, Y2 = 120, EndsAt = 2450 }).ToArray();
        }

        [Test]
        public void ShaderImportsAndHalfDataBindsToOneSurfaceForEachSpell()
        {
            var shader = Resources.Load<Shader>("SpellArt/Glaze");
            Assert.IsFalse(ShaderUtil.ShaderHasError(shader));
            var cues = Spells();
            Feed("Fields", cues);
            Draw();
            if (!Available)
            {
                Assert.IsNotNull(Find("ScoutFalcon_Body"));
                return;
            }
            var names = new[] { "Turret", "LanternWard", "ScoutFalcon", "Hook", "Bolas", "ForgetMeNotSeed", "Tornado" };
            Assert.AreEqual(names.Length, Figures().Count(t => t.sharedMesh.name != "Shadow"));
            var materials = new HashSet<Material>();
            var rows = new HashSet<float>();
            for (int i = 0; i < names.Length; i++)
            {
                var m = Find(names[i]);
                Near(m.transform.position, ArenaView.WorldPoint(cues[i].X, cues[i].Y));
                var glaze = m.GetComponent<MeshRenderer>().sharedMaterial;
                Assert.AreEqual(Glaze, glaze.shader.name);
                materials.Add(glaze);
                Assert.IsFalse(m.sharedMesh.isReadable);
                Assert.LessOrEqual(m.sharedMesh.GetIndexCount(0), 2700u);
                Assert.IsTrue(m.sharedMesh.HasVertexAttribute(VertexAttribute.TexCoord1));
                var tex = (Texture2D)glaze.GetTexture("_Poses");
                Assert.AreEqual(48, tex.width);
                Assert.That(tex.height, Is.InRange(20, 1024));
                Assert.IsFalse(tex.isReadable);
                Assert.AreEqual(FilterMode.Bilinear, tex.filterMode);
                Assert.IsTrue(rows.Add(Ink(m, "_SpellPose").x));
            }
            Assert.AreEqual(1, materials.Count);
            Feed("Fields", Array.Empty<AreaView>());
            Arena.PresentCollections(View);
            Assert.IsEmpty(Figures());
        }

        [Test]
        public void NewPoseSheetChangesNoTravelAndOnlyTheFalconReadsItsEnd()
        {
            var input = Spells(); Feed("Fields", input); Draw();
            if (!Available) return;
            var origin = Find("ScoutFalcon").transform.position;
            Assert.Greater(Find("ScoutFalcon").transform.forward.x, .999f);
            var facing = Find("Hook").transform.rotation;
            foreach (int i in new[] {2,3}) input[i].X2 = 4;
            Arena.PresentCollections(View);
            Assert.Less(Find("ScoutFalcon").transform.forward.x, -.999f);
            Near(Find("ScoutFalcon").transform.position, origin);
            Assert.Less(Quaternion.Angle(facing,Find("Hook").transform.rotation), .05f);
            float[] Read(float seconds, bool calm)
            {
                Begin(seconds, calm);
                foreach (var cue in input) Assert.IsTrue((bool)Brush("Cue", cue));
                Brush("End");
                return Figures().Where(f => f.sharedMesh.name != "Shadow").Select(f => Ink(f, "_SpellPose").x).ToArray();
            }
            var a = Read(.11f, false);
            var b = Read(.39f, false);
            Assert.IsTrue(Enumerable.Range(0,7).All(i => Mathf.Abs(a[i]-b[i]) > .00001f));
            CollectionAssert.AreEqual(Read(.11f, true), Read(.39f, true));
        }

        [Test]
        public void ShellAndRailKeepGroundAnchorsAndLegacyHatchMotion()
        {
            Sight = false;
            Feed("Props", new[] { new PropView { Handle = new PickupHandle(92), Kind = PropAppearance.RebirthEgg,
                X = 126, Y = 124, Hatching = true } });
            Draw();
            var shell = Find("RebirthEgg");
            Near(shell.transform.position, ArenaView.WorldPoint(126,124));
            Assert.Greater(Ink(shell, "_Hatch").x,.8f);
            Assert.IsTrue(shell.sharedMesh.HasVertexAttribute(VertexAttribute.TexCoord0));
            if (!Available) return;
            Assert.AreEqual(Glaze,shell.GetComponent<MeshRenderer>().sharedMaterial.shader.name);
            Sight = true;
            Begin(.2f,false);
            var tiles = new[] { new MapTile(10,7),new MapTile(7,10),new MapTile(13,10) };
            Brush("Cage",new AreaView { X = 336, Y = 336, Tiles = tiles });
            Brush("End");
            var rail = Figures().Where(m => m.sharedMesh.name.StartsWith("QuestCageRail_", StringComparison.Ordinal)).ToArray();
            Assert.AreEqual(3,rail.Length);
            for(int i=0;i<rail.Length;i++)
            {
                Assert.AreEqual(Glaze,rail[i].GetComponent<MeshRenderer>().sharedMaterial.shader.name);
                Near(rail[i].transform.position, ArenaView.WorldPoint(tiles[i].X*32+16,tiles[i].Y*32+16));
                Assert.AreEqual(i==0?1f:0f, rail[i].transform.right.x,.001f);
                Assert.LessOrEqual(rail[i].sharedMesh.GetIndexCount(0),600u);
                Assert.AreEqual(Vector4.zero,Ink(rail[i],"_Hatch"));
            }
        }
    }
}
