using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Roguehalla.Client
{
    /// <summary>Decorative paper and ink for standalone guidance panels. Native controls own all input.</summary>
    internal static class GuidanceInk
    {
        internal static bool Enabled => !Application.isPlaying || Bootstrap.UseSculpture;
        static readonly Sprite[] Art = new Sprite[3];
        static readonly bool[] Read = new bool[3];

        static Sprite Load(int index)
        {
            if (Read[index]) return Art[index];
            Read[index] = true;
            string[] names = { "Edges", "Tab", "Arrow" };
            int[] widths = { 512, 256, 64 }, heights = { 256, 32, 64 };
            var texture = Resources.Load<Texture2D>("GuidanceInk/" + names[index]);
            if (texture == null || texture.width != widths[index] || texture.height != heights[index]) return null;
            var border = index == 0 ? new Vector4(44, 36, 44, 36) : Vector4.zero;
            var sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height),
                new Vector2(.5f, .5f), 400f, 0, SpriteMeshType.FullRect, border);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            Art[index] = sprite;
            return sprite;
        }

        static void Edge(RectTransform rect)
        {
            var sprite = Load(0);
            if (rect == null || sprite == null || rect.Find("__GuidanceEdge") != null) return;
            var edge = HudUi.Fill(rect, "__GuidanceEdge", new Color(1, 1, 1, .7f));
            edge.sprite = sprite; edge.type = Image.Type.Sliced; edge.raycastTarget = false;
            edge.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
        }

        internal static void Panel(RectTransform rect)
        {
            if (!Enabled || rect == null) return;
            InkHudArt.Frame(rect.GetComponent<Image>(), InkHudArt.Part.Plate);
            var sprite = PaperHallArt.Get("screen:plate.profile");
            if (sprite != null)
            {
                var wash = HudUi.Fill(rect, "__GuidanceWash", UiTheme.With(UiTheme.Current.SurfaceHover, .37f));
                wash.sprite = sprite; wash.type = Image.Type.Sliced; wash.raycastTarget = false;
                wash.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
                wash.transform.SetAsFirstSibling();
            }
            Edge(rect);
        }

        internal static void Control(Button button, bool primary = false)
        {
            if (!Enabled || button == null) return;
            PaperHallArt.Plate(button.targetGraphic as Image, primary ? "paper:button.primary" : "paper:button.normal");
            if (primary) OutcomeInk.Primary(button);
            Edge(button.transform as RectTransform);
        }

        internal static void Availability(Button button)
        {
            if (!Enabled || button == null) return;
            var edge = button.transform.Find("__GuidanceEdge");
            if (edge != null)
            {
                var image = edge.GetComponent<Image>();
                float alpha = button.interactable ? .7f : .22f;
                if (image != null && !Mathf.Approximately(image.color.a, alpha)) image.color = new Color(1, 1, 1, alpha);
            }
            var label = button.GetComponentInChildren<TMP_Text>();
            if (label != null)
            {
                var color = label.color;
                float alpha = button.interactable ? 1f : .55f;
                if (!Mathf.Approximately(color.a, alpha)) { color.a = alpha; label.color = color; }
            }
        }

        // The brush is independent of the button's native colour block and focus state.
        internal static void Tab(Button button, bool selected)
        {
            if (!Enabled || button == null) return;
            PaperHallArt.Plate(button.targetGraphic as Image, selected ? "paper:button.tab" : "paper:button.normal");
            var rect = button.transform as RectTransform;
            var existing = rect.Find("__GuidanceTab");
            if (existing != null) { existing.gameObject.SetActive(selected); return; }
            var sprite = Load(1);
            if (!selected || sprite == null) return;
            var mark = MythicUi.Rect(rect, "__GuidanceTab", new Vector2(.12f, 0), new Vector2(.88f, 0),
                new Vector2(0, 1), new Vector2(0, 5));
            var image = mark.gameObject.AddComponent<Image>();
            image.sprite = sprite; image.raycastTarget = false;
        }

        internal static void Section(RectTransform row)
        {
            if (!Enabled || row == null) return;
            var sprite = Load(1);
            if (sprite == null) return;
            var mark = MythicUi.Rect(row, "__GuidanceSection", new Vector2(.75f, 0), Vector2.right,
                new Vector2(0, 3), new Vector2(0, 7));
            var image = mark.gameObject.AddComponent<Image>();
            image.sprite = sprite; image.raycastTarget = false;
            image.color = new Color(1, 1, 1, .8f);
        }

        internal static Sprite Arrow() => Enabled ? Load(2) : null;
    }
}
