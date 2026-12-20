using TMPro;
using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>
    /// The global text setting raises both ends of TMP's auto-size range. Keep the upper size and allow
    /// long reward text to use the available rows, including after a change while the chest is hidden.
    /// </summary>
    internal sealed class LootInkType : MonoBehaviour
    {
        ShowcaseSettings _settings;
        TMP_Text[] _labels;

        internal void Bind(ShowcaseSettings settings)
        {
            _settings = settings;
            _labels = GetComponentsInChildren<TMP_Text>(true);
            foreach (var text in _labels) text.enableAutoSizing = true;
            if (isActiveAndEnabled) OnEnable();
        }

        void OnEnable()
        {
            if (_settings == null) return;
            _settings.Changed -= Fit;
            _settings.Changed += Fit;
            Fit();
        }

        void OnDisable()
        {
            if (_settings != null) _settings.Changed -= Fit;
        }

        void Fit()
        {
            foreach (var text in _labels)
                if (text != null) text.fontSizeMin = Mathf.Min(text.fontSizeMax, 8.5f);
        }
    }
}
