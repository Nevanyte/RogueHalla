using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Point-specific stamps use the free top row of the batch. The 12 public shapes stay stable.</summary>
    internal enum MapStamp { Parcel = 12, Smuggler, Fort, Shrine }

    internal static class HubMapInk
    {
        static Texture2D _texture;
        static bool _attempted;

        public static Texture2D Texture
        {
            get
            {
                if (!Bootstrap.UseSculpture) return null;
                if (_attempted) return _texture;
                _attempted = true;
                var texture = Resources.Load<Texture2D>("HubMapInk/MapBatch");
                if (texture == null) return null;
                if (texture.width != MapGlyphs.AtlasSize || texture.height != MapGlyphs.AtlasSize)
                {
                    Resources.UnloadAsset(texture);
                    return null;
                }
                return _texture = texture;
            }
        }

        public static Rect Uv(MapStamp stamp)
        {
            if (Texture != null) return MapGlyphs.CellUv((int)stamp);
            switch (stamp)
            {
                case MapStamp.Fort: return MapGlyphs.Uv(MapGlyph.Plus);
                case MapStamp.Shrine: return MapGlyphs.Uv(MapGlyph.DiamondRing);
                default: return MapGlyphs.Uv(MapGlyph.Square);
            }
        }
    }
}
