using Roguehalla.Net.Protocol;
using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Pack the painted stream's downhill direction, depth and speed once per room.
    /// A byte texture avoids a half-float sampling requirement on mobile browsers.</summary>
    internal sealed partial class StormBoundCurrent
    {
        internal static Texture2D ReliefMap(MapBlob map, PlagueGround swamp, byte[] codes, out Vector4 bounds)
        {
            bounds = new Vector4(1f / map.W, 1f / map.H, -4096, -4096);
            foreach (var anchor in map.Anchors ?? System.Array.Empty<MapAnchor>())
            {
                if (anchor.Kind != MapBlob.AnchorKindVolcano || anchor.Zone != (byte)RegionId.Fire) continue;
                bounds.z = anchor.Centre.X + .5f;
                bounds.w = anchor.Centre.Y + .5f;
                break;
            }
            var field = Trace(map, swamp, codes, true);
            if (!System.Array.Exists(field._wet, w => w != 0)) return null;
            var pixels = new Color32[field._wet.Length];
            for (int i = 0; i < pixels.Length; i++)
            {
                var v = field._tangent[i];
                var flow = field._field[i];
                // Do not blend absolute positions from disconnected tributaries.
                // Bilinear sampling of velocity slows the flow naturally at bends.
                pixels[i] = new Color32((byte)(128 + Mathf.RoundToInt(127 * v.x)),
                    (byte)(128 + Mathf.RoundToInt(127 * v.y)),
                    (byte)Mathf.RoundToInt(255 * Mathf.Clamp01(flow.b * .25f)),
                    (byte)Mathf.RoundToInt(255 * Mathf.Clamp01(flow.a)));
            }
            var tex = new Texture2D(map.W, map.H, TextureFormat.RGBA32, false, true)
            {
                name = "Water and magma currents",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            tex.SetPixelData(pixels, 0);
            tex.Apply(false, true);
            return tex;
        }
    }
}
