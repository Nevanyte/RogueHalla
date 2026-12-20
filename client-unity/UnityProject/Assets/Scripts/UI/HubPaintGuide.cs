using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Roguehalla.Client
{
    /// <summary>Size the guide's scrolling rows to their actual text. Fixed controls keep their original targets.</summary>
    internal static class HubPaintGuide
    {
        static float Lines(TMP_Text label, float width)
        {
            if (label == null) return 0;
            float want = label.fontSizeMax;
            bool auto = label.enableAutoSizing;
            label.enableAutoSizing = false;
            label.fontSize = want;
            var size = label.GetPreferredValues(label.text, Mathf.Max(width - 4, 20), 0f);
            label.enableAutoSizing = auto;
            return Mathf.Ceil(size.y) + 6;
        }

        static void FitCard(RectTransform card)
        {
            var head = (RectTransform)card.Find("Head");
            var title = (RectTransform)card.Find("Title");
            var description = (RectTransform)card.Find("Description");
            float width = card.rect.width - 24;
            float top = head == null ? Lines(title.GetComponent<TMP_Text>(), width)
                : Mathf.Max(94, Lines(head.Find("Title").GetComponent<TMP_Text>(), width - 100));
            float body = Lines(description.GetComponent<TMP_Text>(), width);
            HubPaint.Height(head ? head : title, top);
            HubPaint.Height(description, body);
            HubPaint.Height(card, top + body + 22);
        }

        // Keep full-sized controls. Only the spacing between the upper and lower pairs
        // needs to contract on a short viewport or when the introduction wraps.
        static void FitWheel(RectTransform row)
        {
            var art = row.Find("SquareWheelArt");
            if (art == null) return;
            float side = Mathf.Min(row.rect.width, 688f);
            var ink = art.GetComponent<CounterGuideInk>();
            float height = side;
            if (ink != null)
            {
                var content = (RectTransform)row.parent;
                var viewport = (RectTransform)content.parent;
                var intro = content.Find("PageIntro") as RectTransform;
                var stack = content.GetComponent<VerticalLayoutGroup>();
                if (viewport.rect.height > 0 && stack != null && intro != null)
                {
                    float used = stack.padding.top + stack.spacing + intro.rect.height;
                    float room = viewport.rect.height - used - 4;
                    if (room < .84f * side) height = Mathf.Clamp(room, Mathf.Min(368f, side), side);
                }
                ink.rectTransform.sizeDelta = new Vector2(side, height);
            }
            HubPaint.Height(row, height);
            foreach (RectTransform node in art)
            {
                var control = node.GetComponent<Button>();
                if (control == null) continue;
                node.sizeDelta = new Vector2(84, 64);
                HubPaint.Control(control);
            }
            if (ink != null) ink.SetVerticesDirty();
        }

        internal static void Fit(RectTransform panel, RectTransform content)
        {
            foreach (var text in panel.GetComponentsInChildren<TMP_Text>(true))
            {
                if (text.name == "StateMark")
                {
                    text.enableAutoSizing = true;
                    text.fontSizeMin = 10;
                    text.fontSizeMax = 16;
                }
                else if (text.enableAutoSizing)
                    text.fontSizeMin = Mathf.Min(text.fontSizeMax, 12);
            }
            foreach (RectTransform row in content)
            {
                if (!row.gameObject.activeSelf) continue;
                if (row.name == "PageIntro" || row.name == "CounterFootnote")
                    HubPaint.Height(row, Lines(row.GetComponent<TMP_Text>(), row.rect.width));
                else if (row.name == "WeaponCounterWheel") FitWheel(row);
                else if (row.name == "WeaponCounterLegend")
                    HubPaint.Height(row, Mathf.Max(80, Lines(row.GetComponentInChildren<TMP_Text>(), row.rect.width - 20)));
                else if (row.Find("Description") != null) FitCard(row);
            }
            LayoutRebuilder.ForceRebuildLayoutImmediate(content);
        }
    }
}
