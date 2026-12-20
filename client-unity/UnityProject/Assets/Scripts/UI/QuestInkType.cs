using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Roguehalla.Client
{
    /// <summary>Reserve a separate header for the server state and enough height for a wrapped giver.</summary>
    internal sealed class QuestInkType
    {
        readonly TMP_Text[] _fixed;

        internal QuestInkType(RectTransform card, TMP_Text title, TMP_Text state)
        {
            var box = title.rectTransform;
            box.anchorMin = new Vector2(.031f, .917f);
            box.anchorMax = new Vector2(.52f, .996f);
            title.textWrappingMode = TextWrappingModes.NoWrap;
            state.alignment = TextAlignmentOptions.MidlineRight;
            var info = state.rectTransform;
            info.anchorMin = new Vector2(.526f, .917f);
            info.anchorMax = new Vector2(.825f, .996f);
            _fixed = card.GetComponentsInChildren<TMP_Text>(true);
            FitHeader();
        }

        // The flow canvas uses reference units. At 640 x 400 the original
        // journal leaves broad margins and its rows shrink to eight pixels.
        // Give the whole dialog more of the window while fitting fewer rows.
        // Use CSS pixels so the layout does not depend on render resolution.
        internal static void FitViewport(RectTransform card, float width, float height)
        {
            if (width <= 0 || height <= 0) return;
            float zoom = Mathf.Clamp(Mathf.Min(1024f / width, 640f / height), 1f, 1.42f);
            if (Mathf.Approximately(card.localScale.x, zoom)) return;
            if (zoom <= 1)
            {
                card.localScale = Vector3.one;
                card.anchorMin = new Vector2(.12f, .12f);
                card.anchorMax = new Vector2(.88f, .915f);
                return;
            }

            float compact = Mathf.InverseLerp(1, 1.42f, zoom);
            var center = new Vector2(.5f, Mathf.Lerp(.5175f, .5f, compact));
            var size = Vector2.Lerp(new Vector2(.76f, .795f), new Vector2(.95f, .94f), compact);
            // Stretch around the centre pivot. Reserve physical margins on
            // all sides for the close button, tabs and scroll indicators.
            var half = size * (.5f / zoom);
            card.anchorMin = center - half;
            card.anchorMax = center + half;
            card.localScale = new Vector3(zoom, zoom, 1);
        }

        internal void FitHeader()
        {
            if (_fixed.Length == 0 || _fixed[0] == null || _fixed[0].fontSizeMin <= 12) return;
            foreach (var label in _fixed) Fit(label);
        }

        static void Fit(TMP_Text label)
        {
            if (label == null || !label.enableAutoSizing || label.fontSizeMin <= 12) return;
            label.fontSizeMin = Mathf.Min(12, label.fontSizeMax);
        }

        internal static void FitRow(LayoutElement box, TMP_Text label)
        {
            Fit(label);
            float wanted = Mathf.Max(84, Mathf.Ceil(label.fontSizeMax * 3f) + 16);
            if (box.preferredHeight != wanted) box.preferredHeight = wanted;
        }
    }
}
