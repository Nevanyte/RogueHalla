using UnityEngine;
using UnityEngine.UI;

namespace Roguehalla.Client
{
    /// <summary>Ink for passive surfaces. Existing controls retain their state and input.</summary>
    internal static class NoticeInk
    {
        internal static bool Panel(RectTransform rect)
        {
            if (!Bootstrap.UseSculpture || rect == null) return false;
            var image = rect.GetComponent<Image>();
            if (image == null || InkHudArt.Get(InkHudArt.Part.Plate) == null) return false;
            InkHudArt.Frame(image, InkHudArt.Part.Plate);
            return true;
        }

        internal static bool Small(Image image)
        {
            if (!Bootstrap.UseSculpture || image == null) return false;
            var sprite = InkHudArt.Get(InkHudArt.Part.Trough);
            if (sprite == null) return false;
            image.sprite = sprite;
            image.type = Image.Type.Sliced;
            image.color = Color.white;
            return true;
        }
    }
}
