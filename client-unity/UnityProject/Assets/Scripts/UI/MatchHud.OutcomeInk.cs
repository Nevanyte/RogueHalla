using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Roguehalla.Net.Ui;

namespace Roguehalla.Client
{
    /// <summary>Lay out the delivered result and settlement status separately from the active match controls.</summary>
    public sealed partial class MatchHud
    {
        Image _outcomeMark, _outcomeCrest, _outcomeElement, _outcomeSeal;
        readonly Image[] _outcomeGlyphs = new Image[3];
        RectTransform _outcomeCard, _outcomeMount;
        HudStage _outcomeStage;
        bool _outcomeEmpty;
        int _outcomeLayout = -1;

        void SetOutcomeCrest()
        {
            if (_outcomeCrest == null) return;
            var me = _session?.Me;
            int faction = me != null ? (int)me.Faction : -1;
            _outcomeCrest.sprite = HubInkPortraits.Get(faction);
            _outcomeCrest.enabled = _outcomeCrest.sprite != null;
            _outcomeMount.gameObject.SetActive(_outcomeCrest.enabled);
            if (_outcomeSeal != null) _outcomeSeal.enabled = _outcomeSeal.sprite != null && (uint)faction < 5;
            if (_outcomeElement != null)
            {
                _outcomeElement.sprite = (uint)faction < 5
                    ? InkHudArt.Get((InkHudArt.Part)((int)InkHudArt.Part.Fire + faction)) : null;
                _outcomeElement.enabled = _outcomeElement.sprite != null;
            }
        }

        void FitResult(HudViewport viewport)
        {
            if (!_outcomeCard) return;
            var fit = Mathf.Min(1f, (viewport.UiWidth - 20f) / _outcomeCard.sizeDelta.x,
                (viewport.UiHeight - 20f) / _outcomeCard.sizeDelta.y);
            _outcomeCard.localScale = Vector3.one * Mathf.Max(.01f, fit);
        }

        // Each delivered notice earns its own row. Keep the action targets within the available stage.
        void PlaceOutcome()
        {
            if (!_outcomeCard || !_settlementRetry) return;
            bool credit = _settlementRetry.gameObject.activeSelf;
            bool note = !string.IsNullOrEmpty(_resultNote.text);
            bool fifth = _resultValue[4].gameObject.activeSelf;
            bool hasSeal = _outcomeSeal != null && _outcomeSeal.enabled;
            int key = (credit ? 1 : 0) | (note ? 2 : 0) | (fifth ? 4 : 0) | (_outcomeEmpty ? 8 : 0) | (hasSeal ? 16 : 0);
            if (_outcomeLayout == key) return;
            _outcomeLayout = key;
            HudUi.Place((RectTransform)_resultTitle.transform.parent, HudAnchor.TopLeft, hasSeal ? 64 : 22, 13, 230, 30);
            float y = _outcomeEmpty ? 72f : 236f;
            float height = _outcomeEmpty ? 68f : 38f;
            HudUi.Place((RectTransform)_resultNote.transform.parent, HudAnchor.TopLeft, 22, y, 556, height);
            _resultNote.alignment = _outcomeEmpty ? TextAlignmentOptions.MidlineLeft : TextAlignmentOptions.TopLeft;
            if (note) y += height + 6;
            HudUi.Place((RectTransform)_settlementText.transform.parent, HudAnchor.TopLeft, 22, y, 395, 44);
            HudUi.Place((RectTransform)_settlementRetry.transform, HudAnchor.TopLeft, 434, y + 4, 144, 34);
            if (credit) y += 50;
            if (credit || note) y += 4;
            foreach (var group in new[] { _resultsTwo, _resultsThree })
                foreach (var action in group)
                {
                    var rect = (RectTransform)action.transform;
                    rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, -y);
                }
            for (int i = 0; i < _resultLabel.Length; ++i)
            {
                float top = fifth ? 68f + 31f * i : 74f + 37f * i;
                var label = _resultLabel[i];
                var value = _resultValue[i];
                HudUi.Place(label.rectTransform, HudAnchor.TopLeft, 236f, top, 102, 26f);
                HudUi.Place(value.rectTransform, HudAnchor.TopLeft, 345f, top, 232, 26f);
                if (i < _outcomeGlyphs.Length && _outcomeGlyphs[i] != null)
                    HudUi.Place(_outcomeGlyphs[i].rectTransform, HudAnchor.TopLeft, 204, top, 25, 25);
            }
            _outcomeCard.sizeDelta = new Vector2(600, y + 64);
            FitResult(_outcomeStage.Viewport);
        }

