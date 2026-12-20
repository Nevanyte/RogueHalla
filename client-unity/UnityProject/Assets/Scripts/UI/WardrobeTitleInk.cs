using UnityEngine;
using UnityEngine.UI;

namespace Roguehalla.Client
{
    /// <summary>Static, decorative title emblems. The catalog name remains the accessible label.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class WardrobeTitleInk : MaskableGraphic
    {
        // Each pair is an authored point on a 16 by 16 paper grid. A bar lifts the brush.
        static readonly string[] Ids =
        {
            "title-rookie", "title-wanderer", "title-gladiator", "title-unbroken",
            "title-bloodied", "title-slayer", "title-reaper", "title-bounty-hunter",
            "title-victor", "title-champion", "title-warlord", "title-rampage",
            "title-veteran", "title-glorious", "title-cycle-breaker", "title-pyre-lord",
            "title-the-judge", "title-rat-king", "title-ice-wall", "title-demon-blood"
        };
        static readonly string[] Strokes =
        {
            "7278AB|76472B5A77|899DEECA88|3273C2", // Rookie
            "146D98BBF414|49687A98", // Wanderer
            "32374A7BAAC7B28487|38676443|88C8|6B6EAEDCE9CA", // Gladiator
            "6949161432528587|797BAECEECEAB797", // Unbroken
            "8F7C37345281B2D5C89C8F", // Bloodied
            "57BDEEDA75|3993|6622|1331", // Slayer
            "317D|4D9DDAE6C88A3A4D|2352", // Reaper
            "284C8ECCE8C4824428|8F8B|F8B8|8185|1858", // Bounty hunter
            "A154373C|542416|381A|3B5E|386A|6467|61B4D7DC|B4E4F6|D8FA|DBBE|D8AA|A4A7", // Victor
            "351C598EB9FCD535|32D2", // Champion
            "314F|4D8ECCFDC9E6A67847|1262", // Warlord
            "135C8E4613|519BCD8451|A2D9FAC4A2", // Rampage
            "2D8EEDD7B48154372D|5886B8", // Veteran
            "8FAAF8A68166186A8F|2E4C|CCEE|2244|C4E2", // Glorious
            "34183C7EAD|154447|DCF8D49263|FBCCC9", // Cycle breaker
            "7133263A577A7FBBB7E9D4A171", // Pyre lord
            "838E|42C2|1B8CFB|3B16563B|B6DBF6B6", // The judge
            "5A4E7C8FACDEBA5A|5A2A184782C7F8EABA|1455|B5F4|6877|97A8", // Rat king
            "132A5C697EAFB9EBF313|5C4663|AF8993|B9C3", // Ice wall
            "586B8CABB8A6856658|8280|8F8E|1C2846|1C4A|2653|FCE8C6|FCCA|E6B3", // Holy
        };
        static readonly string[] Gleams =
        {
            "89CC",
            "41937597",
            "6EAEDC",
            "55BB",
            "575573",
            "77DD",
            "8DCBE7",
            "7889988778",
            "7292",
            "788A988778",
            "5C8CCA",
            "256D|63AB|B4E9",
            "4C8ACC",
            "788A988678",
            "51A967BF",
            "626588A592",
            "163456|B6D4F6",
            "5ABA|7393",
            "2A5C|7EAF|B9EB",
            "788A988778",
        };
        static readonly Color32 Ink = new Color32(16, 22, 35, 255);
        static readonly Color32 Wash = new Color32(38, 54, 67, 240);
        static readonly Color32 Gold = new Color32(214, 172, 98, 255);
        static readonly Color32 Ivory = new Color32(244, 225, 183, 255);
        static readonly Color32 Vermilion = new Color32(220, 78, 54, 255);
        static readonly Color32 Jade = new Color32(97, 185, 168, 255);
        static readonly Color32 Frost = new Color32(136, 193, 220, 255);
        int _index;

        public static int IndexOf(string id)
        {
            if (id == null) return -1;
            for (int i = 0; i < Ids.Length; i++)
                if (string.Equals(Ids[i], id, System.StringComparison.Ordinal)) return i;
            return -1;
        }

        internal static bool Add(RectTransform card, string id)
        {
            int index = IndexOf(id);
            if (card == null || index < 0) return false;
            InkHudArt.Frame(card.GetComponent<Image>(), InkHudArt.Part.Plate);
            var rect = MythicUi.Rect(card, "Title ink emblem", new Vector2(.045f, .68f), new Vector2(.235f, .96f));
            var art = rect.gameObject.AddComponent<WardrobeTitleInk>();
            art._index = index;
            art.raycastTarget = false;
            art.SetVerticesDirty();
            return true;
        }

        internal static void SetType(RectTransform card, Button action)
        {
            // Keep the existing control, labels, listeners and error colours.
            if (action != null)
            {
                var rect = (RectTransform)action.transform;
                rect.anchorMin = new Vector2(.607f, .065f);
                rect.anchorMax = new Vector2(.953f, .315f);
            }
            // Let the native fitter remeasure after grid layout and text-scale changes.
            foreach (var fit in card.GetComponentsInChildren<MythicTextScale>(true))
            {
                var label = fit.GetComponent<TMPro.TMP_Text>();
                if (label == null) continue;
                switch (fit.name)
                {
                    case "ItemName":
                        fit.BaseSize = 22f;
                        label.color = Ivory;
                        break;
                    case "ItemCategory":
                        fit.BaseSize = 12.5f;
                        label.color = Gold;
                        label.characterSpacing = 5;
                        break;
                    case "CatalogDetails":
                        fit.BaseSize = 16.5f;
                        // Each known title has one public catalogue line.
                        label.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
                        label.rectTransform.anchorMin = new Vector2(.045f, .33f);
                        break;
                    case "ItemState":
                        fit.BaseSize = 14f;
                        var box = label.rectTransform;
                        box.anchorMin = new Vector2(.045f, .045f);
                        box.anchorMax = new Vector2(action != null ? .60f : .96f, .327f);
                        break;
                    case "Label" when action != null && fit.transform.IsChildOf(action.transform):
                        fit.BaseSize = 13.5f;
                        break;
                    default: continue;
                }
                fit.FitBox = true;
                fit.MinSize = fit.name == "ItemName" ? 14f : 10.5f;
                fit.Refit();
            }
        }

        Vector2 Point(Rect r, int x, int y)
        {
            float s = Mathf.Min(r.width, r.height) / 18f;
            return r.center + new Vector2(x - 7.5f, y - 7.5f) * s;
        }

        static int Hex(char c) => c <= '9' ? c - '0' : c - 'A' + 10;

        static void Quad(VertexHelper vh, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color32 shade)
        {
            int n = vh.currentVertCount;
            vh.AddVert(a, shade, Vector2.zero); vh.AddVert(b, shade, Vector2.zero);
            vh.AddVert(c, shade, Vector2.zero); vh.AddVert(d, shade, Vector2.zero);
            vh.AddTriangle(n, n + 1, n + 2); vh.AddTriangle(n, n + 2, n + 3);
        }

        static void Brush(VertexHelper vh, Vector2 a, Vector2 b, float width, Color32 shade)
        {
            Vector2 d = b - a;
            if (d.sqrMagnitude < .001f) return;
            Vector2 n = new Vector2(-d.y, d.x).normalized * width;
            // Keep a shoulder at each join. A sharp taper at both ends breaks
            // tiny strokes into floating triangles on the compact cards.
            Vector2 m = a + d * .38f;
            Vector2 tangent = d.normalized * (width * .29f);
            a -= tangent;
            b += tangent;
            Quad(vh, a + n * .63f, m + n, m - n * .83f, a - n * .58f, shade);
            Quad(vh, m + n, b + n * .52f, b - n * .47f, m - n * .83f, shade);
        }

        void Stroke(VertexHelper vh, Rect r, string path, float width, Color32 shade)
        {
            Vector2 prev = default;
            bool have = false;
            for (int i = 0; i < path.Length;)
            {
                if (path[i] == '|') { have = false; i++; continue; }
                if (i + 1 >= path.Length) break;
                Vector2 p = Point(r, Hex(path[i]), Hex(path[i + 1]));
                if (have) Brush(vh, prev, p, width, shade);
                prev = p; have = true; i += 2;
            }
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = rectTransform.rect;
            if (r.width < 2 || r.height < 2 || (uint)_index >= (uint)Strokes.Length) return;
            float s = Mathf.Min(r.width, r.height) / 18f;
            Color32 accent = _index switch
            {
                4 or 11 or 15 => Vermilion,
                2 or 6 or 18 => Frost,
                0 or 1 or 7 or 14 or 19 => Jade,
                _ => Gold
            };
            // Three overlapping ink washes leave the lower corner open for
            // the wardrobe's ownership mark. The frame is a separate layer.
            Brush(vh, Point(r, 0, 6), Point(r, 13, 13), s * 3.75f, Ink);
            Brush(vh, Point(r, 2, 3), Point(r, 14, 9), s * 4.35f, Wash);
            Brush(vh, Point(r, 1, 3), Point(r, 9, 5), s * 1.2f, Ink);
            string path = Strokes[_index];
            Stroke(vh, r, path, s * 1.22f, Ink);
            Stroke(vh, r, path, s * .83f, accent);
            Stroke(vh, r, Gleams[_index], s * .55f, _index == 19 ? Gold : Ivory);
        }
    }
}
