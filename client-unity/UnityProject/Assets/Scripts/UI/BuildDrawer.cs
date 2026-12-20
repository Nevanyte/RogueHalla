using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Roguehalla.Net;
using Roguehalla.Net.Ui;

namespace Roguehalla.Client
{
    /// <summary>Read-only owner build inspector. Every number and card count comes from the server-owned session views.</summary>
    public sealed class BuildDrawer : MonoBehaviour
    {
        const int CardSlots = CardDisplayCatalog.Count;
        RectTransform _root;
        RectTransform _viewport;
        GridLayoutGroup _grid;
        ScrollRect _scroll;
        TMP_Text _vitals, _status, _detail, _countLabel;
        Button[] _cardButtons;
        Image _selectedEdge;
        LedgerInkType _inkType;
        TMP_Text[] _cardCounts;
        static readonly string[] BoostNames = { "AD", "AP", "ARM", "SHD", "HP", "AS", "SPD", "LS" };
        readonly byte[] _cards = new byte[CardSlots];
        readonly byte[] _boosts = new byte[8];
        uint _lastSelfId;
        float _lastHp = float.NaN, _lastMaxHp, _lastBarrier;
        ushort _lastKills, _lastBounty, _lastGv;
        byte _lastStatus, _lastWeapon;
        bool _hasSelf;
        bool _hasBuild;
        int _selectedIndex = -1;
        float _textScale = 1f;
        Action _onClose;

        public bool IsVisible { get { return _root != null && _root.gameObject.activeSelf; } }
        public bool BlocksInput { get { return IsVisible; } }
        public int CardCount { get { return _cardButtons == null ? 0 : _cardButtons.Length; } }
        public int SelectedIndex { get { return _selectedIndex; } }
        public ScrollRect Scroll { get { return _scroll; } }
        public RectTransform Content { get; private set; }

        public void Initialize(Transform canvasRoot, Action onClose = null)
        {
            if (canvasRoot == null) throw new ArgumentNullException(nameof(canvasRoot));
            _onClose = onClose;
            _root = MythicUi.Panel(canvasRoot, "BuildDrawer", new Vector2(.53f, .025f), new Vector2(.985f, .975f), ShowcasePalette.Panel);
            MythicUi.Border(_root, ShowcasePalette.PanelStroke);
            LedgerInk.Panel(_root);

            LedgerInk.HeaderSeal(_root);
            MythicUi.Text(_root, "DrawerTitle", "FIELD LEDGER", LedgerInk.Ready ? new Vector2(.12f, .92f) : new Vector2(.035f, .92f),
                LedgerInk.Ready ? new Vector2(.57f, .995f) : new Vector2(.72f, .995f), 25, ShowcasePalette.Gold);
            _countLabel = MythicUi.Text(_root, "CardCount", "80 cards · awaiting build", new Vector2(.59f, .92f), new Vector2(.845f, .995f), 15,
                ShowcasePalette.MutedText, TextAlignmentOptions.MidlineRight);
            MythicUi.Button(_root, "Close", "CLOSE", new Vector2(.855f, .92f), new Vector2(.98f, .995f), Close, MythicUi.ButtonStyle.Quiet,
                fontSize: 14f);

            var summary = MythicUi.Panel(_root, "OwnerSummary", new Vector2(.025f, .805f), new Vector2(.975f, .91f), ShowcasePalette.PanelRaised);
            var heart = MythicUi.Icon(summary, "HealthGlyph", MythicGlyph.Health, new Vector2(.02f, .2f), new Vector2(.10f, .8f));
            if (LedgerInk.Ready) HubPaint.PaintIcon(heart, InkHudArt.Stat(5));
            _vitals = MythicUi.Text(summary, "Vitals", "Awaiting server build", new Vector2(.11f, .45f), new Vector2(.98f, .98f), 16);
            _status = MythicUi.Text(summary, "OwnerStatus", LedgerInk.Ready ? "Waiting for player details" : "Owner facts", new Vector2(.11f, .04f), new Vector2(.98f, .48f), 13, ShowcasePalette.MutedText);

            var boosts = MythicUi.Panel(_root, "BoostStrip", new Vector2(.025f, .728f), new Vector2(.975f, .795f), ShowcasePalette.Background);
            LedgerInk.Panel(summary);
            LedgerInk.Panel(boosts);
            var boostNames = new[] { "AD", "AP", "ARM", "SHD", "HP", "AS", "SPD", "LS" };
            var boostGlyphs = new[] { MythicGlyph.Sword, MythicGlyph.Wand, MythicGlyph.Armor, MythicGlyph.Shield,
                MythicGlyph.Health, MythicGlyph.Speed, MythicGlyph.Speed, MythicGlyph.Health };
            for (int i = 0; i < boostNames.Length; i++)
            {
                float x0 = .008f + i * .124f;
                var boostIcon = MythicUi.Icon(boosts, "BoostGlyph" + i, boostGlyphs[i], new Vector2(x0, .20f), new Vector2(x0 + .055f, .80f));
                var ink = LedgerInk.Boost((BoostId)i);
                var boostArt = ink != null ? ink : PaperHallArt.Boost((BoostId)i);
                if (boostArt != null) boostIcon.sprite = boostArt;
                boostIcon.color = ink != null ? Color.white : MythicUi.BoostColor(i);
                var amount = MythicUi.Text(boosts, "Boost" + i, boostNames[i] + (ink != null ? "\n—" : " 0"), new Vector2(x0 + .055f, .05f), new Vector2(x0 + .119f, .95f), 12,
                    ShowcasePalette.MutedText, TextAlignmentOptions.Center);
                if (ink != null)
                {
                    amount.rectTransform.offsetMin = new Vector2(1, 1);
                    amount.rectTransform.offsetMax = new Vector2(-1, -1);
                    amount.color = ShowcasePalette.Text;
                }
            }

            _scroll = MythicUi.ScrollView(_root, "CardCatalogScroll", new Vector2(.025f, .245f), new Vector2(.975f, .718f), out var content);
            Content = content;
            if (LedgerInk.Ready) _scroll.gameObject.AddComponent<KeyboardScrollPane>().Initialize(_scroll);
            _cardButtons = new Button[CardSlots]; _cardCounts = new TMP_Text[CardSlots];
            _grid = Content.GetComponent<GridLayoutGroup>();
            _grid.cellSize = new Vector2(210, 220); _grid.spacing = new Vector2(10, 10);
            _viewport = _scroll.viewport;
            for (int i = 0; i < CardSlots; i++) CreateCard(i, content);
            _detail = MythicUi.ScrollText(_root, "SelectionDetail", "Select a card to inspect its server catalog description.",
                new Vector2(.035f, .015f), new Vector2(.97f, .23f), 16);
            if (LedgerInk.Ready)
            {
                _inkType = new LedgerInkType(_root);
                var detailScroll = _detail.GetComponentInParent<ScrollRect>();
                if (detailScroll != null) detailScroll.gameObject.AddComponent<KeyboardScrollPane>().Initialize(detailScroll);
            }

            _root.gameObject.SetActive(false);
            RefreshVisuals();
        }

