using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Original painted views of the five sculpted champions.</summary>
    internal static class HubInkPortraits
    {
        static readonly Sprite[] Portraits = new Sprite[5];
        static Texture2D _page;
        static bool _loaded;

        internal static Sprite Get(int faction)
        {
            if ((uint)faction >= Portraits.Length) return null;
            if (!_loaded)
            {
                _loaded = true;
                _page = Resources.Load<Texture2D>("HubInk/Champions");
                if (_page != null && (_page.width != 1024 || _page.height != 512)) _page = null;
            }
            if (_page == null) return null;
            if (Portraits[faction] != null) return Portraits[faction];
            int x = (faction % 4) * 256;
            int y = (1 - faction / 4) * 256;
            var sprite = Sprite.Create(_page, new Rect(x, y, 256, 256), new Vector2(.5f, .5f),
                256f, 0, SpriteMeshType.FullRect);
            sprite.name = "Hub ink / " + faction;
            sprite.hideFlags = HideFlags.HideAndDontSave;
            Portraits[faction] = sprite;
            return sprite;
        }

        // Call only when no guide image still uses these sprites.
        internal static void ReleaseAfterTeardown()
        {
            for (int i = 0; i < Portraits.Length; i++)
            {
                if (Portraits[i] != null)
                {
                    if (Application.isPlaying) Object.Destroy(Portraits[i]);
                    else Object.DestroyImmediate(Portraits[i]);
                }
                Portraits[i] = null;
            }
            if (_page != null) Resources.UnloadAsset(_page);
            _page = null;
            _loaded = false;
        }
    }
}
