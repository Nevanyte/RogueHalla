using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using UnityEngine;

namespace Roguehalla.Client.Tests
{
    public sealed class SculptedThresholdOracleTests
    {
        const BindingFlags Hidden = BindingFlags.NonPublic | BindingFlags.Instance;
        const int N = 48;
        internal static MapBlob Plan(bool valid = true)
        {
            var plan = (string[])typeof(RegionRelief).GetField("GrandArena",
                BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
            var tiles = new byte[N * N];
            var rows = new MapGate[4];
            for (int y = 0; y < plan.Length; y++)
            for (int x = 0; x < plan.Length; x++)
                if (plan[y][x] == '#') tiles[(6 + y) * N + 6 + x] = MapBlob.Wall;
            for (int side = 0; side < rows.Length; side++)
            {
                var cells = new MapTile[4];
                for (int k = 0; k < 4; k++)
                {
                    int x = side == 1 ? 41 : side == 3 ? 6 : 22 + k;
                    int y = side == 0 ? 6 : side == 2 ? 41 : 22 + k;
                    if (!valid && side == 1 && k == 0) x--;
                    cells[k] = new MapTile((ushort)x, (ushort)y);
                }
                rows[side] = new MapGate((byte)side, cells);
            }
            var map = new MapBlob(N, N, tiles, new byte[N * N],
                Enumerable.Repeat((byte)RegionId.Coliseum, N * N).ToArray(), MapBlob.GroundTerrainMap);
            return map.WithPublic(null, new MapColiseum(6, 6, 36, 36, rows), null, null, null);
        }

        // Load only the arena pass. No GPU, render camera or scene-wide material is needed.
        internal static RegionRelief Build(MapBlob map)
        {
            var scene = new RegionRelief();
            var type = typeof(RegionRelief);
            void Set(string key, object value) => type.GetField(key, Hidden).SetValue(scene, value);
            try
            {
                type.GetProperty("Root").SetValue(scene, new GameObject("Public gate study"));
                Set("_w", N); Set("_h", N); Set("_map", map);
                Set("_shade", new byte[9 * N * N]); Set("_fitted", new bool[N * N]);
                type.GetMethod("ReadLibrary", Hidden).Invoke(scene, null);
                type.GetMethod("FitArena", Hidden).Invoke(scene, null);
                type.GetMethod("CloseLibrary", Hidden).Invoke(scene, null);
                return scene;
            }
            catch { scene.Dispose(); throw; }
        }

        [TestCase("E")]
        [TestCase("W")]
        public void EdgeOnKeystonesLeaveTheOpenPassageVisible(string side)
        {
            using var scene = Build(Plan());
            Assert.IsTrue(scene.HasArena);
            string key = "Grand/Gate_" + side;
            var shown = scene.Root.GetComponentsInChildren<MeshRenderer>().Where(r => r.enabled)
                .Select(r => r.name).ToList();
            Assert.Contains(key + "_Piers", shown);
            Assert.Contains(key + "_Dressing", shown);
            Assert.Contains(key + "_Leaves", shown);
            Assert.False(shown.Contains(key + "_Roof") || shown.Contains(key + "_Arch"),
                "A full side span blocks the four open tiles from the gameplay camera.");
        }
    }
}

