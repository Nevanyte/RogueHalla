using Roguehalla.Net;
using TMPro;
using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>HUD part for the end-of-run results card and the saved-credit settlement row; every fact shown comes from the server's Result.</summary>
    public sealed partial class MatchHud
    {
        TMP_Text _settlementText;
        UnityEngine.UI.Button _settlementRetry;

        static readonly string[] ResultLabels = { "Place", "Kills", "GV earned", "Duration", "Killed by" };
        readonly TMP_Text[] _resultLabel = new TMP_Text[5], _resultValue = new TMP_Text[5];
        TMP_Text _resultOutcome, _resultNote;
        string _cardNote = "";
        Color _cardNoteColor;

        /// <summary>
        /// The end-of-run screen in the settled skin: a centred framed card in HUD units (title rule, outcome in the display face, a label and
        /// value row per delivered fact, the saved-credit line, then Play again and Return to menu). The facts are the server's Result only.
        /// </summary>
        void CreateResultsCard()
        {
            if (OutcomeInk.Enabled) { CreateInkResultsCard(); return; }
            var theme = UiTheme.Current;
            _results = ModalBackdrop("Results");
            var card = ModalCard(_results, "ResultsCard", 520f, 376f, "RUN RESULTS", null, false);
            _resultTitle = card.GetComponentInChildren<TMP_Text>();
            _resultOutcome = LaunchUi.Text(card, "ResultOutcome", 16f, 54f, 488f, 38f, "", 26f, theme.Accent, TextAlignmentOptions.MidlineLeft, true, UiFontRole.Display);
            for (int i = 0; i < ResultLabels.Length; i++)
            {
                _resultLabel[i] = LaunchUi.Text(card, "ResultLabel" + i, 16f, 102f + i * 30f, 150f, 26f, ResultLabels[i].ToUpperInvariant(), 11.5f, theme.TextSecondary, TextAlignmentOptions.MidlineLeft, true);
                _resultValue[i] = LaunchUi.Text(card, "ResultValue" + i, 170f, 102f + i * 30f, 334f, 26f, "", 16f, theme.TextPrimary, TextAlignmentOptions.MidlineLeft, true);
            }
            _resultNote = LaunchUi.Text(card, "ResultNote", 16f, 252f, 488f, 40f, "", 13f, theme.Warning, TextAlignmentOptions.TopLeft, false, UiFontRole.Body, true);
            CreateSettlementRow(card);
            var again = LaunchUi.Button(card, "Rejoin", 16f, 324f, 238f, 42f, LaunchUi.Look.Primary, JoinAgain);
            LaunchUi.Text(again.transform, "Label", 0, 0, 238f, 42f, "PLAY AGAIN", 14f, theme.OutlineDark, TextAlignmentOptions.Center, true);
            var menu = LaunchUi.Button(card, "Menu", 266f, 324f, 238f, 42f, LaunchUi.Look.Raised, () => _client.Leave());
            LaunchUi.Text(menu.transform, "Label", 0, 0, 238f, 42f, "RETURN TO LOBBY", 14f, theme.TextPrimary, TextAlignmentOptions.Center, true);
            // After a final death while the match is still being played, a second row of three replaces these two (MatchHud.Spectate).
            _spectateButton = LaunchUi.Button(card, "Spectate", 16f, 324f, 152f, 42f, LaunchUi.Look.Primary, StartSpectating);
            LaunchUi.Text(_spectateButton.transform, "Label", 0, 0, 152f, 42f, "SPECTATE", 14f, theme.OutlineDark, TextAlignmentOptions.Center, true);
            var again3 = LaunchUi.Button(card, "Rejoin3", 184f, 324f, 152f, 42f, LaunchUi.Look.Raised, JoinAgain);
            LaunchUi.Text(again3.transform, "Label", 0, 0, 152f, 42f, "PLAY AGAIN", 14f, theme.TextPrimary, TextAlignmentOptions.Center, true);
            var menu3 = LaunchUi.Button(card, "Menu3", 352f, 324f, 152f, 42f, LaunchUi.Look.Raised, () => _client.Leave());
            LaunchUi.Text(menu3.transform, "Label", 0, 0, 152f, 42f, "RETURN TO LOBBY", 13f, theme.TextPrimary, TextAlignmentOptions.Center, true);
            _resultsTwo = new[] { again.gameObject, menu.gameObject };
            _resultsThree = new[] { _spectateButton.gameObject, again3.gameObject, menu3.gameObject };
            LayoutResultsButtons(false);
        }

        GameObject[] _resultsTwo, _resultsThree;

        /// <summary>Two buttons (Play again, Return to lobby), or three with Spectate first after a death in a running match.</summary>
        void LayoutResultsButtons(bool spectate)
        {
            foreach (var go in _resultsTwo) go.SetActive(!spectate);
            foreach (var go in _resultsThree) go.SetActive(spectate);
        }

        void ShowResultFacts(Roguehalla.Net.Protocol.WireResult r)
        {
            var theme = UiTheme.Current;
            _outcomeEmpty = false;
            SetOutcomeCrest();
            foreach (var glyph in _outcomeGlyphs) if (glyph != null) glyph.enabled = true;
            if (_outcomeMark != null)
            {
                OutcomeInk.ResultWash(_outcomeMark, r.Outcome);
                OutcomeInk.SetMark(_outcomeMark, r.Outcome < Outcomes.Length ? r.Outcome : -1);
            }
            _resultNote.color = theme.Warning;
            _resultOutcome.text = r.Outcome < Outcomes.Length ? Outcomes[r.Outcome] : "Outcome " + r.Outcome;
            _resultOutcome.color = r.Outcome == 0 ? (Color)theme.Accent : r.Outcome == 2 ? (Color)theme.Warning : (Color)theme.TextPrimary;
            string[] values = { r.Place + " of " + r.Players, r.Kills.ToString(), r.GvTotal + "  (" + r.GvWin + " from the win)", (r.DurationSec / 60) + ":" + (r.DurationSec % 60).ToString("00"), r.KilledBy };
            for (int i = 0; i < values.Length; i++)
            {
                bool show = i != 4 || !string.IsNullOrEmpty(r.KilledBy);
                _resultLabel[i].gameObject.SetActive(show); _resultValue[i].gameObject.SetActive(show); _resultValue[i].text = values[i] ?? "";
            }
            _resultNote.text = _cardNote = r.WinBonusWithheld ? "Win bonus withheld by server" : "";
            _cardNoteColor = theme.Warning;
            PlaceOutcome();
        }

        void ShowResultMessage(string message)
        {
            if (_outcomeMark != null)
            {
                OutcomeInk.ResultWash(_outcomeMark, byte.MaxValue);
                OutcomeInk.SetMark(_outcomeMark, -1);
            }
            _outcomeEmpty = true;
            if (_outcomeMount != null) _outcomeMount.gameObject.SetActive(false);
            if (_outcomeElement != null) _outcomeElement.enabled = false;
            if (_outcomeSeal != null) _outcomeSeal.enabled = false;
            foreach (var glyph in _outcomeGlyphs) if (glyph != null) glyph.enabled = false;
            _resultOutcome.text = "No result"; _resultOutcome.color = UiTheme.Current.Warning;
            for (int i = 0; i < 5; i++) { _resultLabel[i].gameObject.SetActive(false); _resultValue[i].gameObject.SetActive(false); }
            _resultNote.text = _cardNote = message; _resultNote.color = _cardNoteColor = UiTheme.Current.TextPrimary;
            PlaceOutcome();
        }

        void CreateSettlementRow(RectTransform card)
        {
            var theme = UiTheme.Current;
            _settlementText = LaunchUi.Text(card, "SavedCredit", 16f, 280f, 330f, 36f, "", 13f, theme.TextPrimary, TextAlignmentOptions.MidlineLeft, false, UiFontRole.Body, true);
            var retry = LaunchUi.Button(card, "CheckSavedCredit", 360f, 282f, 144f, 32f, LaunchUi.Look.Raised, () => _client?.CheckSettlementAgain());
            LaunchUi.Text(retry.transform, "Label", 0, 0, 144f, 32f, "CHECK AGAIN", 12.5f, theme.TextPrimary, TextAlignmentOptions.Center, true);
            _settlementRetry = retry;
            _settlementRetry.gameObject.SetActive(false);
        }

        void RefreshSettlementRow()
        {
            if (_settlementText == null || _settlementRetry == null) return;
            string text = _client != null && ReferenceEquals(_session, _client.Session) ? _client.SettlementText : "";
            Set(_settlementText, text);
            _settlementRetry.gameObject.SetActive(text.Length != 0);
            _settlementRetry.interactable = _client != null && _client.CanCheckSettlement;
            RefreshReplayFailure();
            PlaceOutcome();
        }

        /// <summary>A Play Again that could not start leaves the card up: its note line says why until the next attempt.</summary>
        void RefreshReplayFailure()
        {
            if (_resultNote == null || !_results.gameObject.activeSelf) return;
            string failure = ReplayFailureText();
            Set(_resultNote, failure ?? _cardNote);
            var colour = failure != null ? (Color)UiTheme.Current.Warning : _cardNoteColor;
            if (_resultNote.color != colour) _resultNote.color = colour;
        }

        string ReplayFailureText()
        {
            if (_client == null || _session == null || !ReferenceEquals(_session, _client.Session) ||
                _session.State != SessionState.Ended && _session.State != SessionState.Failed && _session.State != SessionState.Rejected)
                return null;
            if (_client.AccountUiError == MatchClient.ConnectionChanged) return MatchClient.ConnectionChanged;
            var account = _client.AccountFlow?.Snapshot;
            if (account == null || account.State != AccountHubState.Failed || account.RefreshReason != AccountRefreshReason.Join) return null;
            if (account.ConnectionFailure != AccountConnectionFailure.None)
                return "The account service and the game server aren't on the same site. Open the game from its main address.";
            return account.Failure != AccountFailure.None && account.Failure != AccountFailure.Cancelled
                ? AccountFailureText(account.Failure) : null;
        }
    }
}
