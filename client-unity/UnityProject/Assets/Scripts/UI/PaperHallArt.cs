using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Roguehalla.Client
{
    /// <summary>Lazy, bounded access to the painted UI pages. Call on Unity's main thread.</summary>
    public static partial class PaperHallArt
    {
        const long Budget = 72L * 1024 * 1024;
        static readonly Texture2D[] Textures = new Texture2D[PaperHallIndex.Pages.Length];
        static readonly bool[] Failed = new bool[PaperHallIndex.Pages.Length];
        static readonly Dictionary<string, Sprite> Colour = new Dictionary<string, Sprite>(StringComparer.Ordinal);
        static readonly Dictionary<string, Sprite> Neutral = new Dictionary<string, Sprite>(StringComparer.Ordinal);
        static long _resident;

        public static Sprite Get(string key, bool neutral = false)
        {
            if (key == null || !PaperHallIndex.Sprites.TryGetValue(key, out var entry)) return null;
            var cache = neutral ? Neutral : Colour;
            if (cache.TryGetValue(key, out var found) && found != null) return found;
            int page = neutral ? entry.neutral : entry.page;
            if (page < 0) return null;
            var texture = Textures[page];
            if (texture == null)
            {
                if (Failed[page]) return null;
                var spec = PaperHallIndex.Pages[page];
                long bytes = (long)spec.w * spec.h * 4;
                if (_resident + bytes > Budget) { Failed[page] = true; return null; }
                texture = Resources.Load<Texture2D>(spec.path);
                if (texture == null || texture.width != spec.w || texture.height != spec.h)
                {
                    if (texture != null) Resources.UnloadAsset(texture);
                    Failed[page] = true;
                    return null;
                }
                Textures[page] = texture;
                _resident += bytes;
            }
            var sprite = Sprite.Create(texture, entry.rect, entry.pivot, entry.ppu, 0,
                SpriteMeshType.FullRect, entry.border);
            sprite.name = "Paper Hall / " + key;
            sprite.hideFlags = HideFlags.HideAndDontSave;
            cache[key] = sprite;
            return sprite;
        }

        /// <summary>Replace only a panel's sprite. Existing button colours, hit targets and layout remain owned by the caller.</summary>
        public static bool Plate(Image image, string key)
        {
            if (image == null) return false;
            var sprite = Get(key, true);
            if (sprite == null) return false;
            image.sprite = sprite;
            image.type = Image.Type.Sliced;
            return true;
        }

        /// <summary>Use the full-colour card painting in an existing decorative glyph image.</summary>
        public static bool CardImage(Image image, int card)
        {
            if (image == null) return false;
            var sprite = Card(card);
            if (sprite == null) return false;
            image.sprite = sprite;
            var colour = image.color;
            colour.r = colour.g = colour.b = 1f;
            image.color = colour;
            return true;
        }

        static void ReleaseSprite(Sprite sprite)
        {
            if (sprite == null) return;
            if (Application.isPlaying) UnityEngine.Object.Destroy(sprite);
            else UnityEngine.Object.DestroyImmediate(sprite);
        }

        // Call only after both UI and world renderers using these pages have been destroyed.
        public static void ReleaseAfterUiTeardown()
        {
            MatchInkArt.ReleaseAfterSceneTeardown();
            foreach (var sprite in Colour.Values) ReleaseSprite(sprite);
            foreach (var sprite in Neutral.Values) ReleaseSprite(sprite);
            Colour.Clear(); Neutral.Clear();
            for (int i = 0; i < Textures.Length; i++)
            {
                if (Textures[i] != null) Resources.UnloadAsset(Textures[i]);
                Textures[i] = null; Failed[i] = false;
            }
            _resident = 0;
        }
    }
}
