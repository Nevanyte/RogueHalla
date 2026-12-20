using UnityEngine;
using UnityEngine.UI;

namespace Roguehalla.Client
{
    /// <summary>Decorative state only. Never owns focus, input or account state.</summary>
    public static class WardrobeCardInk
    {
        public static int Mark(bool known, bool owned, bool equipped)
        {
            if (!known) return 0;
            if (owned && equipped) return 3;
            return owned ? 2 : 1;
        }

        internal static void Add(RectTransform card, bool preview, bool known, bool owned, bool equipped)
        {
            if (!HubPaint.Enabled || card == null) return;
            if (preview)
            {
                var frame = HudUi.Box(card, "Portrait ink edge", HudAnchor.TopLeft, 0, 0, 1, 1);
                frame.anchorMin = new Vector2(.045f, .68f);
                frame.anchorMax = new Vector2(.235f, .96f);
                frame.offsetMin = frame.offsetMax = Vector2.zero;
                HubPaint.Edge(frame, .72f);
                foreach (var image in frame.GetComponentsInChildren<Image>(true)) image.raycastTarget = false;
            }
            int mark = Mark(known, owned, equipped);
            if (mark == 0 || !preview) return;
            var seal = HudUi.Box(card, "Ownership ink", HudAnchor.TopLeft, 0, 0, 1, 1);
            seal.anchorMin = new Vector2(.18f, .68f);
            seal.anchorMax = new Vector2(.235f, .77f);
            seal.offsetMin = seal.offsetMax = Vector2.zero;
            var glyph = seal.gameObject.AddComponent<WardrobeSeal>();
            glyph.Mark = mark;
            glyph.color = mark == 3 ? new Color32(220, 83, 61, 255) :
                mark == 2 ? new Color32(220, 190, 126, 255) : new Color32(192, 183, 164, 255);
            glyph.raycastTarget = false;
        }
    }

