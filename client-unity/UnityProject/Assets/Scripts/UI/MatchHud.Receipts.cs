using System.Collections.Generic;
using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using UnityEngine;
using UnityEngine.UI;

namespace Roguehalla.Client
{
    /// <summary>Small, non-interactive strokes on the existing Wish and chest controls.</summary>
    public sealed partial class MatchHud
    {
        Image _wishReadyInk, _skipInk;
        readonly Image[] _dealInk = new Image[3], _receiptInk = new Image[3];
        readonly List<RewardChestHandle> _dealtHandles = new List<RewardChestHandle>();
        RewardChestHandle _dealing;
        float _dealStart;
        int _dealRows, _chosenRow = -1;

        static Image PaperMark(Transform root, string name, UiBrushAccents.Kind kind, float left, float bottom, float right, float top)
        {
            var mark = Rect(root, name, left, bottom, right, top).gameObject.AddComponent<Image>();
            mark.enabled = false;
            mark.raycastTarget = false;
            UiBrushAccents.TryPaint(mark, kind);
            return mark;
        }

        static void ShowInk(Image mark, float alpha)
        {
            if (mark == null) return;
            bool enabled = alpha > .004f && mark.sprite != null;
            if (enabled) mark.color = new Color(1f, 1f, 1f, alpha);
            if (mark.enabled != enabled) mark.enabled = enabled;
        }

        void CreateChestInk()
        {
            for (int i = 0; i < _options.Length; ++i)
            {
                var card = _options[i].transform;
                _dealInk[i] = PaperMark(card, "DealInk", UiBrushAccents.Kind.DealReveal, -.019f, .23f, .078f, .46f);
                _dealInk[i].rectTransform.localRotation = Quaternion.Euler(0, 0, 75f);
                _receiptInk[i] = PaperMark(card, "ReceiptInk", UiBrushAccents.Kind.Receipt, .816f, .683f, .963f, .972f);
            }
            _skipInk = PaperMark(_skip.transform, "SkipInk", UiBrushAccents.Kind.Dismiss, .78f, .135f, .952f, .865f);
        }

        void ResetWishInk()
        {
            _wishMotion.Reset();
            _previousFlash = _previousReadyPulse = 0f;
            if (_wishGlow != null) _wishGlow.enabled = false;
            ShowInk(_wishReadyInk, 0f);
        }

        // Exactly one subscription per HUD, detached by Unbind.
        void ResetHudTimeline()
        {
            // Welcome clears the owner. A clock correction can instead carry a
            // fresh change of status. Discard elapsed time, keep that transition.
            if (_session?.Me == null) ResetFall();
            else _fallStartMs = null;
            ResetPlayerFlowTimeline();
            ResetCardTimeline();
            ResetReceiptInk();
        }

        void ResetReceiptInk()
        {
            ResetWishInk();
            _dealtHandles.Clear();
            HideChestInk();
            _rewardSignature = ulong.MaxValue;
            _rewardsDirty = true;
        }

        void HideChestInk()
        {
            _chosenRow = -1;
            _dealRows = 0;
            _dealing = default;
            for (int i = 0; i < _dealInk.Length; ++i)
            {
                ShowInk(_dealInk[i], 0f);
                ShowInk(_receiptInk[i], 0f);
            }
            ShowInk(_skipInk, 0f);
        }

        // Only remember chests still on the viewer's list. Cycling or opening the map never redeals.
        void RetainOpenDeals(IReadOnlyList<RewardChestView> offers)
        {
            for (int i = _dealtHandles.Count - 1; i >= 0; --i)
            {
                int j = 0;
                while (j < offers.Count && !offers[j].Handle.Equals(_dealtHandles[i])) ++j;
                if (j == offers.Count) _dealtHandles.RemoveAt(i);
            }
        }

        void ObserveChestInk(RewardChestView chest, ChestReceipt receipt, uint? viewer, bool active)
        {
            if (!active || !viewer.HasValue || !chest.Handle.IsValid || chest.Options == null)
            {
                HideChestInk();
                return;
            }
            _chosenRow = -1;
            int open = 0;
            for (int i = 0; i < _options.Length; ++i)
            {
                if (i < chest.Options.Count)
                {
                    var option = chest.Options[i];
                    if (receipt == ChestReceipt.Open && !option.Taken) open |= 1 << i;
                    if (receipt == ChestReceipt.Chosen && option.Taken && option.TakenBy == viewer && _chosenRow < 0)
                        _chosenRow = i;
                }
                ShowInk(_receiptInk[i], _chosenRow == i ? 1f : 0f);
            }
            ShowInk(_skipInk, receipt == ChestReceipt.Skipped ? 1f : 0f);
            if (open != 0 && !_dealtHandles.Contains(chest.Handle))
            {
                _dealtHandles.Add(chest.Handle);
                _dealing = chest.Handle;
                _dealStart = HudSeconds;
                _dealRows = open;
            }
            else _dealRows &= _dealing.Equals(chest.Handle) ? open : 0;
            DrawDealInk();
        }

        void TickDealInk()
        {
            if (_dealRows != 0) DrawDealInk();
        }

        void DrawDealInk()
        {
            const float duration = .39f, delay = .055f;
            float age = HudSeconds - _dealStart;
            bool quiet = UiMotion.Reduced;
            for (int i = 0; i < _dealInk.Length; ++i)
            {
                float phase = (age - (quiet ? 0 : i * delay)) / duration;
                int bit = 1 << i;
                if (phase >= 1f) _dealRows &= ~bit;
                bool visible = (_dealRows & bit) != 0 && phase >= 0f;
                ShowInk(_dealInk[i], !visible ? 0f : quiet ? .9f : 1f - phase * phase);
            }
        }
    }
}