        void CreateCard(int index, Transform parent)
        {
            var buttonRect = MythicUi.Rect(parent, "Card" + index.ToString("00"), Vector2.zero, Vector2.one);
            var background = buttonRect.gameObject.AddComponent<Image>();
            background.raycastTarget = true;
            PaperHallArt.Plate(background, "paper:plate.card");
            var button = buttonRect.gameObject.AddComponent<Button>(); button.targetGraphic = background;
            var colors = button.colors; colors.normalColor = ShowcasePalette.PanelRaised; colors.highlightedColor = ShowcasePalette.PanelStroke;
            colors.pressedColor = ShowcasePalette.GoldDim; colors.selectedColor = ShowcasePalette.GoldDim;
            colors.disabledColor = UiTheme.Current.SurfaceDisabled;
            if (LedgerInk.Ready)
            {
                // The edge and halo carry the gold. Keep the card dark under the ivory copy.
                colors.highlightedColor = colors.selectedColor = UiTheme.Current.SurfaceHover;
                colors.pressedColor = UiTheme.Current.SurfaceSelected;
            }
            button.colors = colors;
            int captured = index; button.onClick.AddListener(() => Select(captured));
            _cardButtons[index] = button;
            if (LedgerInk.Ready)
            {
                UiFocusHalo.Attach(button, UiTheme.Current.CornerRadius);
                button.gameObject.AddComponent<LedgerInkFocus>();
            }

            var display = CardDisplayCatalog.Get(index);
            var cardGlyph = MythicUi.Icon(buttonRect, "CardGlyph", GlyphFor(display.Tags), new Vector2(.02f, .56f), new Vector2(.26f, .98f));
            PaperHallArt.CardImage(cardGlyph, index);
            MythicUi.Text(buttonRect, "CardTitle", display.Title, new Vector2(.27f, .69f), new Vector2(.96f, .97f), 15,
                ShowcasePalette.Text);
            MythicUi.Text(buttonRect, "CardDescription", display.Description, new Vector2(.04f, .26f), new Vector2(.96f, .66f), 14,
                ShowcasePalette.MutedText);
            string tags = string.IsNullOrWhiteSpace(display.Tags) ? "CARD" : PlayerWords.CardTags(display.Tags).ToUpperInvariant();
            MythicUi.Text(buttonRect, "CardTags", tags, new Vector2(.04f, .035f), new Vector2(.76f, .25f), 11, ShowcasePalette.Gold);
            _cardCounts[index] = MythicUi.Text(buttonRect, "OwnedCount", LedgerInk.Ready ? "—" : "×0", new Vector2(.78f, .035f), new Vector2(.97f, .21f), 14,
                ShowcasePalette.Success, TextAlignmentOptions.MidlineRight);
            if (LedgerInk.Ready) LedgerInkType.PlaceCard(buttonRect);
        }

