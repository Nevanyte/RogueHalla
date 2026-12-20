using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Roguehalla.Client
{
    /// <summary>Fit the counters into the tactical rail while preserving the diagram and its button bounds.</summary>
    internal static class MapFrameInkType
    {
        internal static void Weapon(Button button)
        {
            if (!Bootstrap.UseSculpture) return;
            var icon = button.transform.Find("WeaponIcon") as RectTransform;
            var sign = button.transform.Find("StateMark") as RectTransform;
            var word = button.transform.Find("Label")?.GetComponent<TMP_Text>();
            if (icon == null || sign == null || word == null) return;
            icon.anchorMin = new Vector2(0, .1f);
            icon.anchorMax = new Vector2(0, .9f);
            icon.offsetMin = new Vector2(2, 0);
            icon.offsetMax = new Vector2(17, 0);
            sign.anchorMin = sign.anchorMax = new Vector2(1f, .5f);
            sign.sizeDelta = new Vector2(10f, 22f);
            sign.anchoredPosition = new Vector2(-6f, 0);
            sign.GetComponent<TMP_Text>().fontSize = 13;
            var rect = word.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(17f, 1f);
            rect.offsetMax = new Vector2(-11f, -1f);
            var fit = word.GetComponent<MythicTextScale>();
            if (fit == null) return;
            fit.BaseSize = 12;
            fit.MinSize = 8f;
            fit.FitBox = true;
            fit.Refit();
        }

        internal static float Legend(TMP_Text label, float width, float room, float scale, float hudPixels)
        {
            // The legend's text rect is inset six units on both sides and three at top and bottom.
            var fit = label.GetComponent<MythicTextScale>();
            // Measure at the same minimum we paint. Even a half-point difference
            // can add an entire wrapped line to a weapon description.
            // Use the spare line height at compact resolution. Leave room for
            // the highlighted weapon's longer label and the quest scroll below it.
            float target = hudPixels < 1f ? Mathf.Clamp(11.5f / Mathf.Max(.5f, hudPixels), 12f, 15f) : 12f;
            fit.BaseSize = target;
            fit.FitBox = false;
            fit.Apply(scale);
            var goal = Mathf.Ceil(label.GetPreferredValues(label.text, Mathf.Max(1f, width - 13f), 0f).y) + 10f;
            var height = Mathf.Clamp(goal, 36f, Mathf.Max(36f, room));
            fit.FitBox = true;
            fit.MinSize = 12f;
            return height;
        }
    }
}
