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
        RectTransform _questStep, _questPin, _brushKey;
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
            if (_questStep != null && _questStep.gameObject.activeSelf && bottom < top + 25f)
                return HudLayout.MinimapGutter + _questStep.sizeDelta.x;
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
            _questStep.sizeDelta = new Vector2(Mathf.Max(236, _miniRoot.sizeDelta.x), 20);
            // A window or minimap resize changes the available width
            // without changing the text which normally triggers a fit.
            _stepCaption.GetComponent<MythicTextScale>().Refit();
        }

        void ShowQuestStep(QuestDirection step)
        {
            var me = _bound?.Me;
            bool on = step.Row != null && me != null;
            if (on != _questStep.gameObject.activeSelf) _questStep.gameObject.SetActive(on);
            if (!on) return;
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