        static MythicGlyph GlyphFor(string tags)
        {
            if (tags == null) return MythicGlyph.Cards;
            if (tags.Contains("Physical")) return MythicGlyph.Sword;
            if (tags.Contains("Magic")) return MythicGlyph.Wand;
            if (tags.Contains("Heal")) return MythicGlyph.Health;
            if (tags.Contains("Block")) return MythicGlyph.Shield;
            if (tags.Contains("Execute") || tags.Contains("True_")) return MythicGlyph.Axe;
            if (tags.Contains("Slow") || tags.Contains("Ramping")) return MythicGlyph.Speed;
            if (tags.Contains("Wish")) return MythicGlyph.Wish;
            return MythicGlyph.Cards;
        }

        public void SetVisible(bool visible)
        {
            if (_root == null) return;
            _root.gameObject.SetActive(visible);
            if (visible && _scroll != null) _scroll.StopMovement();
        }

        /// <summary>Brings the drawer current. A closed drawer does nothing: <see cref="MatchHud"/> refreshes it once when it opens.</summary>
        public void Refresh(CollectionsView collections, SelfView me, float textScale = 1f)
        {
            if (_root == null || !_root.gameObject.activeSelf) return;
            textScale = Mathf.Clamp(float.IsNaN(textScale) || float.IsInfinity(textScale) ? 1f : textScale, .75f, 1.5f);
            if (!Mathf.Approximately(textScale, _textScale)) { _textScale = textScale; ApplyTextScale(); }

            bool changed = collections != null && (collections.HasBuild != _hasBuild || !SameCards(collections.Cards, collections.HasBuild) || !SameBoosts(collections.Boosts));
            if (changed)
            {
                _hasBuild = collections.HasBuild;
                Array.Clear(_cards, 0, _cards.Length); Array.Clear(_boosts, 0, _boosts.Length);
                for (int i = 0; i < Mathf.Min(_cards.Length, collections.Cards.Count); i++) _cards[i] = collections.Cards[i];
                for (int i = 0; i < Mathf.Min(_boosts.Length, collections.Boosts.Count); i++) _boosts[i] = collections.Boosts[i];
                RefreshCounts();
            }
            if (!SameSelf(me))
            {
                if (me == null)
                {
                    _hasSelf = false;
                    Set(_vitals, "Owner state unavailable"); Set(_status, _inkType != null ? "Waiting for player details" : "Waiting for an authoritative owner snapshot");
                }
                else
                {
                    _hasSelf = true; _lastSelfId = me.Id; _lastHp = me.Hp; _lastMaxHp = me.MaxHp; _lastBarrier = me.Barrier;
                    _lastStatus = (byte)me.Status; _lastWeapon = (byte)me.Weapon; _lastKills = me.Kills; _lastBounty = me.Bounty; _lastGv = me.Gv;
                    Set(_vitals, "HP " + me.Hp.ToString("0.#") + " / " + me.MaxHp.ToString("0.#") + "     Barrier " + me.Barrier.ToString("0.#"));
                    Set(_status, PlayerWords.Word(me.Status) + "  ·  " + me.Weapon + "  ·  " + me.Kills + " kills  ·  Bounty " + me.Bounty + "  ·  GV " + me.Gv);
                }
            }
        }

        bool SameCards(IReadOnlyList<byte> source, bool hasBuild)
        {
            if (!hasBuild) return source == null || source.Count == 0;
            if (source == null || source.Count != CardSlots) return false;
            for (int i = 0; i < CardSlots; i++) if (_cards[i] != source[i]) return false;
            return true;
        }
        bool SameBoosts(IReadOnlyList<byte> source)
        {
            if (source == null || source.Count == 0) return true;
            if (source.Count != _boosts.Length) return false;
            for (int i = 0; i < _boosts.Length; i++) if (_boosts[i] != source[i]) return false;
            return true;
        }
        bool SameSelf(SelfView b)
        {
            if (b == null) return !_hasSelf;
            return _hasSelf && _lastSelfId == b.Id && _lastHp == b.Hp && _lastMaxHp == b.MaxHp && _lastBarrier == b.Barrier &&
                _lastStatus == (byte)b.Status && _lastWeapon == (byte)b.Weapon && _lastKills == b.Kills && _lastBounty == b.Bounty && _lastGv == b.Gv;
        }

