using UnityEngine;
using UnityEngine.UI;

namespace Roguehalla.Client
{
    /// <summary>Small painted masks for existing HUD signals. Colours, timing and positions remain native.</summary>
    internal static class UrgencyInk
    {
        internal static bool Enabled => Bootstrap.UseSculpture;
        static readonly Texture2D[] Textures = new Texture2D[4];
        static readonly bool[] Read = new bool[4];
        static readonly Sprite[] Sprites = new Sprite[2];
        static readonly string[] Names = { "Rim", "Tone", "Edge", "Hurt" };
        static readonly int[] Widths = { 256, 64, 64, 256 }, Heights = { 64, 64, 64, 256 };

        static Texture2D Texture(int index)
        {
            if (!Enabled) return null;
            if (Read[index]) return Textures[index];
            Read[index] = true;
            var texture = Resources.Load<Texture2D>("UrgencyInk/" + Names[index]);
            if (texture != null && texture.width == Widths[index] && texture.height == Heights[index]) Textures[index] = texture;
            return Textures[index];
        }

        static Sprite SpriteAt(int slot)
        {
            if (Sprites[slot] != null) return Sprites[slot];
            int index = slot == 0 ? 0 : 2;
            var texture = Texture(index);
            if (texture == null) return null;
            var rect = new Rect(0, 0, texture.width, texture.height);
            var sprite = Sprite.Create(texture, rect, new Vector2(.5f, .5f), 400f, 0, SpriteMeshType.FullRect,
                slot == 0 ? new Vector4(14, 12, 14, 12) : Vector4.zero);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            Sprites[slot] = sprite;
            return sprite;
        }

        // The four strips share one texture page.
        static readonly Sprite[] Tones = new Sprite[4];
        internal static void Mark(Image image, int tone)
        {
            if (!Enabled || image == null || tone < 0 || tone >= Tones.Length) return;
            if (Tones[tone] == null)
            {
                var texture = Texture(1);
                if (texture == null) return;
                var sprite = Sprite.Create(texture, new Rect(tone * 16, 0, 16, 64), new Vector2(.5f, .5f), 100f);
                sprite.hideFlags = HideFlags.HideAndDontSave;
                Tones[tone] = sprite;
            }
            if (image.sprite != Tones[tone]) image.sprite = Tones[tone];
            if (image.type != Image.Type.Simple) image.type = Image.Type.Simple;
        }

        internal static void Trim(RectTransform rect, Image surface = null)
        {
            if (!Enabled || rect == null) return;
            var rim = SpriteAt(0);
            if (rim == null) return;
            if (surface != null) PaperHallArt.Plate(surface, "paper:plate.hud");
            // Retain the native hierarchy while replacing the regular gloss and outline.
            foreach (string name in new[] { "Frame", "Gloss" })
            {
                var child = rect.Find(name);
                var graphic = child != null ? child.GetComponent<Image>() : null;
                if (graphic != null) graphic.enabled = false;
            }
            var edge = HudUi.Fill(rect, "__UrgencyRim", new Color(1, 1, 1, .62f));
            edge.sprite = rim; edge.type = Image.Type.Sliced; edge.raycastTarget = false;
        }

        internal static void Accent(RectTransform rect, int tone, Color colour)
        {
            if (!Enabled || rect == null || Texture(1) == null) return;
            var child = rect.Find("__UrgencyAccent");
            Image image;
            if (child == null)
            {
                var mark = HudUi.At(rect, "__UrgencyAccent", 5, 5, 5, 16);
                image = mark.gameObject.AddComponent<Image>(); image.raycastTarget = false;
            }
            else image = child.GetComponent<Image>();
            if (image == null) return;
            Mark(image, tone); image.color = colour;
        }

        internal static Sprite EdgeGlow() => Enabled ? SpriteAt(1) : null;
        internal static Texture2D Hurt() => Texture(3);
    }
}