    /// <summary>Small, font-independent ink marks. Existing card text supplies the meaning.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class WardrobeSeal : MaskableGraphic
    {
        internal int Mark;
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = rectTransform.rect;
            float size = Mathf.Min(r.width, r.height) * .43f;
            Vector2 c = r.center;
            Vector2 P(float x, float y) => c + new Vector2(x, y) * size;
            void Line(Vector2 a, Vector2 b)
            {
                Vector2 d = (b - a).normalized;
                Vector2 n = new Vector2(-d.y, d.x) * size * .105f;
                int i = vh.currentVertCount;
                vh.AddVert(a - n, color, Vector2.zero); vh.AddVert(a + n, color, Vector2.zero);
                vh.AddVert(b + n, color, Vector2.zero); vh.AddVert(b - n, color, Vector2.zero);
                vh.AddTriangle(i, i + 1, i + 2); vh.AddTriangle(i, i + 2, i + 3);
            }
            if (Mark == 3)
            {
                Line(P(-.8f, 0), P(-.2f, -.65f)); Line(P(-.2f, -.65f), P(.9f, .8f));
            }
            else if (Mark == 2)
            {
                Line(P(0, .8f), P(.8f, 0)); Line(P(.8f, 0), P(0, -.8f));
                Line(P(0, -.8f), P(-.8f, 0)); Line(P(-.8f, 0), P(0, .8f));
            }
            else
            {
                for (int i = 0; i < 10; i++)
                {
                    float a = i * Mathf.PI / 5, b = (i + 1) * Mathf.PI / 5;
                    Line(P(Mathf.Cos(a) * .75f, Mathf.Sin(a) * .75f), P(Mathf.Cos(b) * .75f, Mathf.Sin(b) * .75f));
                }
            }
        }
    }

    // Local colour only. The model is rendered into a transparent target over these washes.
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class FittingPaper : MaskableGraphic
    {
        static readonly Color32[] HouseColour =
        {
            new Color32(220, 89, 48, 90), new Color32(147, 107, 188, 91), new Color32(131, 164, 89, 82),
            new Color32(84, 158, 189, 98), new Color32(200, 162, 77, 97)
        };
        float _foot = .5f;
        internal void Plant(float x)
        {
            _foot = Mathf.Clamp(x, .28f, .72f);
            SetVerticesDirty();
        }
        int _house;
        internal void House(int house)
        {
            if (house == _house) return;
            _house = house;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r = rectTransform.rect;
            if (r.width < 2 || r.height < 2) return;
            var ink = new Color32(18, 25, 38, 255);
            var shade = new Color32(36, 52, 66, 255);
            var accent = HouseColour[_house];
            var gold = new Color32(219, 179, 102, 115);
            Vector2 Point(float u, float v) => new Vector2(r.xMin + u * r.width, r.yMin + v * r.height);
            void Strip(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color32 dark, Color32 light)
            {
                int index = vh.currentVertCount;
                vh.AddVert(a, dark, Vector2.zero); vh.AddVert(b, light, Vector2.zero);
                vh.AddVert(c, light, Vector2.zero); vh.AddVert(d, dark, Vector2.zero);
                vh.AddTriangle(index, index + 1, index + 2);
                vh.AddTriangle(index, index + 2, index + 3);
            }
            Strip(Point(0, 0), Point(0, 1), Point(1, 1), Point(1, 0), ink, shade);
            float height = Mathf.Min(r.width * .75f, r.height);
            float radius = height * .444f;
            var centre = Point(.50f, .52f);
            Vector2 Round(float a, float s) => centre + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (s * radius);
            float Fringe(float a) => .921f + .019f * Mathf.Sin(5 * a) + .010f * Mathf.Cos(32 * a) + .005f * Mathf.Cos(55 * a);
            for (int j = 0; j < 108; j++)
            {
                float a = j * Mathf.PI / 54f, b = (j + 1) * Mathf.PI / 54f;
                Strip(centre, Round(a, Fringe(a)), Round(b, Fringe(b)), centre, accent, new Color32(174, 156, 139, 42));
                if (j % 19 < 16 && j < 84)
                {
                    float start = .965f + .022f * Mathf.Sin(j * .168f);
                    float end = .965f + .022f * Mathf.Sin((j + 1) * .168f);
                    Strip(Round(a, start), Round(a, start + .012f), Round(b, end + .01f), Round(b, end), gold, gold);
                }
            }
            for (int i = 0; i < 3; i++)
            {
                float Ridge(float u) => (.57f - .138f * i) - .26f * Mathf.Sin(Mathf.PI * u)
                    + .057f * Mathf.Cos(24 * u + 3 * i) + .016f * Mathf.Cos(76 * u - i) + .009f * Mathf.Sin(138 * u);
                var mist = i == 0 ? new Color32(139, 164, 169, 48) : new Color32(9, 17, 33, 110);
                for (int j = 0; j < 68; j++)
                {
                    float a = j / 68f, b = (j + 1) / 68f;
                    Strip(Point(a, 0), Point(a, Mathf.Max(0, Ridge(a))), Point(b, Mathf.Max(0, Ridge(b))),
                        Point(b, 0), new Color32(20, 31, 41, 15), mist);
                }
            }
            // Flat, tapered strokes keep the soles grounded through a change of heading.
            for (int i = 0; i < 7; i++)
            {
                float x = .5f + (_foot - .50f + .023f * Mathf.Sin(i * 4)) * height / (.75f * r.width);
                float width = (.145f + .12f * Mathf.Sin(.4f * i)) * height / r.width;
                float h = .5f + (-.440f + i * .009f) * height / r.height;
                var pigment = new Color32(5, 11, 22, 134);
                Strip(Point(x - width, h), Point(x, h + .015f), Point(x + width, h + .002f),
                    Point(x + .008f, h - .01f), pigment, pigment);
            }
        }
    }
}
