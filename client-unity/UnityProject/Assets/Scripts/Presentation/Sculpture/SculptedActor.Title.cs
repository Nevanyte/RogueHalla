using TMPro;
using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Decorative owner title below the feet, clear of health and attack cues.</summary>
    internal sealed partial class SculptedActor
    {
        TextMeshPro _caption;
        float _quietSince = -1;

        void HideTitle()
        {
            _quietSince = -1;
            if (_caption && _caption.gameObject.activeSelf) _caption.gameObject.SetActive(false);
        }

        internal void Title(bool local, float now)
        {
            if (!local || string.IsNullOrEmpty(_look?.Title) || WorldLabelVisibility.Hidden ||
                !_ready || _deathAt >= 0 || _opacity < .99f || _hidden < .99f || _velocity.sqrMagnitude > .04f ||
                Gathering || Recovering || now < _cueEnd || now < _gestureEnd || now < _guardUntil ||
                now < _impactEnd || now - _struck < .36f || Pose == "Draw")
            {
                HideTitle();
                return;
            }
            if (_quietSince < 0 || _quietSince > now) _quietSince = now;
            if (now - _quietSince < .33f) return;
            if (!_caption)
            {
                var g = new GameObject("Equipped title") { layer = Root.gameObject.layer };
                g.transform.SetParent(Root, false);
                _caption = g.AddComponent<TextMeshPro>();
                var font = Resources.Load<TMP_FontAsset>("Showcase/NunitoBold");
                _caption.font = font ? font : TMP_Settings.defaultFontAsset;
                _caption.richText = false;
                _caption.raycastTarget = false;
                _caption.alignment = TextAlignmentOptions.Center;
                _caption.fontSize = 2.85f;
                _caption.textWrappingMode = TextWrappingModes.NoWrap;
                _caption.rectTransform.sizeDelta = new Vector2(4, .5f);
                _caption.transform.localPosition = new Vector3(0, -.56f, 0);
                _caption.fontSharedMaterial = OverheadIndicators.OutlinedMaterial(_caption.font);
            }
            _caption.text = _look.Title;
            _caption.color = _look.Lettering;
            _caption.sortingOrder = _order + 1;
            if (!_caption.gameObject.activeSelf) _caption.gameObject.SetActive(true);
        }
    }
}
