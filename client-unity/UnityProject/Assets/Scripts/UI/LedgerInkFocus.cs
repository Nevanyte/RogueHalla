using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Roguehalla.Client
{
    /// <summary>Reveal an off-screen control on keyboard focus, without moving it under a pressed pointer.</summary>
    [DisallowMultipleComponent]
    public sealed class LedgerInkFocus : MonoBehaviour, ISelectHandler
    {
        public void OnSelect(BaseEventData data)
        {
            if (data is PointerEventData) return;
            var pane = GetComponentInParent<ScrollRect>();
            if (pane == null || pane.viewport == null || pane.content == null || !pane.vertical) return;
            var view = pane.viewport.rect;
            var range = pane.content.rect.height - view.height;
            if (range <= 0) return;
            var box = RectTransformUtility.CalculateRelativeRectTransformBounds(pane.viewport, transform);
            float shift = 0;
            if (box.max.y > view.yMax || box.size.y > view.height) shift = box.max.y - view.yMax;
            else if (box.min.y < view.yMin) shift = box.min.y - view.yMin;
            if (Mathf.Abs(shift) < .01f) return;
            pane.StopMovement();
            pane.verticalNormalizedPosition = Mathf.Clamp01(pane.verticalNormalizedPosition + shift / range);
        }
    }
}