        void CreateInkResultsCard()
        {
            var theme = UiTheme.Current;
            _results = ModalBackdrop("Results");
            var card = _outcomeCard = ModalCard(_results, "ResultsCard", 600f, 300f, "RUN RESULTS", null, false);
            _outcomeStage = card.GetComponentInParent<HudStage>(true);
            _outcomeStage.ViewportChanged += FitResult;
            OutcomeInk.Panel(card);
            _resultTitle = card.GetComponentInChildren<TMP_Text>();
            _resultTitle.fontSize = 17;
            _resultTitle.color = theme.TextPrimary;
            _outcomeSeal = OutcomeInk.Print(card, "__ResultSeal", InkHudArt.Get(InkHudArt.Part.Seal), 20, 14, 32, 28);
            _outcomeElement = OutcomeInk.Print(card, "__RoleSign", null, 24, 17, 24, 22);
            HudUi.Place((RectTransform)card.Find("ResultsCardTitleRule"), HudAnchor.TopLeft, 20, 53, 560, 1);
            _resultOutcome = LaunchUi.Text(card, "ResultOutcome", 290f, 8f, 288f, 38f, "", 23f,
                theme.Accent, TextAlignmentOptions.MidlineRight, true, UiFontRole.Display);
            _outcomeMount = HudUi.At(card, "__Portrait", 22, 70, 150, 150);
            _outcomeCrest = OutcomeInk.Print(_outcomeMount, "__ChampionCrest", null, 0, 0, 150, 150);
            OutcomeInk.Frame(_outcomeMount, Color.white);
            _outcomeMount.gameObject.SetActive(false);
            _outcomeMark = OutcomeInk.Symbol(card, 3, 130f, 166f, 62f);
            if (_outcomeMark != null) _outcomeMark.enabled = false;
            string[] glyphs = { "G.icon.world.results", "G.icon.weapon.sword", "G.icon.world.coin" };
            for (int i = 0; i < ResultLabels.Length; i++)
            {
                if (i < glyphs.Length) _outcomeGlyphs[i] = OutcomeInk.Glyph(card, glyphs[i], 204, 72, 25);
                _resultLabel[i] = HudUi.Label(card, "ResultLabel" + i, ResultLabels[i].ToUpperInvariant(),
                    12f, theme.TextSecondary, TextAlignmentOptions.MidlineLeft, true);
                _resultValue[i] = HudUi.Label(card, "ResultValue" + i, "", 16f,
                    theme.TextPrimary, TextAlignmentOptions.MidlineLeft, true);
            }
            _resultNote = LaunchUi.Text(card, "ResultNote", 22f, 236f, 556f, 38f, "", 14f, theme.Warning,
                TextAlignmentOptions.TopLeft, false, UiFontRole.Body, true);
            _settlementText = LaunchUi.Text(card, "SavedCredit", 22f, 236f, 395f, 44f, "", 13f,
                theme.TextPrimary, TextAlignmentOptions.MidlineLeft, false, UiFontRole.Body, true);
            _settlementRetry = LaunchUi.Button(card, "CheckSavedCredit", 434f, 240f, 144f, 34f,
                LaunchUi.Look.Raised, () => _client?.CheckSettlementAgain());
            LaunchUi.Text(_settlementRetry.transform, "Label", 0, 0, 144f, 34f, "CHECK AGAIN", 12.5f,
                theme.TextPrimary, TextAlignmentOptions.Center, true);
            OutcomeInk.Control(_settlementRetry, false);
            _settlementRetry.gameObject.SetActive(false);

            var again = LaunchUi.Button(card, "Rejoin", 20f, 244f, 274f, 44f, LaunchUi.Look.Primary, JoinAgain);
            LaunchUi.Text(again.transform, "Label", 0, 0, 274f, 44f, "PLAY AGAIN", 14f, theme.OutlineDark, TextAlignmentOptions.Center, true);
            var menu = LaunchUi.Button(card, "Menu", 306f, 244f, 274f, 44f, LaunchUi.Look.Raised, () => _client.Leave());
            LaunchUi.Text(menu.transform, "Label", 0, 0, 274f, 44f, "RETURN TO LOBBY", 14f, theme.TextPrimary, TextAlignmentOptions.Center, true);
            _spectateButton = LaunchUi.Button(card, "Spectate", 20f, 244f, 180f, 44f, LaunchUi.Look.Primary, StartSpectating);
            LaunchUi.Text(_spectateButton.transform, "Label", 0, 0, 180f, 44f, "SPECTATE", 14f, theme.OutlineDark, TextAlignmentOptions.Center, true);
            var again3 = LaunchUi.Button(card, "Rejoin3", 210f, 244f, 180f, 44f, LaunchUi.Look.Raised, JoinAgain);
            LaunchUi.Text(again3.transform, "Label", 0, 0, 180f, 44f, "PLAY AGAIN", 14f, theme.TextPrimary, TextAlignmentOptions.Center, true);
            var menu3 = LaunchUi.Button(card, "Menu3", 400f, 244f, 180f, 44f, LaunchUi.Look.Raised, () => _client.Leave());
            LaunchUi.Text(menu3.transform, "Label", 0, 0, 180f, 44f, "RETURN TO LOBBY", 13f, theme.TextPrimary, TextAlignmentOptions.Center, true);
            OutcomeInk.Control(again, true); OutcomeInk.Control(menu, false);
            OutcomeInk.Control(_spectateButton, true); OutcomeInk.Control(again3, false); OutcomeInk.Control(menu3, false);
            _resultsTwo = new[] { again.gameObject, menu.gameObject };
            _resultsThree = new[] { _spectateButton.gameObject, again3.gameObject, menu3.gameObject };
            LayoutResultsButtons(false);
            PlaceOutcome();
        }
    }
}
