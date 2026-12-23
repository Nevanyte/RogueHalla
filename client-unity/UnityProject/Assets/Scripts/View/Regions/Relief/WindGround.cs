using Roguehalla.Net.Protocol;
using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>What the wind and the plough did to open ground (P-WORLD-DRIFT-1). Not drawn yet.</summary>
    public static class WindGround
    {
        public const int Texels = 4;
        public static int Dir16(int front, RegionId region) => front;
        public static Color32[] Bake(MapBlob map, byte[] region, byte[] codes, float[] built)
        {
            var flat = new Color32[map.W * map.H * Texels * Texels];
            for (int i = 0; i < flat.Length; i++) flat[i] = new Color32(128, 128, 0, 0);
            return flat;
        }
    }
}
