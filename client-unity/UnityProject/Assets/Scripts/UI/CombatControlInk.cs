using System;
using System.Collections.Generic;
using Roguehalla.Net;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Roguehalla.Client
{
    /// <summary>Painted action-row art. Native controls retain input, state, labels and clocks.</summary>
    internal static class CombatControlInk
    {
        readonly struct Spec
        {
            internal readonly Rect Rect;
            internal readonly Vector4 Border;
            internal Spec(Rect rect, Vector4 border) { Rect = rect; Border = border; }
        }

        static readonly Dictionary<string, Spec> Specs = new Dictionary<string, Spec>(StringComparer.Ordinal)
        {
            { "plate.slot", new Spec(new Rect(6f, 394f, 160f, 112f), new Vector4(12f, 12f, 12f, 12f)) },
            { "plate.tile", new Spec(new Rect(178f, 410f, 96f, 96f), new Vector4(9f, 9f, 9f, 9f)) },
            { "plate.selected", new Spec(new Rect(286f, 394f, 160f, 112f), new Vector4(12f, 12f, 12f, 12f)) },
            { "plate.empty", new Spec(new Rect(458f, 410f, 96f, 96f), new Vector4(9f, 9f, 9f, 9f)) },
            { "plate.swap", new Spec(new Rect(566f, 442f, 48f, 64f), new Vector4(6f, 8f, 6f, 8f)) },
            { "plate.key", new Spec(new Rect(626f, 474f, 64f, 32f), new Vector4(6f, 5f, 6f, 5f)) },
            { "plate.charge", new Spec(new Rect(702f, 482f, 32f, 24f), new Vector4(5f, 5f, 5f, 5f)) },
            { "plate.wish", new Spec(new Rect(854f, 410f, 96f, 96f), new Vector4(9f, 9f, 9f, 9f)) },
            { "icon.Sword", new Spec(new Rect(962f, 458f, 48f, 48f), new Vector4(0f, 0f, 0f, 0f)) },
            { "icon.Bow", new Spec(new Rect(6f, 334f, 48f, 48f), new Vector4(0f, 0f, 0f, 0f)) },
            { "icon.Wand", new Spec(new Rect(66f, 334f, 48f, 48f), new Vector4(0f, 0f, 0f, 0f)) },
            { "icon.Shield", new Spec(new Rect(126f, 334f, 48f, 48f), new Vector4(0f, 0f, 0f, 0f)) },
            { "icon.Axe", new Spec(new Rect(186f, 334f, 48f, 48f), new Vector4(0f, 0f, 0f, 0f)) },
            { "icon.Fists", new Spec(new Rect(246f, 334f, 48f, 48f), new Vector4(0f, 0f, 0f, 0f)) },
            { "icon.Freeze", new Spec(new Rect(306f, 334f, 48f, 48f), new Vector4(0f, 0f, 0f, 0f)) },
            { "icon.Swarm", new Spec(new Rect(366f, 334f, 48f, 48f), new Vector4(0f, 0f, 0f, 0f)) },
            { "icon.Trial", new Spec(new Rect(426f, 334f, 48f, 48f), new Vector4(0f, 0f, 0f, 0f)) },
            { "icon.Blaze", new Spec(new Rect(486f, 334f, 48f, 48f), new Vector4(0f, 0f, 0f, 0f)) },
            { "icon.LastStand", new Spec(new Rect(546f, 334f, 48f, 48f), new Vector4(0f, 0f, 0f, 0f)) },
            { "icon.Wish", new Spec(new Rect(606f, 334f, 48f, 48f), new Vector4(0f, 0f, 0f, 0f)) },
            { "icon.Swap", new Spec(new Rect(666f, 334f, 48f, 48f), new Vector4(0f, 0f, 0f, 0f)) },
            { "icon.Lock", new Spec(new Rect(726f, 334f, 48f, 48f), new Vector4(0f, 0f, 0f, 0f)) },
            { "icon.Charge", new Spec(new Rect(786f, 334f, 48f, 48f), new Vector4(0f, 0f, 0f, 0f)) },
            { "icon.Ready", new Spec(new Rect(846f, 334f, 48f, 48f), new Vector4(0f, 0f, 0f, 0f)) },
            { "icon.Empty", new Spec(new Rect(906f, 334f, 48f, 48f), new Vector4(0f, 0f, 0f, 0f)) },
            { "icon.Potion", new Spec(new Rect(966f, 334f, 48f, 48f), new Vector4(0f, 0f, 0f, 0f)) },
            { "icon.LanternWard", new Spec(new Rect(6f, 274f, 48f, 48f), new Vector4(0f, 0f, 0f, 0f)) },
            { "icon.Bolas", new Spec(new Rect(66f, 274f, 48f, 48f), new Vector4(0f, 0f, 0f, 0f)) },
            { "ink.sweep", new Spec(new Rect(126f, 258f, 64f, 64f), new Vector4(0f, 0f, 0f, 0f)) },
            { "ink.meter", new Spec(new Rect(202f, 314f, 64f, 8f), new Vector4(0f, 0f, 0f, 0f)) },
            { "ink.cast", new Spec(new Rect(278f, 314f, 64f, 8f), new Vector4(0f, 0f, 0f, 0f)) },
        };
        static readonly Dictionary<string, Sprite> Sprites = new Dictionary<string, Sprite>(StringComparer.Ordinal);
        static Texture2D _page;
        static bool _attempted;
        const string Prefix = "CombatControls / ";

        internal static Sprite Get(string key)
        {
            if (!Bootstrap.UseSculpture || key == null || !Specs.TryGetValue(key, out var spec)) return null;
            if (Sprites.TryGetValue(key, out var sprite) && sprite != null) return sprite;
            if (!_attempted)
            {
                _attempted = true;
                _page = Resources.Load<Texture2D>("CombatControls/Atlas");
                if (_page != null && (_page.width != 1024 || _page.height != 512))
                {
                    Resources.UnloadAsset(_page);
                    _page = null;
                }
            }
            if (_page == null) return null;
            sprite = Sprite.Create(_page, spec.Rect, new Vector2(.5f, .5f), 100f, 0,
                SpriteMeshType.FullRect, spec.Border);
            sprite.name = Prefix + key;
            sprite.hideFlags = HideFlags.HideAndDontSave;
            Sprites[key] = sprite;
            return sprite;
        }

        // A non-raycast child supplies the painting. The native graphic and its
        // ColorBlock stay unchanged for theme contracts, tests and input.
        static void Plate(Button button, string key, bool pressable = true)
        {
            if (button == null || Get(key) == null) return;
            var plate = button.GetComponent<CombatControlPlate>();
            if (plate == null) plate = button.gameObject.AddComponent<CombatControlPlate>();
            plate.SetBase(button, key, pressable);
        }

        internal static void Slot(Button button, bool selected)
        {
            Plate(button, selected ? "plate.selected" : "plate.slot");
        }

        internal static void Swap(Button button) { Plate(button, "plate.swap"); }

        internal static void Tile(Button button, bool wish, bool empty)
        {
            Plate(button, empty ? "plate.empty" : wish ? "plate.wish" : "plate.tile", false);
        }

        internal static void Wind(RectTransform root)
        {
            var art = Get("plate.slot");
            if (art == null) return;
            var image = HudUi.Fill(root, "CombatControlPaint", Color.white);
            image.sprite = art;
            image.type = Image.Type.Sliced;
            image.transform.SetAsFirstSibling();
        }

        // The backing is a child behind the native text, with no raycast target.
        internal static Image BackText(TMP_Text text, string key)
        {
            if (text == null || text.transform.parent == null || Get(key) == null) return null;
            var box = (RectTransform)text.transform.parent;
            var image = HudUi.Fill(box, "PaintedBacking", Color.white);
            image.sprite = Get(key);
            image.type = Image.Type.Sliced;
            image.transform.SetAsFirstSibling();
            return image;
        }

        internal static bool IsPainted(Sprite sprite)
        {
            return sprite != null && ((_page != null && sprite.texture == _page) || SpellMarks.Contains(sprite));
        }

        internal static void Icon(Image image, string key, Sprite fallback, Color fallbackTint, float alpha = 1f)
        {
            if (image == null) return;
            var art = Get(key);
            var sprite = art != null ? art : fallback;
            var tint = art != null ? Color.white : fallbackTint;
            tint.a *= alpha;
            if (image.sprite != sprite) image.sprite = sprite;
            if (image.color != tint) image.color = tint;
        }

        internal static string Weapon(WeaponId id)
        {
            switch (id)
            {
                case WeaponId.Sword: return "icon.Sword";
                case WeaponId.Bow: return "icon.Bow";
                case WeaponId.Wand: return "icon.Wand";
                case WeaponId.Shield: return "icon.Shield";
                case WeaponId.Axe: return "icon.Axe";
                case WeaponId.Fists: return "icon.Fists";
                default: return null;
            }
        }

        internal static string Ability(AbilityId id)
        {
            switch (id)
            {
                case AbilityId.Freeze: return "icon.Freeze";
                case AbilityId.Swarm: return "icon.Swarm";
                case AbilityId.Trial: return "icon.Trial";
                case AbilityId.Blaze: return "icon.Blaze";
                case AbilityId.LastStand: return "icon.LastStand";
                default: return "icon.Wish";
            }
        }

        // Quest spell identities use the Award enum, not the board reward enum.
        // Only equipped spell marks belong here. Permanent rewards keep their own plates.
        internal static Sprite QuestSpell(byte award)
        {
            var mark = SpellMarks.Award(award);
            if (mark != null) return mark;
            switch (award)
            {
                case 15: return Get("icon.LanternWard");
                case 19: return Get("icon.Bolas");
                default: return null;
            }
        }

        internal static void FillArt(Image image, string key)
        {
            if (image == null) return;
            var art = Get(key);
            if (art == null) return;
            image.sprite = art;
        }
    }
}
