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
