using Roguehalla.Net.Ui;
using TMPro;
using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Shows the current instruction and either a bearing or confirmed hold time above the minimap.</summary>
    public sealed partial class TacticalMapController
    {
        // Keep the 22-unit gap below the rewards panel passive. Neither the
        // caption nor its pin extends the minimap's walk/peek hit rectangle.
        RectTransform _questStep, _questPin, _brushKey, _stepPrompt;
        bool _stepCompact;
        TMP_Text _stepCaption, _stepBearing;
        string _holdTime;
        uint _heldSeconds;
        static readonly string[] Bearings = { "E", "SE", "S", "SW", "W", "NW", "N", "NE" };

        // The caption can be wider than the map at the smallest map setting.
        // Clear both when a feedback line shares their vertical range.
        internal float QuestMapInset(float bottom)
        {
            if (_miniRoot == null || !_miniRoot.gameObject.activeInHierarchy) return 0;
            float top = HudLayout.MinimapGutter + _miniRoot.sizeDelta.y;
            if (_questStep != null && _questStep.gameObject.activeSelf)
            {
                PlaceQuestStep();
                var at = _questStep.anchoredPosition;
                if (bottom < top + at.y + 4f)
                    return HudLayout.MinimapGutter + _questStep.sizeDelta.x - at.x;
            }
            return bottom < top + 4f ? HudLayout.MinimapGutter + _miniRoot.sizeDelta.x : 0;
        }

        void BuildQuestStep()
        {
            _questStep = HudUi.Box(_miniRoot, "QuestStep", HudAnchor.TopRight, 0, -21, 270, 20);
            var theme = UiTheme.Current;
            HudUi.Surface(_questStep, theme.Surface, 4, theme.Border, false);
            QuestInk.Frame(_questStep, .84f);
            _questPin = QuestInk.Compass(_questStep, 5, 2);
            _brushKey = HudUi.At(_questStep, "Bushes", 5, 2, 16, 16);
            for (int i = -1; i <= 1; i++)
            {
                var blade = HudUi.At(_brushKey, "Grass", 7 + i * 4, i == 0 ? 2 : 4, 2, i == 0 ? 12 : 10);
                blade.localRotation = Quaternion.Euler(0, 0, -26 * i);
                HudUi.Fill(blade, "Ink", QuestInk.Progress);
            }
            _stepCaption = HudUi.Label(_questStep, "Action", "", 13f, QuestInk.Objective, TextAlignmentOptions.MidlineLeft, true);
            var rect = _stepCaption.rectTransform;
            rect.offsetMin = new Vector2(25, rect.offsetMin.y);
            rect.offsetMax = new Vector2(-39, rect.offsetMax.y);
            _stepBearing = HudUi.Label(HudUi.Box(_questStep, "Bearing", HudAnchor.TopRight, 5, 1, 33, 18),
                "Direction", "", 12f, QuestInk.Progress, TextAlignmentOptions.MidlineRight, true);
            SizeQuestStep();
            _questStep.gameObject.SetActive(false);
        }

        void SizeQuestStep()
        {
            if (_questStep == null) return;
            PlaceQuestStep();
            // A window or minimap resize changes the available width
            // without changing the text which normally triggers a fit.
            _stepCaption.GetComponent<MythicTextScale>().Refit();
        }

        // Focus and the folded champion tab can change the prompt bounds
        // between map paints, even while the same instruction stays visible.
        void LateUpdate()
        {
            if (_questStep != null && _questStep.gameObject.activeInHierarchy) PlaceQuestStep();
        }

        void PlaceQuestStep()
        {
            if (_stepPrompt == null && _stage != null && _client != null)
                _stepPrompt = _stage.Find("PlayerHUD/QuestRewards/QuestActionLauncher") as RectTransform;
            float width = Mathf.Max(236f, _miniRoot.sizeDelta.x);
            var at = new Vector2(0, 21);
            bool compact = false;
            if (_stepPrompt != null && _stepPrompt.gameObject.activeInHierarchy)
            {
                // Use the scaled button including its second line, not the shorter parent.
                var high = _miniRoot.InverseTransformPoint(_stepPrompt.TransformPoint(_stepPrompt.rect.max));
                var low = _miniRoot.InverseTransformPoint(_stepPrompt.TransformPoint(_stepPrompt.rect.min));
                float top = _miniRoot.rect.yMax, room = _miniRoot.rect.xMax - high.x;
                if (room < width + 3f && low.y < top + 24f && high.y > top - 2f)
                {
                    // Keep three units at each end. If even the compact strip
                    // cannot fit, lift the entire direction above the prompt.
                    compact = width == 236f && room >= 200f;
                    if (compact) { width = 206f; at.x = 9f; }
                    else at.y = high.y - top + 24f;
                }
            }
            if (_questStep.anchoredPosition != at) _questStep.anchoredPosition = at;
            if (_questStep.sizeDelta.x != width) _questStep.sizeDelta = new Vector2(width, 20);
            if (_stepCompact == compact) return;
            _stepCompact = compact;
            // Both labels retain their original fit. The caption box stays
            // 172 wide, with ink limited to 88% of that width (under 152).
            // Compact ink ends before x=167 and the bearing begins at 168.
            var text = _stepCaption.rectTransform;
            text.offsetMin = new Vector2(compact ? 15 : 25, text.offsetMin.y);
            text.offsetMax = new Vector2(compact ? -19 : -39, text.offsetMax.y);
            var pin = compact ? new Vector2(3, -5) : new Vector2(5, -2);
            _questPin.anchoredPosition = _brushKey.anchoredPosition = pin;
            _questPin.localScale = _brushKey.localScale = compact ? new Vector3(.625f, .625f, 1) : Vector3.one;
        }

        void ShowQuestStep(QuestDirection step)
        {
            var me = _bound?.Me;
            bool on = step.Row != null && me != null;
            if (on != _questStep.gameObject.activeSelf) _questStep.gameObject.SetActive(on);
            if (!on) return;
            PlaceQuestStep();
            var text = step.Step;
            if (_stepCaption.text != text)
            {
                _stepCaption.text = text;
                _stepCaption.GetComponent<MythicTextScale>().Refit();
            }
            if (_questPin.gameObject.activeSelf != step.HasPoint) _questPin.gameObject.SetActive(step.HasPoint);
            if (_brushKey.gameObject.activeSelf != step.SearchingBrush) _brushKey.gameObject.SetActive(step.SearchingBrush);
            string bearing = "";
            // Rust keeps a pin during both holds, even before the first whole second.
            // Follow its instruction and progress so a pause never advances locally.
            if (step.HasPoint && step.Row.OwnerAccepted && !step.Row.OwnerReady &&
                ((step.Row.Def == "stay_a_while" && text == "Stay still, do not attack") ||
                 (step.Row.Def == "hold_the_fort" && text == "Stay in · rivals pause timer")))
            {
                if (_holdTime == null || _heldSeconds != step.Row.OwnerProgress)
                {
                    _heldSeconds = step.Row.OwnerProgress;
                    _holdTime = _heldSeconds.ToString() + "s";
                }
                bearing = _holdTime;
            }
            else if (step.HasPoint)
            {
                float x = (float)step.X - me.X, y = (float)step.Y - me.Y;
                bearing = step.ActionAtPin || x * x + y * y < Tile * Tile ? "Here" :
                    Bearings[Mathf.RoundToInt(Mathf.Atan2(y, x) * (4f / Mathf.PI)) & 7];
            }
            if (_stepBearing.text != bearing) _stepBearing.text = bearing;
        }
    }
}
