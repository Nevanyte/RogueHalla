using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>The sun shadow of the assembled scenery (P-WORLD-LIGHT-1).</summary>
    public sealed partial class RegionRelief
    {
        /// <summary>Stub (P-WORLD-LIGHT-1): red is sun shadow on the ground, green the height the shadow reaches
        /// divided by <see cref="ShadeTop"/>, blue sky blocked near a foot, alpha the height of the scenery.</summary>
        public Texture SunShade => null;
        /// <summary>Greatest height the picture can hold, in tiles.</summary>
        public const float ShadeTop = 8f;
        /// <summary>Tiles the shadow moves east and south for each tile of height.</summary>
        public static readonly Vector2 SunRay = new Vector2(.85f, .577f);
    }
}
