using Roguehalla.Net;
using Roguehalla.Net.Ui;
using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Shows the death notice below the fight on short stages and fades it on a fresh fall.</summary>
    public sealed partial class MatchHud
    {
        CanvasGroup _fallGroup;
        uint? _fallOwner;
        double? _fallStartMs;

        void ResetFall(uint? alive = null)
        {
            _fallOwner = alive;
            _fallStartMs = null;
            if (_fallGroup != null && _fallGroup.gameObject.activeSelf) _fallGroup.gameObject.SetActive(false);
        }

        // Run after results, even between snapshots. Only an observed transition
        // from alive earns a fade. A player joining mid-fall needs the whole line.
        void TickFall()
        {
            if (_fallGroup == null) return;
            var me = _session?.Me;
            if (me == null || _results.gameObject.activeSelf || (_client != null && _client.ConfirmedPractice) || Spectating)
            {
                ResetFall();
                return;
            }
            if (me.Status != ActorStatus.Dead)
            {
                ResetFall(me.Status == ActorStatus.Alive ? me.Id : (uint?)null);
                return;
            }

            var box = (RectTransform)_fallGroup.transform;
            if (!box.gameObject.activeSelf || _fallOwner != me.Id)
            {
                _fallStartMs = _fallOwner == me.Id ? HudLocalMs() : (double?)null;
                _fallOwner = me.Id;
                box.gameObject.SetActive(true);
            }
            FitFall(box);
            float opacity = 1f;
            if (_fallStartMs.HasValue)
            {
                double age = HudLocalMs() - _fallStartMs.Value;
                if (age >= 0 && age < 500 && !UiMotion.Reduced)
                    opacity = FallEase((float)(age / 500));
                else _fallStartMs = null;
            }
            if (_fallGroup.alpha != opacity) _fallGroup.alpha = opacity;
        }

        // Legacy CSS ease-out, cubic-bezier(0, 0, .58, 1). Invert its time axis.
        static float FallEase(float fraction)
        {
            if (fraction <= 0) return 0;
            float lo = 0, hi = 1;
            for (int i = 0; i < 12; i++)
            {
                float t = (lo + hi) * .5f;
                if (t * t * (1.74f - .74f * t) < fraction) lo = t;
                else hi = t;
            }
            float p = (lo + hi) * .5f;
            return p * p * (3 - 2 * p);
        }

        // The action row goes away on death. Use that space on short stages,
        // reserving a feedback line, the journal and the player's minimap size.
        void FitFall(RectTransform box)
        {
            Vector2 position = Vector2.zero;
            Vector3 scale = Vector3.one;
            if (_viewport.Short)
            {
                const float gap = HudRegions.TopCentreGap;
                float w = _viewport.UiWidth, h = _viewport.UiHeight;
                float top = Mathf.Floor(Mathf.Min(112f, h - HudRegions.CombatZone(w, h).Bottom - HudRegions.PillHeight - gap));
                var size = box.sizeDelta;
                var mini = _map?.MinimapRoot;
                float right = w - HudLayout.MinimapGutter - gap - (mini != null ? mini.sizeDelta.x : 0f);
                float left = QuestLauncherLeft;
                if (_journalButton != null)
                {
                    var journal = ((RectTransform)_journalButton.transform).sizeDelta;
                    if (top - size.y < QuestLauncherBottom + journal.y + gap) left += journal.x + gap;
                }
                float fit = Mathf.Min(1f, Mathf.Min((right - left) / size.x, (top - gap) / size.y));
                // Fall back to the full-size centre if a smaller line would be illegible.
                if (fit >= .8f)
                {
                    float half = size.x * fit * .5f;
                    float centre = Mathf.Clamp(w * .5f, left + half, right - half);
                    position = new Vector2(centre - w * .5f, top - size.y * fit * .5f - h * .5f);
                    scale = new Vector3(fit, fit, 1f);
                }
            }
            if (box.anchoredPosition != position) box.anchoredPosition = position;
            if (box.localScale != scale) box.localScale = scale;
        }
    }
}
