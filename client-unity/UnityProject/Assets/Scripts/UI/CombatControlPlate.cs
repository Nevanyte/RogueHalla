using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Roguehalla.Client
{
    /// <summary>Paint-only pointer feedback. The Button owns clicks, focus, colour and hit testing.</summary>
    internal sealed class CombatControlPlate : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
        IPointerDownHandler, IPointerUpHandler, ISelectHandler, IDeselectHandler
    {
        Button _button;
        Image _paint;
        bool _inside, _selected, _pressable;
        int _pointer = int.MinValue;

        internal void SetBase(Button button, string key, bool pressable)
        {
            _button = button;
            _pressable = pressable;
            if (_paint == null)
            {
                var box = HudUi.Inset(button.transform, "CombatControlPaint", 0, 0, 0, 0);
                _paint = box.gameObject.AddComponent<Image>();
                _paint.raycastTarget = false;
                _paint.type = Image.Type.Sliced;
                box.SetAsFirstSibling();
            }
            var sprite = CombatControlInk.Get(key);
            if (_paint.sprite != sprite) _paint.sprite = sprite;
            Refresh();
        }

        void Refresh()
        {
            if (_paint == null) return;
            Color tint = Color.white;
            if (_button != null && !_button.IsInteractable()) tint = new Color(.87f, .89f, .94f, 1f);
            else if (_inside && _pointer != int.MinValue) tint = new Color(.79f, .72f, .64f, 1f);
            else if (_selected) tint = new Color(1f, .94f, .82f, 1f);
            else if (_inside) tint = new Color(1f, .97f, .90f, 1f);
            if (_paint.color != tint) _paint.color = tint;
        }

        public void OnPointerEnter(PointerEventData e) { _inside = true; Refresh(); }
        public void OnPointerExit(PointerEventData e) { _inside = false; Refresh(); }
        public void OnPointerDown(PointerEventData e)
        {
            if (!_pressable || e.button != PointerEventData.InputButton.Left || _button == null || !_button.IsInteractable()) return;
            _pointer = e.pointerId; _inside = true; Refresh();
        }
        public void OnPointerUp(PointerEventData e)
        {
            if (_pointer != e.pointerId) return;
            _pointer = int.MinValue; Refresh();
        }
        public void OnSelect(BaseEventData e) { _selected = true; Refresh(); }
        public void OnDeselect(BaseEventData e) { _selected = false; Refresh(); }
        void OnDisable()
        {
            _inside = _selected = false;
            _pointer = int.MinValue;
            Refresh();
        }
    }
}
