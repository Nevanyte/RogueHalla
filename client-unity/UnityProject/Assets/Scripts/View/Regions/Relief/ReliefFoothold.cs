using Roguehalla.Net.Protocol;
using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Identifies floor visible behind a projected wall. Never used for movement.</summary>
    public sealed partial class RegionRelief
    {
        Texture2D _footing;
        byte[] _surface;

        void MarkFooting(MapBlob map)
        {
            if (!_footing)
            {
                _footing = Own(new Texture2D(_w, _h, TextureFormat.R8, false, true)
                {
                    name = "Wall and floor ownership", filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp
                });
                _surface = new byte[_w * _h];
                _stone.SetTexture("_Footing", _footing);
            }
            // Half tone protects gate cells, whether locked or open. Gate art has
            // its own presentation path. Black and white distinguish floor and wall.
            for (int k = 0; k < _surface.Length; k++)
                _surface[k] = map.Tiles[k] == MapBlob.Floor ? (byte)0 : (byte)255;
            foreach (int gate in _gateCells) _surface[gate] = 127;
            UpdateField(_footing, _surface);
        }
    }
}
