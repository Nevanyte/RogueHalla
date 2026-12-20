using UnityEngine;
using UnityEngine.EventSystems;

namespace Roguehalla.Client
{
    /// <summary>Refresh a practice caption when the scroll layout changes its usable size.</summary>
    // The scroll layout supplies the usable width after the first label refresh.
    // Refit on that change and on resize, without a per-frame preferred-size query.
    [ExecuteAlways]
    [RequireComponent(typeof(MythicTextScale))]
    internal sealed class TrainingCaption : UIBehaviour
    {
        Vector2 _box;
        MythicTextScale _sizing;

        protected override void OnRectTransformDimensionsChange()
        {
            var size = ((RectTransform)transform).rect.size;
            if (size == _box || size.x <= 0 || size.y <= 0) return;
            _box = size;
            if (_sizing == null) _sizing = GetComponent<MythicTextScale>();
            if (_sizing != null && _sizing.FitBox) _sizing.Refit();
        }
    }
}
