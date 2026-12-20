using UnityEngine;
using UnityEngine.UI;

namespace Roguehalla.Client
{
    /// <summary>Decorative end-of-run ink. All facts and controls remain in MatchHud.</summary>
    internal static class OutcomeInk
    {
        internal static bool Enabled => !Application.isPlaying || Bootstrap.UseSculpture;
        static Sprite _edge;
        static readonly Sprite[] Marks = new Sprite[6];
        static bool _edgeRead, _marksRead;
        static Texture2D _marks;

        static Sprite Edge()
        {
            if (_edgeRead) return _edge;
            _edgeRead = true;
            var t = Resources.Load<Texture2D>("OutcomeInk/Edges");
            if (t == null || t.width != 512 || t.height != 256) return null;
            _edge = Sprite.Create(t, new Rect(0, 0, 512, 256), new Vector2(.5f, .5f),
                400f, 0, SpriteMeshType.FullRect, new Vector4(44, 36, 44, 36));
            _edge.hideFlags = HideFlags.HideAndDontSave;
            return _edge;
        }

        static Sprite Mark(int index)
        {
            if ((uint)index >= Marks.Length) return null;
            if (Marks[index] != null) return Marks[index];
            if (!_marksRead)
            {
                _marksRead = true;
                _marks = Resources.Load<Texture2D>("OutcomeInk/Marks");
                if (_marks != null && (_marks.width != 512 || _marks.height != 256)) _marks = null;
            }
            if (_marks == null) return null;
            int x = index % 4 * 128, y = (1 - index / 4) * 128;
            var sprite = Sprite.Create(_marks, new Rect(x, y, 128, 128), new Vector2(.5f, .5f), 128f);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            Marks[index] = sprite;
            return sprite;
        }

        internal static Image Print(Transform parent, string key, Sprite art, float x, float y, float w, float h)
        {
            var image = HudUi.At(parent, key, x, y, w, h).gameObject.AddComponent<Image>();
            image.preserveAspect = true; image.raycastTarget = false;
            image.sprite = art; image.enabled = art != null;
            return image;
        }

        internal static void Frame(RectTransform rect, Color tint)
        {
            if (!Enabled || rect == null) return;
            var sprite = Edge();
            if (sprite == null) return;
            var image = HudUi.Fill(rect, "__OutcomeEdge", tint);
            image.sprite = sprite; image.type = Image.Type.Sliced; image.raycastTarget = false;
            image.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
        }

        internal static void Panel(RectTransform rect, string key = "screen:plate.profile")
        {
            if (!Enabled || rect == null) return;
            InkHudArt.Frame(rect.GetComponent<Image>(), InkHudArt.Part.Plate);
            var sprite = PaperHallArt.Get(key);
            if (sprite != null)
            {
                var wash = HudUi.Fill(rect, "__OutcomeWash", UiTheme.With(UiTheme.Current.SurfaceHover, .37f));
                wash.sprite = sprite; wash.type = Image.Type.Sliced; wash.raycastTarget = false;
                wash.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
                wash.transform.SetAsFirstSibling();
            }
            Frame(rect, new Color(1, 1, 1, .85f));
        }

        internal static void ResultWash(Image mark, byte outcome)
        {
            if (mark == null || mark.transform.parent == null) return;
            var wash = mark.transform.parent.Find("__OutcomeWash");
            if (wash == null) return;
            string key = outcome == 0 ? "screen:plate.settlement.victory" :
                outcome == 2 ? "screen:plate.settlement.defeat" : "screen:plate.profile";
            var sprite = PaperHallArt.Get(key);
            if (sprite == null) return;
            var image = wash.GetComponent<Image>();
            image.sprite = sprite;
            image.color = outcome == 0 || outcome == 2
                ? new Color(1f, 1f, 1f, .16f) : UiTheme.With(UiTheme.Current.SurfaceHover, .37f);
        }

        internal static Image Symbol(Transform parent, int index, float x, float y, float size)
        {
            if (!Enabled) return null;
            var sprite = Mark(index);
            if (sprite == null) return null;
            var rect = HudUi.At(parent, "__OutcomeMark", x, y, size, size);
            rect.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite; image.preserveAspect = true; image.raycastTarget = false;
            return image;
        }

        internal static void SetMark(Image image, int index)
        {
            if (image == null) return;
            var sprite = Mark(index);
            image.sprite = sprite; image.enabled = sprite != null;
        }

        internal static Image Glyph(Transform parent, string key, float x, float y, float size)
        {
            var sprite = PaperHallArt.Get(key);
            if (sprite == null) return null;
            var rect = HudUi.At(parent, "__ResultGlyph", x, y, size, size);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite; image.preserveAspect = true; image.raycastTarget = false;
            return image;
        }

        internal static void Control(Button button, bool primary)
        {
            if (!Enabled || button == null) return;
            PaperHallArt.Plate(button.targetGraphic as Image, primary ? "paper:button.primary" : "paper:button.normal");
            if (primary) Primary(button);
            Frame(button.transform as RectTransform, new Color(1, 1, 1, primary ? 1f : .45f));
        }

        internal static void Primary(Button button)
        {
            // Keep the type legible through hover, keyboard focus and press.
            var colours = button.colors;
            Color seal = UiTheme.Current.Danger;
            colours.normalColor = seal * new Color(.83f, .39f, .23f);
            colours.highlightedColor = colours.selectedColor = seal * new Color(.98f, .58f, .37f);
            colours.pressedColor = seal * new Color(.61f, .31f, .16f);
            button.colors = colours;
            var label = button.GetComponentInChildren<TMPro.TMP_Text>(true);
            if (label != null) label.color = UiTheme.Current.OutlineLight;
        }

        internal static void Death(RectTransform rect)
        {
            if (!Enabled) return;
            Symbol(rect, 5, 8, 13, 38);
            Symbol(rect, 5, 334, 13, 38);
            Frame(rect, UiTheme.With(UiTheme.Current.Danger, .85f));
        }
    }
}
