using Roguehalla.Net.Ui;
using TMPro;
using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Fits the quest action caption beside its key and the nearby pickup button.</summary>
    public sealed partial class MatchHud
    {
        // TMP wraps at the supplied width before adding its margins to the
        // preferred width. Counting the key as a margin can make a two-line
        // caption shrink to one. Fit the full label uniformly into the space
        // beside the key, keeping the button and its hit area unchanged.
        void FitQuestCaption()
        {
            var label = _questActionCaption;
            var rect = label.rectTransform;
            bool key = _questInteractKey.gameObject.activeSelf;
            float left = key ? _questInteractKey.sizeDelta.x + 9f : 0f;
            float right = key ? 3f : 0f;
            float scale = _promptPair ? 1f - (left + right) / HudRegions.PromptPairWidth : 1f;
            float extra = PromptExtraHeight(HudRegions.PairScale(_promptPairScale));
            float height = HudRegions.PromptHeight + extra;
            rect.localScale = new Vector3(scale, scale, 1f);
            rect.anchoredPosition = _promptPair ? new Vector2((left - right) * .5f, 0) : Vector2.zero;
            // Keep the original HudUi.Label spacing and key inset when alone.
            label.margin = !_promptPair && key ? new Vector4(left, 0, 4, 0) : Vector4.zero;
            bool tight = _promptPair && extra < 12f;
            float padding = !_promptPair ? 14f : tight ? 3f : 0f;
            rect.sizeDelta = new Vector2(0, (height + padding) / scale - height);
            label.lineSpacing = tight ? -15f : 0f;
            label.textWrappingMode = extra > 0 ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            var fit = label.GetComponent<MythicTextScale>();
            fit.BaseSize = (_promptPair ? 17f : 14f) / scale;
            fit.Refit();
        }

        float PromptExtraHeight(float scale)
        {
            if (!_promptPair) return scale < .85f ? 22f : 0f;
            float available = HudRegions.FeedbackBottom - 4f - HudRegions.PromptLone(scale).Y;
            return Mathf.Clamp(available / scale - HudRegions.PromptHeight, 0, 22f);
        }
    }
}
