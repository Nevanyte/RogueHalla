using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Roguehalla.Client
{
    /// <summary>Room for the localized offer heading, owner figures and the catalog at the current text setting.</summary>
    internal sealed class LedgerInkType
    {
        // Cache only fixed labels once, before variable trader rows are created.
        readonly TMP_Text[] _labels;

        internal LedgerInkType(RectTransform panel)
        {
            _labels = panel.GetComponentsInChildren<TMP_Text>(true);
            Fit();
        }

        internal void Fit()
        {
            // Global scale application raises every lower bound together, even in a closed drawer.
            if (_labels.Length == 0 || _labels[0] == null || _labels[0].fontSizeMin <= 12) return;
            foreach (var text in _labels)
                if (text != null && text.enableAutoSizing)
                    text.fontSizeMin = Mathf.Min(12f, text.fontSizeMax);
        }

        internal static void Grid(GridLayoutGroup grid, float width, float scale)
        {
            float available = width - grid.padding.horizontal - 4;
            int columns = scale > 1.15f || available < 680 ? 1 : 2;
            float cell = (available - grid.spacing.x * (columns - 1)) / columns;
            var size = new Vector2(Mathf.Max(152, cell), Mathf.Ceil(260 * Mathf.Max(1f, scale)));
            if (grid.constraintCount != columns) grid.constraintCount = columns;
            if (grid.cellSize != size) grid.cellSize = size;
        }

        internal static void PlaceCard(RectTransform card)
        {
            // The ink stays above the description. A selected card can show long tags and a three-digit stack.
            void Bounds(string key, float left, float low, float right, float high)
            {
                var rect = (RectTransform)card.Find(key);
                rect.anchorMin = new Vector2(left, low);
                rect.anchorMax = new Vector2(right, high);
            }
            Bounds("CardGlyph", .025f, .73f, .245f, .98f);
            Bounds("CardTitle", .26f, .73f, .97f, .98f);
            Bounds("CardDescription", .03f, .22f, .97f, .72f);
            Bounds("CardTags", .03f, .015f, .765f, .22f);
            Bounds("OwnedCount", .77f, .015f, .98f, .22f);
        }
    }
}
