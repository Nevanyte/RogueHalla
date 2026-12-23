using Roguehalla.Net.Protocol;
using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>How far the painted ground lies below the plane the game is played on, in tiles. The plane is the top:
    /// everything is carved down from it, so whatever stands on the plane, every telegraph and every hazard edge keeps its
    /// place on screen. Presentation only: no step, shot or hit reads it. Stub of P-WORLD-DEPTH-1: the ground is flat.</summary>
    public static class GroundDepth
    {
        public const int Texels = WindGround.Texels;
        /// <summary>Depth that one full channel stands for.</summary>
        public const float Deepest = .5f;
        /// <summary>Deepest hollow in ground people walk on.</summary>
        public const float Walked = .25f;
        /// <summary>Level of every standing water, and of ice.</summary>
        public const float Water = .10f, Ice = .13f;
        /// <summary>Tiles to each side of a lava bank that the bank channel tells apart.</summary>
        public const float BankReach = 1.5f;

        /// <summary>Two pictures of the map, <see cref="Texels"/> to a tile.</summary>
        public struct Picture
        {
            /// <summary>r, g: slope east and south for the light, around 128. b: laid down. a: carried off (WindGround).</summary>
            public Color32[] Light;
            /// <summary>r: depth of the ground or the water on it. g: tiles inside (over 128) or outside a lava bank.
            /// b: shadow the hills throw; on sand and snow, the faces that fall away from the sun.
            /// a: in the wetlands the depth of the bed, elsewhere how worked the surface is.</summary>
            public Color32[] Depth;
        }

        /// <summary>Depth in tiles at a texel of <see cref="Picture.Depth"/>.</summary>
        public static float Of(byte channel) => channel * (Deepest / 255f);

        /// <param name="cover">Lava, ice, bog and ember as GroundEdges.Terrain painted them, 4 texels to a tile.</param>
        /// <param name="pits">Light and crevasse, from the same place.</param>
        /// <param name="banks">Shallow pools of the wetlands (GroundEdges.Banks), or null.</param>
        /// <param name="drawn">Heights of the painted sheets: the drawn dunes and drifts are the hills.</param>
        public static Picture Bake(MapBlob map, byte[] region, byte[] codes, float[] built, Color32[] cover, Color32[] pits, Color32[] banks, WashHeights drawn)
        {
            var light = WindGround.Bake(map, region, codes, built);
            return new Picture { Light = light, Depth = new Color32[light.Length] };
        }
    }
}
