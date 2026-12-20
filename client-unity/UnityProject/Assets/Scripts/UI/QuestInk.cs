using Roguehalla.Net;
using UnityEngine;
using UnityEngine.UI;

namespace Roguehalla.Client
{
    /// <summary>Quest decoration only. Existing controls and server facts own all interaction and state.</summary>
    internal static class QuestInk
    {
        internal static bool Enabled => Bootstrap.UseSculpture;
        internal static Color Objective => Enabled ? (Color)new Color32(244, 226, 192, 255) : UiTheme.Current.TextPrimary;
        internal static Color Reward => Enabled ? (Color)new Color32(238, 188, 102, 255) : UiTheme.Current.Accent;
        internal static Color Quiet => new Color32(194, 190, 184, 255);
        internal static Color Progress => Enabled ? (Color)new Color32(130, 214, 199, 255) : UiTheme.Current.Success;

        // The same dark stop, gold ring and light diamond appear on both maps.
        internal static RectTransform Compass(Transform parent, float x, float y)
        {
            var mark = HudUi.At(parent, "QuestPin", x, y, 16, 16);
            var ring = HudUi.Fill(mark, "Ring", Reward);
            ring.sprite = MapGlyphs.Sprite(MapGlyph.Ring);
            var diamond = HudUi.Fill(mark, "Point", Progress);
            diamond.sprite = MapGlyphs.Sprite(MapGlyph.Diamond);
            diamond.rectTransform.localScale = Vector3.one * .6f;
            return mark;
        }

        static Sprite _edge, _seal;
        static bool _readEdge, _readSeal;
        static Sprite Art(bool seal)
        {
            if (seal ? _readSeal : _readEdge) return seal ? _seal : _edge;
            if (seal) _readSeal = true; else _readEdge = true;
            var texture = Resources.Load<Texture2D>(seal ? "QuestInk/Seal" : "QuestInk/Edges");
            if (texture == null || texture.width != (seal ? 64 : 512) || texture.height != (seal ? 64 : 256)) return null;
            var sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height),
                new Vector2(.5f, .5f), 400f, 0, SpriteMeshType.FullRect,
                seal ? Vector4.zero : new Vector4(44, 36, 44, 36));
            sprite.name = seal ? "Quest selection seal" : "Quest dry-gold edge";
            sprite.hideFlags = HideFlags.HideAndDontSave;
            if (seal) _seal = sprite; else _edge = sprite;
            return sprite;
        }

        internal static bool Frame(RectTransform rect, float strength)
        {
            if (!Enabled || rect == null) return false;
            var sprite = Art(false);
            if (sprite == null) return false;
            var child = rect.Find("__QuestEdge");
            var image = child == null ? HudUi.Fill(rect, "__QuestEdge", Color.white) : child.GetComponent<Image>();
            if (image == null) return false;
            if (child == null) image.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            image.sprite = sprite; image.type = Image.Type.Sliced; image.raycastTarget = false;
            image.color = new Color(1, 1, 1, Mathf.Clamp01(strength));
            image.transform.SetAsLastSibling();
            HudUi.SetFrame(rect, Color.clear);
            return true;
        }

        internal static void Panel(RectTransform rect, string key)
        {
            if (!Enabled || rect == null) return;
            var sprite = PaperHallArt.Get(key);
            if (sprite != null)
            {
                var image = HudUi.Fill(rect, "__QuestWash", Color.white);
                image.sprite = sprite; image.type = Image.Type.Sliced; image.raycastTarget = false;
                image.color = new Color(.13f, .19f, .29f, .98f);
                image.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
                image.transform.SetAsFirstSibling();
            }
            Frame(rect, .9f);
        }

        internal static void Control(Button button, bool primary = false)
        {
            if (!Enabled || button == null) return;
            // The native controls already tint their target. Keep a single fill under each mark.
            if (primary)
            {
                var colors = button.colors;
                colors.normalColor = new Color32(126, 42, 32, 255);
                colors.highlightedColor = colors.selectedColor = new Color32(153, 55, 36, 255);
                colors.pressedColor = new Color32(98, 34, 29, 255);
                colors.disabledColor = UiTheme.Current.SurfaceDisabled;
                button.colors = colors;
                var title = button.GetComponentInChildren<TMPro.TMP_Text>(true);
                if (title != null) title.color = Objective;
            }
            Frame(button.transform as RectTransform, primary ? 1f : .48f);
        }

        // The fixed-width offer action leaves a clear corner beside its caption.
        internal static void AcceptSeal(Button button)
        {
            if (!Enabled || button == null) return;
            var sprite = Art(true);
            if (sprite == null) return;
            var rect = HudUi.Box(button.transform, "__AcceptSeal", HudAnchor.TopRight, 3, 3, 12, 12);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite; image.preserveAspect = true; image.raycastTarget = false;
        }

        internal static void Row(Button button, bool selected)
        {
            if (!Enabled || button == null) return;
            var rect = button.transform as RectTransform;
            Frame(rect, selected ? 1f : .32f);
            var child = rect.Find("__QuestSeal");
            if (!selected) { if (child != null) child.gameObject.SetActive(false); return; }
            var sprite = Art(true);
            if (sprite == null) return;
            Image image;
            if (child == null)
            {
                var mark = HudUi.At(rect, "__QuestSeal", 2, 4, 16, 16);
                mark.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
                image = mark.gameObject.AddComponent<Image>();
            }
            else image = child.GetComponent<Image>();
            if (image == null) return;
            image.sprite = sprite; image.preserveAspect = true; image.raycastTarget = false;
            image.gameObject.SetActive(true);
        }

        internal static Sprite FactionSeal(int faction)
        {
            if (!Enabled) return null;
            switch (faction)
            {
                case 0: return PaperHallArt.Get("G.eldra.faction.seal");
                case 1: return PaperHallArt.Get("G.varr.faction.seal");
                case 2: return PaperHallArt.Get("G.moss.faction.seal");
                case 3: return PaperHallArt.Get("G.torven.faction.seal");
                case 4: return PaperHallArt.Get("G.solvi.faction.seal");
                default: return null;
            }
        }

        internal static void Mark(Transform parent, string name, Sprite sprite, float x, float y, float size)
        {
            if (!Enabled || sprite == null) return;
            var rect = HudUi.At(parent, name, x, y, size, size);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite; image.preserveAspect = true; image.raycastTarget = false;
        }
    }
}
