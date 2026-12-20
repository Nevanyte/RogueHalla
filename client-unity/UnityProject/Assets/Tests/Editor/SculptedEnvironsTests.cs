using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using Roguehalla.Net.Ui;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedEnvironsTests : ObservedField
    {
        sealed class Warning : ICampAttacked
        {
            public int Slot = -1;
            public bool IsAttacked(int campIndex) => campIndex == Slot;
        }

        readonly Warning _attack = new Warning();
        readonly CampView[] _rows = { new CampView() };

        void Camp(byte zone)
        {
            var map = new MapBlob(28, 23, new byte[28 * 23]).WithPublic(
                new[] { new MapCamp(191, 200, 45, zone) }, null, null, null, null);
            Field("_terrainMap", map);
            Feed("Camps", _rows);
            Draw();
            _attack.Slot = -1;
        }

        void Show(float t, bool cleared, bool calm = false, bool training = false,
            MatchPhase phase = MatchPhase.Active, bool aligned = true)
        {
            _rows[0] = new CampView
            {
                State = (byte)(cleared ? 2 : 0),
                Alive = cleared ? 0u : 1u,
                RespawnAt = cleared ? 9000 : 0
            };
            Brush("Begin", calm, t, 1000d, false, Vector2.zero, Vector2.zero,
                (Func<float, float, bool>)((x, y) => Sight));
            Brush("AmbienceCamps", aligned ? _rows : Array.Empty<CampView>(), (MatchPhase?)phase, training, _attack);
            Brush("End");
        }

        string[] Accents() => Names().Where(n => n.StartsWith("Amb_", StringComparison.Ordinal)).ToArray();

        [Test]
        public void ClearedNeedsTwoConsecutiveVisibleObservationsFromOneViewer()
        {
            Camp(4);
            Show(1, true);
            Assert.IsEmpty(Accents(), "just joined");
            Show(2, false);
            Sight = false;
            Show(3, false);
            Assert.IsEmpty(Figures());
            Sight = true;
            Show(4, true);
            Assert.IsEmpty(Accents(), "came into view already cleared");
            Show(5, false);
            var presenter = Get("_fieldwork");
            presenter.GetType().GetField("Viewer", Hidden).SetValue(presenter, 379u);
            Show(6, true);
            Assert.IsEmpty(Accents(), "changed viewer");
            Show(7, false);
            Show(8, true);
            CollectionAssert.AreEqual(new[] { "Amb_16" }, Accents());
            Show(8.1f, true);
            Assert.AreEqual(1, Accents().Length);
            Show(18, true);
            Assert.IsEmpty(Accents(), "a repeated row never restarts the accent");
        }

        [Test]
        public void NoTransitionFromMissingRowsPlanningTrainingOrReducedMotion()
        {
            Camp(2);
            Show(1, false, training: true);
            Show(1.05f, true);
            Assert.IsEmpty(Accents());
            Show(2, false, phase: MatchPhase.Planning);
            Show(2.05f, true);
            Assert.IsEmpty(Accents());
            Show(3, false);
            Show(3.1f, false, aligned: false);
            Assert.IsEmpty(Figures());
            Show(3.15f, true);
            Assert.IsEmpty(Accents());
            Show(4, false);
            Show(4.05f, true, calm: true);
            Assert.IsEmpty(Accents());
            Show(4.10f, true);
            Assert.IsEmpty(Accents(), "changing motion preference must not replay a clear");
        }

        [Test]
        public void FivePalettesKeepOnlyOneSideFlagAndOneActiveAccent()
        {
            int[] warning = { 3, 47, 36, 14, 25 };
            for (int i = 0; i < 5; i++)
            {
                Camp((byte)(i + 1));
                Show(1, false);
                Assert.IsEmpty(Accents());
                _attack.Slot = 0;
                Show(2, false);
                Assert.AreEqual(3, Figures().Length);
                var stroke = Find("Amb_" + warning[i]);
                Assert.Greater(stroke.transform.rotation.x, 0, "positive terrain pitch");
                Assert.AreEqual(1, Names().Count(m => m.EndsWith(".pennant")));
                Show(2.1f, false, calm: true);
                var still = Find("Amb_" + warning[i]).transform.localToWorldMatrix;
                Show(2.4f, false, calm: true);
                Assert.AreEqual(still, Find("Amb_" + warning[i]).transform.localToWorldMatrix);
                Show(2.5f, true);
                CollectionAssert.AreEqual(new[] { "Amb_" + (warning[i] + 2) }, Accents());
                Assert.AreEqual(2, Figures().Length);
                bool countdown = false;
                for (int j = 1; j < 32; j++)
                {
                    Show(2.5f + j * .1f, true);
                    countdown |= Accents().Contains("Amb_" + (warning[i] + 6));
                    Assert.LessOrEqual(Accents().Length, 1);
                }
                Assert.True(countdown, "countdown " + i);
            }
        }

        static Type InClient(string name) => typeof(RegionRelief).Assembly.GetType("Roguehalla.Client." + name, true);

        [Test]
        public void SameJointFromBothNeighboursAndNoFracturedEdgeAtAnOpening()
        {
            var edges = (Func<int, int, int, int>)Delegate.CreateDelegate(typeof(Func<int, int, int, int>),
                InClient("NaturalSelection").GetMethod("Edges", BindingFlags.Static | BindingFlags.NonPublic));
            int hit = 0;
            for (int y = 0; y < 80; y++)
            for (int x = 0; x < 80; x++)
            {
                int e = edges(x, y, 0);
                if (e != 0) hit++;
                Assert.AreEqual((e >> 1) & 1, (edges(x + 1, y, 0) >> 3) & 1);
                Assert.AreEqual((e >> 2) & 1, edges(x, y + 1, 0) & 1);
                for (int mask = 0; mask < 16; mask++)
                    if ((e & ~mask) != edges(x, y, mask)) Assert.Fail("Joint changed at " + x + ", " + y);
            }
            Assert.That(hit, Is.InRange(1, 6399));
        }

        [Test]
        public void CoreEndsAtMixedMaterialHeightOrDiagonalCut()
        {
            var m = InClient("CoreSelection").GetMethod("IsCore", BindingFlags.Static | BindingFlags.NonPublic);
            var style = Enumerable.Repeat((byte)4, 9).ToArray();
            var rank = Enumerable.Repeat((byte)1, 9).ToArray();
            bool Core(int x, int y, int edges = 0) => (bool)m.Invoke(null, new object[] { x, y, 3, 3, edges, style, rank });
            Assert.IsTrue(Core(1, 1));
            Assert.IsFalse(Core(1, 1, 2));
            Assert.IsFalse(Core(0, 0));
            foreach (var i in new[] { 0, 1, 2, 3, 5, 6, 7, 8 })
            {
                style[i] = 3;
                Assert.IsFalse(Core(1, 1));
                style[i] = 4;
                rank[i] = 2;
                Assert.IsFalse(Core(1, 1));
                rank[i] = 1;
                Assert.IsTrue(Core(1, 1));
            }
        }

        [Test]
        public void RingOfHolesKeepsOneCoreAndItsFourExposedSidesAtEitherHeight()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null || !SystemInfo.supports2DArrayTextures ||
                !SystemInfo.SupportsTextureFormat(TextureFormat.R8)) return;
            foreach (byte tile in new[] { MapBlob.Wall, MapBlob.Low })
            {
                byte[] tiles = new byte[400];
                for (int y = 3; y < 17; y++)
                for (int x = 3; x < 17; x++) tiles[y * 20 + x] = tile;
                var map = new MapBlob(20, 20, tiles, new byte[400],
                    Enumerable.Repeat((byte)4, 400).ToArray(), MapBlob.GroundTerrainMap);
                var root = new GameObject("Broken glacier");
                RegionGround ground = null;
                RegionRelief relief = null;
                try
                {
                    ground = RegionGround.CreateRelief(root.transform, map, 1);
                    relief = RegionRelief.Create(root.transform, map, ground);
                    var cut = map.WithDestroyedTerrain(new uint[] { 190, 209, 211, 230 });
                    var before = relief.Root;
                    Assert.IsTrue(relief.Refresh(cut));
                    Assert.AreEqual(4, relief.OpenCells);
                    Assert.AreSame(before, relief.Root);
                    MeshFilter[] Ledges() => before.GetComponentsInChildren<MeshFilter>().Where(f =>
                        f.sharedMesh.name.StartsWith("Natural/Glacier/RevealCap_") &&
                        f.GetComponent<MeshRenderer>().enabled).ToArray();
                    var lips = Ledges();
                    Assert.AreEqual(16, lips.Length);
                    int aroundCentre = 0;
                    foreach (var f in lips)
                    {
                        var p = f.transform.TransformPoint(new Vector3(.5f, 0, .5f));
                        Assert.AreEqual(tile == MapBlob.Wall ? 1f : .44f / 1.07f, f.transform.localScale.y, .001f);
                        // WorldPoint describes the projected feet. The pitched 3D tile
                        // also has depth, which changes sign when the return is turned.
                        float depth = .5f * Mathf.Sqrt(1 - ArenaView.GroundSquash * ArenaView.GroundSquash);
                        Assert.AreEqual(depth, Mathf.Abs(p.z), .001f);
                        if (Vector2.Distance(p, ArenaView.WorldPoint(10.5f * 32, 10.5f * 32)) < .001f) aroundCentre++;
                    }
                    Assert.AreEqual(4, aroundCentre);
                    int count = relief.RendererCount;
                    Assert.IsTrue(relief.Refresh(cut));
                    Assert.AreEqual(count, relief.RendererCount);
                    Assert.True(relief.Refresh(map));
                    Assert.IsEmpty(Ledges());
                    Assert.IsEmpty(before.GetComponentsInChildren<Collider>());
                    Assert.AreEqual(tile, map.Tiles[210]);
                }
                finally
                {
                    relief?.Dispose();
                    ground?.Dispose();
                    Object.DestroyImmediate(root);
                }
            }
        }
    }
}
