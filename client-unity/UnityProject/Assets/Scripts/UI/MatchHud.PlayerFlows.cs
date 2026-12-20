using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Roguehalla.Client
{
    /// <summary>HUD part for the player flow pages (quest journal, trader dialog, notices) and for blocking the planning map while one is open.</summary>
    public sealed partial class MatchHud
    {
        QuestJournalView _questJournal;
        QuestTrackerView _questTracker;
        TraderDialogView _traderDialog;
        UnityEngine.UI.Button _journalButton;
        uint _playerFlowEpoch;
        bool _returnToResults;
        readonly System.Collections.Generic.List<UnityEngine.UI.Button> _planningBlockedTabs = new System.Collections.Generic.List<UnityEngine.UI.Button>();
        UnityEngine.CanvasGroup _planningMapInput;
        bool _planningMapBlocked, _mapWasInteractable, _mapBlockedRaycasts;
        GameObject _planningReturnFocus;
        Session _planningReviewSession;
        uint _planningReviewEpoch;
        public QuestJournalView QuestJournal => _questJournal;
        public TraderDialogView TraderDialog => _traderDialog;
        public OrderedNoticeFeed ServerNotices => _orderedNotices;
        bool PlayerFlowVisible => (_questJournal?.IsVisible ?? false) || (_traderDialog?.IsVisible ?? false) || (_orderedNotices?.IsVisible ?? false);
        Transform PlayerFlowFocus => _questJournal?.IsVisible == true ? _questJournal.Root :
            _traderDialog?.IsVisible == true ? _traderDialog.Root : _orderedNotices?.IsVisible == true ? _orderedNotices.Root : null;

        void InitializePlayerFlows()
        {
            _questJournal = gameObject.AddComponent<QuestJournalView>();
            _questJournal.Initialize(_root, ClosePlayerFlows, handle => _map?.SetTrackedQuest(handle), _acceptLatch);
            _traderDialog = gameObject.AddComponent<TraderDialogView>();
            _traderDialog.Initialize(_root, ClosePlayerFlows);
            CreateNoticeFeed();
            AddPlayerFlowTabs(_questJournal.Root); AddPlayerFlowTabs(_traderDialog.Root); AddPlayerFlowTabs(_orderedNotices.Root);
            // Legacy launcher: left 12, bottom 12, small 11 px button; the journal itself is only re-skinned.
            _journalButton = HudUi.Button(_stage, "Journal", "Quests · J", HudAnchor.BottomLeft, QuestLauncherLeft, QuestLauncherBottom, 84f, 22f,
                () => ShowPlayerFlow(DefaultPlayerFlowPage), UiTheme.Current.SizeSmall, 5f);
            _journalButton.gameObject.SetActive(false);
            InitializeQuestRewardHud();
            _questTracker = new QuestTrackerView(_hud);
        }
        void AddPlayerFlowTabs(Transform root)
        {
            string[] names = { "Quests", "Traders", "Notices" };
            for (int i = 0; i < names.Length; i++)
            {
                int page = i;
                var button = MythicUi.Button(root, names[i] + "Tab", names[i].ToUpperInvariant(), new Vector2(.025f + i * .32f, .825f),
                    new Vector2(.335f + i * .32f, .90f), () => ShowPlayerFlow(page));
                if (page != 0) _planningBlockedTabs.Add(button);
            }
        }
        int DefaultPlayerFlowPage => (_map?.IsPlanning ?? false) || _session?.State == SessionState.InMatch ? 0 : 2;
        bool PlayerFlowLauncherAllowed => _session?.Welcome != null && _menu != null && !_menu.gameObject.activeSelf &&
            !_settings.gameObject.activeSelf && !AnyHubPanelVisible && !(_signIn?.gameObject.activeSelf ?? false) &&
            !(_drawer?.IsVisible ?? false) && !(_help?.gameObject.activeSelf ?? false) && !Typing;
        bool PlayerFlowPageAllowed(int page) => page >= 0 && page <= 2 && PlayerFlowLauncherAllowed &&
            (!(_map?.IsPlanning ?? false) || page == 0);
        public void ShowPlayerFlow(int page)
        {
            if (!PlayerFlowPageAllowed(page)) return;
            SuspendTrainingForPanel();
            _returnToResults |= _results.gameObject.activeSelf;
            _results.gameObject.SetActive(false);
            CloseHubPanels();
            if (_map?.IsPlanning == true) BlockPlanningMapInput(); else _map?.SetOpen(false);
            ReleaseChestFocus();
            _questJournal.SetVisible(page == 0); _traderDialog.SetVisible(page == 1); _orderedNotices.SetVisible(page == 2);
            RefreshPlanningJournalAccess();
            RefreshWorldHudVisibility();
            var root = PlayerFlowFocus;
            if (root != null) UiFocusNavigation.Cycle(root, false);
        }
        void ClosePlayerFlows()
        {
            _questJournal?.SetVisible(false); _traderDialog?.SetVisible(false); _orderedNotices?.SetVisible(false);
            RestorePlanningMapInput();
            if (_returnToResults && _session != null) _results.gameObject.SetActive(true);
            _returnToResults = false;
            RefreshWorldHudVisibility();
        }
        void BindPlayerFlows(Session session)
        {
            ClosePlayerFlows(); _returnToResults = false;
            if (session == null) ResetQuestRewardHud();
            _questJournal?.Bind(session); _traderDialog?.Bind(session); _orderedNotices?.Clear();
            _playerFlowEpoch = session?.TimelineEpoch ?? 0;
            _map?.SetTrackedQuest(null);
            RefreshJournalLauncher();
        }
        void RefreshPlayerFlows()
        {
            RefreshPlanningJournalAccess();
            _questJournal?.Refresh(); _traderDialog?.Refresh();
            _map?.SetTrackedQuest(_questJournal?.TrackedQuest);
            RefreshJournalLauncher();
            RefreshQuestRewardHud();
        }
        void RefreshPlanningJournalAccess()
        {
            bool planning = _map?.IsPlanning == true;
            foreach (var button in _planningBlockedTabs) button.interactable = !planning;
            if (!planning) return;
            if (_traderDialog?.IsVisible == true || _orderedNotices?.IsVisible == true) ClosePlayerFlows();
            if (_questJournal?.IsVisible == true) BlockPlanningMapInput();
        }
        void BlockPlanningMapInput()
        {
            if (_planningMapBlocked) return;
            var map = _root.Find("TacticalMap");
            if (map == null) return;
            _planningMapInput = map.GetComponent<UnityEngine.CanvasGroup>();
            if (_planningMapInput == null) _planningMapInput = map.gameObject.AddComponent<UnityEngine.CanvasGroup>();
            _mapWasInteractable = _planningMapInput.interactable;
            _mapBlockedRaycasts = _planningMapInput.blocksRaycasts;
            _planningReviewSession = _session; _planningReviewEpoch = _session.TimelineEpoch;
            var selected = EventSystem.current?.currentSelectedGameObject;
            _planningReturnFocus = selected != null && selected.transform.IsChildOf(map) ? selected : null;
            _planningMapInput.interactable = false; _planningMapInput.blocksRaycasts = false;
            _planningMapBlocked = true;
        }
        void RestorePlanningMapInput()
        {
            if (!_planningMapBlocked) return;
            if (_planningMapInput != null)
            {
                _planningMapInput.interactable = _mapWasInteractable;
                _planningMapInput.blocksRaycasts = _mapBlockedRaycasts;
            }
            var focus = _planningReturnFocus;
            bool current = ReferenceEquals(_session, _planningReviewSession) && _session != null &&
                _session.TimelineEpoch == _planningReviewEpoch && _map?.IsPlanning == true;
            _planningMapBlocked = false; _planningReturnFocus = null; _planningReviewSession = null;
            if (!current || EventSystem.current == null) return;
            var control = focus != null ? focus.GetComponent<UnityEngine.UI.Selectable>() : null;
            if (focus != null && focus.activeInHierarchy && control != null && control.IsInteractable())
                EventSystem.current.SetSelectedGameObject(focus);
        }
        void ResetPlayerFlowTimeline()
        {
            uint epoch = _session?.TimelineEpoch ?? 0;
            if (_playerFlowEpoch == epoch) return;
            RotateNoticeEvents();
            _orderedNotices?.Clear(); ClosePlayerFlows();
            // A source-clock cut retains canonical collections; Welcome clears them in Session first.
            _questJournal?.Bind(_session); _traderDialog?.Bind(_session);
            _playerFlowEpoch = epoch;
            _map?.SetTrackedQuest(null);
        }
        void TickPlayerFlows()
        {
            if (_session != null && _playerFlowEpoch != _session.TimelineEpoch) ResetPlayerFlowTimeline();
            RefreshPlayerFlows();
            TickNotices();
            ClearQuestMap();
            _orderedNotices?.Refresh();
            _huntPanel?.Refresh(_session, _session != null && WorldHudVisible && !PlayerFlowVisible);
            if (_questTracker != null) _questTracker.TrackedQuest = _questJournal?.TrackedQuest;
            _questTracker?.Refresh(_session, _session != null && WorldHudVisible && !PlayerFlowVisible, PlateChainBottom() + Roguehalla.Net.Ui.HudRegions.TrackerGap, TrackerFloor(), Time.unscaledDeltaTime);
        }
        // Preserve centred feedback where it fits. On a narrow window, shift
        // the lane only as far as the widest visible hint actually requires.
        void ClearQuestMap()
        {
            var lane = _feedbackLane?.Root;
            if (lane == null) return;
            float shift = 0, half = _stage.rect.width * .5f, down = FirstRunDrop();
            if (_map != null && half > 0)
                for (int i = 0; i < lane.childCount; i++)
                {
                    var pill = (RectTransform)lane.GetChild(i);
                    if (!pill.gameObject.activeSelf) continue;
                    float inset = _map.QuestMapInset(pill.anchoredPosition.y - down);
                    if (inset <= 0) continue;
                    float gap = half - pill.sizeDelta.x * .5f;
                    shift = Mathf.Max(shift, Mathf.Min(gap - 4f, inset + 8f - gap));
                }
            var at = new Vector2(-shift, -down);
            if (lane.anchoredPosition != at) lane.anchoredPosition = at;
        }
        void RefreshJournalLauncher()
        {
            if (_journalButton == null) return;
            _journalButton.gameObject.SetActive(PlayerFlowLauncherAllowed && !PlayerFlowVisible && !(_results != null && _results.gameObject.activeSelf) && !(_session != null && _session.LastResult != null && !Spectating));
            var label = _journalButton.GetComponentInChildren<TMP_Text>(true);
            const string value = "Quests · J";
            if (label.text != value) label.text = value;
        }
    }
}
