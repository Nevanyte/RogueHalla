using Roguehalla.Net;
using UnityEngine;
using UnityEngine.UI;

namespace Roguehalla.Client
{
    /// <summary>Decorative images occupy a reserved corner or text inset. The native button retains every event.</summary>
    public static partial class PaperHallArt
    {
        internal static Image Badge(RectTransform box)
        {
            var image = box.gameObject.AddComponent<Image>();
            image.raycastTarget = false;
            image.preserveAspect = true;
            image.enabled = false;
            return image;
        }

        internal static Image SpellSlot(RectTransform tile)
        {
            var box = HudUi.Box(tile, "SpellMark", HudAnchor.TopRight, 4f, 3f, 16f, 16f);
            var badge = Badge(box);
            badge.color = UiTheme.Current.TextPrimary;
            return badge;
        }

        internal static void Paint(Image badge, Sprite sprite, Color tint)
        {
            if (badge == null) return;
            if (badge.sprite != sprite) badge.sprite = sprite;
            if (badge.color != tint) badge.color = tint;
            if (badge.enabled != (sprite != null)) badge.enabled = sprite != null;
        }

        internal static void Chest(Image badge, RewardOptionView option)
        {
            if (badge == null) return;
            Sprite sprite = null;
            Color ink = Color.white;
            if (option.Card.HasValue)
                sprite = Card((byte)option.Card.Value);
            else if (option.Boost.HasValue)
            {
                sprite = Boost(option.Boost.Value);
                ink = MythicUi.BoostColor((byte)option.Boost.Value);
            }
            else if (option.KillKey.HasValue)
            {
                sprite = Trophy(option.KillKey.Value);
                ink = UiTheme.Current.Accent;
            }
            if (option.Taken) ink.a *= .46f;
            Paint(badge, sprite, ink);
        }
    }
}
