using System;
using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using Roguehalla.Net.Ui;
using TMPro;
using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>
    /// Tutorial wiring (P-TUTORIAL-3). Presentation only: <see cref="TutorialFlow"/> advances from accepted server snapshots through
    /// <see cref="TutorialObserver"/>; this sends no input. Progress saves are fire-and-forget and never block play.
    /// </summary>
    public sealed partial class MatchHud
    {
        // The Wish key the client binds (MatchClient: R).
        const string TutorialWishKey = "R";
        readonly TutorialFlow _tutFlow = new TutorialFlow();
        TutorialView _tutView;
        TutorialObserver _tutObserver;
        Session _tutObserverSession;
        bool _tutArmed;
        string _tutDismissedFor;
        bool _tutDoneDismissed;

        void InitializeTutorial()
        {
            _tutView = gameObject.AddComponent<TutorialView>();
            _tutView.Initialize(_stage, _chromeStage, StartTutorialFromWelcome, SkipTutorialFromWelcome, SkipTutorial, CloseTutorialDone);
            _modernSettings.ReplayTutorialRequested += ReplayTutorial;
            _modernSettings.SetReplayTutorialAvailable(CanLaunchTraining);
        }

        AccountFullProfile TutorialProfile { get { return _client?.AccountFlow?.Snapshot?.FullProfile; } }

        // First real runs (open alpha): a one-line controls reminder in the bottom toast, shown from the first accepted snapshot
        // and for the first 20 seconds of play, never in Training (the tutorial card covers it). Presentation only.
        internal const string FirstRunHint = "WASD or right-click move · Left-click attack · H help";
        bool _firstRunHint;
        float _firstRunHintPlayed;

        void ArmFirstRunHint()
        {
            var profile = TutorialProfile;
            _firstRunHint = FirstRunHintRules.Owed(profile?.Stats?.Runs);
            _firstRunHintPlayed = 0f;
            if (_firstRunHint) _feedback = FirstRunHint;
        }

        bool FirstRunHintLaneVisible => WorldHudVisible && _hud.gameObject.activeInHierarchy;

        void EndFirstRunHint()
        {
            _firstRunHint = false;
            if (_feedback == FirstRunHint) { _feedback = ""; SetStickyNotice(""); }
        }

        // Per frame (from TickTutorial): counts seconds of play, ends the hint, and puts the line back after a reset.
        void TickFirstRunHint()
        {
            if (!_firstRunHint || _session == null || _client != null && _client.LaunchPending) return;
            var verdict = FirstRunHintRules.Judge(
                practice: _client != null && _client.ConfirmedPractice,
                matchOver: _session.LastResult != null || _session.State == SessionState.Ended,
                inMatch: _session.State == SessionState.InMatch,
                phase: _session.Phase,
                laneVisible: FirstRunHintLaneVisible);
            if (verdict == FirstRunHintVerdict.End) { EndFirstRunHint(); return; }
            if (verdict == FirstRunHintVerdict.Count)
            {
                _firstRunHintPlayed = FirstRunHintRules.Advance(_firstRunHintPlayed, NoticeDtOverride ?? UnityEngine.Time.unscaledDeltaTime);
                if (FirstRunHintRules.Spent(_firstRunHintPlayed)) { EndFirstRunHint(); return; }
            }
            if (string.IsNullOrEmpty(_feedback)) _feedback = FirstRunHint;
            if (_feedback == FirstRunHint) SetStickyNotice(_feedback);
        }

        CombatCompactFit _compactHintFit;
        TMP_Text _compactHintText;
        float _compactHintWidth;

        bool ReminderInFirstSlot => _feedbackModel != null && _feedbackModel.Count > 0 &&
            _feedbackModel.Line(0).Sticky && _feedbackModel.Line(0).Text == FirstRunHint;

        void RestoreReminderStyle()
        {
            _compactHintFit?.Restore();
            _compactHintText = null;
            _compactHintWidth = 0f;
        }

        // The notice model owns the text, lifetime and opacity through the last fade frame.
        // Let the reminder finish in place even after its control flag has been cleared.
        void FitCompactFirstRunHint()
        {
            var lane = _feedbackLane?.Root;
            bool compact = (!Application.isPlaying || Bootstrap.UseSculpture) && lane != null && _viewport.Scale > 0 &&
                (_viewport.StageWidth <= 1100f || _viewport.StageHeight <= 650f);
            TMP_Text found = null;
            RectTransform pill = null;
            bool visible = compact && FirstRunHintLaneVisible && _feedbackModel != null && _feedbackModel.Count > 0;
            if (visible && ReminderInFirstSlot && lane.childCount > 0)
            {
                var child = (RectTransform)lane.GetChild(0);
                if (child.gameObject.activeSelf)
                {
                    found = child.Find("Text").GetComponent<TMP_Text>();
                    pill = child;
                }
            }
            if (found != _compactHintText)
            {
                RestoreReminderStyle();
                _compactHintText = found;
                if (found != null)
                {
                    if (_compactHintFit == null) _compactHintFit = new CombatCompactFit();
                    _compactHintFit.Style(found, 20, 16, true);
                }
            }
            if (!visible) return;
            float top = Mathf.Max(HudRegions.EventTop, _topCentreBottom + HudRegions.TopCentreGap);
            // A departing event can leave the last line between slots for a few frames.
            if (_eventModel != null && _eventModel.Count > 0)
                top += (1f + _eventModel.Line(_eventModel.Count - 1).Slot) * (HudRegions.PillHeight + HudRegions.PillGap);
            const float hintHeight = 48f;
            float limit = HudRegions.CombatZone(_viewport.UiWidth, _viewport.UiHeight).Top;
            if (_viewport.Short)
            {
                bool roomForHint = pill != null && top + hintHeight <= limit;
                FitShortFeedback(lane, roomForHint ? top + hintHeight + HudRegions.PillGap : top, limit);
            }
            if (pill == null) return;
            float width = Mathf.Min(350f, Mathf.Max(120f, _viewport.UiWidth - 24f));
            float left = _viewport.UiWidth * .5f - width * .5f;
            float minLeft = PlateLeft + HudLayout.PlateWidth(_viewport.UiWidth) + 8f;
            float shift = Mathf.Clamp(minLeft - left, 0f, Mathf.Max(0f, _viewport.UiWidth * .5f - width * .5f - 8f));
            // If the upper lane is full, leave the hint offscreen until there is room. The
            // existing clock still counts play time and no other notice is displaced.
            var group = pill.GetComponent<CanvasGroup>();
            if (top + hintHeight > limit)
            {
                if (group != null) group.alpha = 0f;
                return;
            }
            // The lane can itself be shifted by the minimap clearance pass. Compensate in
            // local coordinates, keeping the screen-space position independent of that shift.
            HudUi.Place(pill, HudAnchor.TopCenter, shift - lane.anchoredPosition.x,
                top + lane.anchoredPosition.y, width, hintHeight);
            // The reward panel refreshes later this frame. Use the delivered list so
            // the reminder yields on arrival and returns on the first clear frame.
            // ToastLane reapplies the model's opacity before each fit.
            if (group != null && _rewards != null && _session != null && _session.Collections.RewardChests.Count > 0)
            {
                var a = _rewards.InverseTransformPoint(pill.TransformPoint(pill.rect.min));
                var b = _rewards.InverseTransformPoint(pill.TransformPoint(pill.rect.max));
                if (_rewards.rect.Overlaps(UnityEngine.Rect.MinMaxRect(a.x, a.y, b.x, b.y))) group.alpha = 0f;
            }
            if (_compactHintWidth != width)
            {
                _compactHintWidth = width;
                var fit = found != null ? found.GetComponent<MythicTextScale>() : null;
                if (fit != null) fit.Refit();
            }
        }

        // On short stages the usual feedback slots cross the player. Stack replies upward
        // from a fixed edge, so the first reply stays still when the reminder expires.
        // Present restores the original map-cleared position every frame. Keep that
        // fallback whenever an upper slot is occupied or too narrow for the full line.
        void FitShortFeedback(RectTransform lane, float top, float limit)
        {
            const float gap = HudRegions.TopCentreGap;
            float bottom = Mathf.Floor(limit) - 1f;
            float left = PlateLeft + HudLayout.PlateWidth(_viewport.UiWidth) + gap;
            float right = _viewport.UiWidth - gap;
            if (_rewards != null && _session != null && _session.Collections.RewardChests.Count > 0)
            {
                var corner = _stage.InverseTransformPoint(_rewards.TransformPoint(_rewards.rect.min));
                right = Mathf.Min(right, corner.x + _viewport.UiWidth * .5f - gap);
            }
            bool usedLower = false;
            for (int i = 0; i < _feedbackModel.Count && i < lane.childCount; i++)
            {
                if (_feedbackModel.Line(i).Sticky) continue;
                var rect = (RectTransform)lane.GetChild(i);
                float width = rect.sizeDelta.x;
                float y = _viewport.UiHeight - bottom;
                float edge = right;
                if (bottom - HudRegions.PillHeight >= top && width <= right - left)
                    bottom -= HudRegions.PillHeight + HudRegions.PillGap;
                else
                {
                    // If events fill the top, a compressed row can leave one line in
                    // the unused prompt space. Never borrow it from an active prompt.
                    if (usedLower || !_weaponBar || (_pickup && _pickup.gameObject.activeInHierarchy) ||
                        (_questActionLauncher && _questActionLauncher.gameObject.activeInHierarchy)) continue;
                    y = Mathf.Floor(limit) - 1f - HudRegions.PillHeight;
                    var barTop = _stage.InverseTransformPoint(_weaponBar.TransformPoint(_weaponBar.rect.max));
                    if (y < barTop.y + _viewport.UiHeight * .5f + HudRegions.PillGap) continue;
                    if (_map != null) edge = Mathf.Min(edge, _viewport.UiWidth - _map.QuestMapInset(y) - gap);
                    if (width > edge - left) continue;
                    usedLower = true;
                }
                float offset = Mathf.Clamp((_viewport.UiWidth - width) * .5f, left, edge - width);
                rect.anchoredPosition = new Vector2(offset + (width - _viewport.UiWidth) * .5f, y) - lane.anchoredPosition;
            }
        }

        bool TutorialMenuVisible =>
            _menu != null && _menu.gameObject.activeSelf && !_signIn.gameObject.activeSelf && !_settings.gameObject.activeSelf &&
            !_modernSettings.IsVisible && !AnyHubPanelVisible && !ResumeChooserVisible;

        void StartTutorialFromWelcome()
        {
            var profile = TutorialProfile;
            if (profile == null || !StartTraining()) return;
            _tutDismissedFor = profile.Name;
            if (TutorialMarkerRules.WelcomeAction(profile.Tutorial, TutorialFlow.Version) == "Resume") _tutFlow.ResumeAt(profile.Tutorial.Step);
            else _tutFlow.Restart();
            BeginTutorialRun();
        }

        void SkipTutorialFromWelcome()
        {
            if (!_tutView.WelcomeShown || !CanLaunchTraining) return;
            _tutDismissedFor = TutorialProfile?.Name;
            _tutFlow.Skip(); _tutArmed = false; SaveTutorial("skipped");
        }

        void SkipTutorial()
        {
            _tutFlow.Skip(); _tutArmed = false; SaveTutorial("skipped");
        }

        /// <summary>Settings "Replay tutorial": start over and launch Training (or continue in the current practice session).</summary>
        void ReplayTutorial()
        {
            if (!(TutorialMenuVisible ? StartTraining() : _client != null && _client.ConfirmedPractice)) return;
            _tutFlow.Restart(); _tutDoneDismissed = false;
            BeginTutorialRun();
        }

        // Close only hides the Done card: never Skip, never save "skipped" (the stored "done" must survive).
        void CloseTutorialDone() { _tutDoneDismissed = true; }

        void BeginTutorialRun()
        {
            _tutArmed = true; _tutDoneDismissed = false;
            if (_tutFlow.Start()) SaveTutorial("step");
        }

        // Fire and forget: a failed or unavailable save is only a result code.
        void SaveTutorial(string state)
        {
            var api = _client?.AccountOwner?.Api;
            if (api == null) return;
            try { var ignored = api.SaveTutorialAsync(TutorialFlow.Version, _tutFlow.Index, state); }
            catch (Exception) { }
        }

        void DropTutorialObserver()
        {
            if (_tutObserver != null) _tutObserver.Dispose();
            _tutObserver = null; _tutObserverSession = null;
        }

        // Same gate as RefreshTrainingConsole: only the real accepted-snapshot subscriber of a confirmed practice session counts.
        void RefreshTutorial(Session session, ServerMsg.Snapshot accepted)
        {
            if (_tutView == null) return;
            bool practice = isActiveAndEnabled && _trainingWindowFocused && _client != null && session != null &&
                ReferenceEquals(_session, session) && ReferenceEquals(_client.Session, session) && ReferenceEquals(session.Latest, accepted) &&
                _client.ConfirmedPractice && session.State == SessionState.InMatch && session.LastResult == null && !TrainingHigherPanelVisible;
            if (!practice || !_tutArmed || !_tutFlow.Running) { if (!practice) DropTutorialObserver(); return; }
            if (!ReferenceEquals(session, _tutObserverSession)) { DropTutorialObserver(); _tutObserver = new TutorialObserver(session); _tutObserverSession = session; }
            if (_tutObserver.TryBuild(out var observation) && _tutFlow.Evaluate(observation))
            {
                if (_tutFlow.Done) { _tutArmed = false; SaveTutorial("done"); }
                else SaveTutorial("step");
            }
        }

        void TickTutorial()
        {
            // Fit the lines just presented. The reminder clock can insert a new sticky line.
            FitCompactFirstRunHint();
            TickFirstRunHint();
            if (_tutView == null) return;
            var profile = TutorialProfile;
            bool practice = _client != null && _client.ConfirmedPractice;
            bool canLaunch = CanLaunchTraining;
            _modernSettings.SetReplayTutorialAvailable(practice || canLaunch);
            bool inMatch = _session != null && _session.State == SessionState.InMatch;
            bool welcome = canLaunch && profile != null && !_tutArmed && _tutDismissedFor != profile.Name &&
                TutorialMarkerRules.WelcomeVisible(profile.TutorialDue, TutorialMenuVisible, false, inMatch);
            if (welcome != _tutView.WelcomeShown)
            {
                string action = welcome ? TutorialMarkerRules.WelcomeAction(profile.Tutorial, TutorialFlow.Version) : "Start";
                _tutView.SetWelcome(welcome, action == "Resume" ? "Resume" : "Start",
                    (action == "Resume" ? "Pick up the tutorial where you left off." : "A short guided walk through Training: move, grab a weapon, hit a dummy, swap and cast your Wish.") +
                    "\nNothing in Training is recorded. Press H anytime for controls; replay it from Settings.");
            }

            if (!practice) _tutDoneDismissed = true; // practice ended: the Done card is gone until a restart
            bool card = TutorialMarkerRules.CardVisible(practice, _trainingWindowFocused,
                TrainingHigherPanelVisible, _tutArmed && _tutFlow.Running);
            bool doneCard = TutorialMarkerRules.DoneCardVisible(practice, _trainingWindowFocused,
                TrainingHigherPanelVisible, _tutFlow.Done, _tutDoneDismissed);
            bool shown = card || doneCard;
            _tutView.SetCard(shown, shown ? TutorialMarkerRules.StepLabel(_tutFlow.Index, TutorialFlow.StepCount - 2, _tutFlow.Copy, TutorialWishKey) : null, doneCard);
            if (card) _tutView.ShowMarker(_client.Cam, _tutFlow.Target);
        }
    }
}