        void RefreshCounts()
        {
            for (int i = 0; i < _cards.Length; i++)
            {
                string value = _inkType != null && !_hasBuild ? "—" : "×" + _cards[i];
                if (_cardCounts[i] != null && _cardCounts[i].text != value) _cardCounts[i].text = value;
            }
            var boostRow = _root.Find("BoostStrip");
            if (boostRow != null)
                for (int i = 0; i < _boosts.Length; i++)
                {
                    var label = boostRow.Find("Boost" + i)?.GetComponentInChildren<TMP_Text>();
                    if (label != null)
                    {
                        label.text = BoostNames[i] + (_inkType == null ? " " + _boosts[i] : _hasBuild ? "\n" + _boosts[i] : "\n—");
                    }
                }
            if (_countLabel != null) _countLabel.text = _hasBuild ? "80 cards · live build" : "80 cards · awaiting build";
            RefreshVisuals();
        }

        void Select(int index)
        {
            if (index < 0 || index >= CardSlots) return;
            bool reset = _inkType != null && index != _selectedIndex;
            _selectedIndex = index;
            RefreshVisuals();
            if (!reset) return;
            var pane = _detail.GetComponentInParent<ScrollRect>();
            if (pane == null) return;
            pane.StopMovement();
            pane.verticalNormalizedPosition = 1f;
        }
        void RefreshVisuals()
        {
            if (_cardButtons == null) return;
            for (int i = 0; i < _cardButtons.Length; i++)
            {
                // The native button tint already multiplies the neutral paper. A second tint would crush the wash.
                var button = _cardButtons[i];
                if (button == null) continue;
                var colors = button.colors;
                colors.normalColor = i == _selectedIndex ? (LedgerInk.Ready ? UiTheme.Current.SurfaceSelected : ShowcasePalette.GoldDim) : ShowcasePalette.PanelRaised;
                button.colors = colors;
            }
            if (LedgerInk.Ready && _selectedIndex >= 0 && _selectedIndex < _cardButtons.Length)
            {
                var selected = (RectTransform)_cardButtons[_selectedIndex].transform;
                if (_selectedEdge == null) _selectedEdge = LedgerInk.Edge(selected);
                else
                {
                    _selectedEdge.transform.SetParent(selected, false);
                    _selectedEdge.transform.SetAsFirstSibling();
                    var edgeRect = _selectedEdge.rectTransform;
                    edgeRect.anchorMin = Vector2.zero; edgeRect.anchorMax = Vector2.one;
                    edgeRect.offsetMin = edgeRect.offsetMax = Vector2.zero;
                }
            }
            if (_detail != null)
            {
                var display = CardDisplayCatalog.Get(_selectedIndex);
                _detail.text = _selectedIndex < 0 ? (LedgerInk.Ready ? "Select a card to inspect it. Tab to a reading pane, then use arrows or Page Up / Down to scroll." : "Select a card to inspect its server catalog description.") :
                    display.Title + "  ·  " + display.Description + (string.IsNullOrEmpty(display.Tags) ? "" : "  ·  " + PlayerWords.CardTags(display.Tags));
            }
        }
        void ApplyTextScale()
        {
            MythicUi.ApplyTextScale(_root, _textScale);
            if (_inkType != null) FitGrid();
            else if (_grid != null) _grid.cellSize = new Vector2(_grid.cellSize.x, 220 * _textScale);
        }
        static void Set(TMP_Text text, string value) { if (text != null && text.text != value) text.text = value; }
        void LateUpdate() { if (_inkType == null || IsVisible) FitGrid(); }
        void FitGrid()
        {
            if (_grid == null || _viewport == null || _viewport.rect.width <= 0) return;
            if (_inkType != null)
            {
                _inkType.Fit();
                LedgerInkType.Grid(_grid, _viewport.rect.width, _textScale);
                return;
            }
            float cell = Mathf.Max(152, (_viewport.rect.width - _grid.padding.horizontal - _grid.spacing.x - 4) * .5f);
            if (!Mathf.Approximately(_grid.cellSize.x, cell)) _grid.cellSize = new Vector2(cell, _grid.cellSize.y);
        }
        void Close() { SetVisible(false); if (_onClose != null) _onClose(); }
    }

}
