using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Roguehalla.Client
{
    /// <summary>Two small illustrations for public catalogue selections. The atlas
    /// is first requested when the player opens the training console.</summary>
    internal sealed class TrainingPortraits
    {
        const int Columns = 6, Rows = 5;
        static readonly string[] Ids =
        {
            "emberImp", "cinderHound", "magmaBrute", "flameCaller", "wyrmling", "ashDrake",
            "bailiff", "chainWarden", "inquisitor", "pardoner", "executioner", "gaoler",
            "plagueRat", "bloatfly", "rotMonk", "miasmaWitch", "ratOgre", "poxBehemoth",
            "frostWisp", "iceGolem", "rimeStalker", "frostbowSentry", "glacialWarden", "avalancheTroll",
            "acolyte", "seraphShard", "penitent", "zealot", "bloodSaint", "archon",
        };

        readonly RawImage _model;
        readonly Image _augment;
        readonly TMP_Text _opponent, _card;
        readonly TrainingInkGraphic _halo;
        int _previousMob = -1, _previousCard = -1;
        bool _loaded;

        public TrainingPortraits(Transform mobs, TMP_Text opponent, Transform cards, TMP_Text augment)
        {
            opponent.gameObject.AddComponent<TrainingCaption>();
            augment.gameObject.AddComponent<TrainingCaption>();
            _opponent = opponent;
            _card = augment;
            var seat = Seat(mobs);
            _halo = seat.gameObject.AddComponent<TrainingInkGraphic>();
            _halo.SetMotif(TrainingInkGraphic.Motif.Halo);
            _model = MythicUi.Rect(seat, "PracticePortrait", Vector2.zero, Vector2.one).gameObject.AddComponent<RawImage>();
            _model.raycastTarget = false;
            _model.enabled = false;
            _augment = MythicUi.Rect(Seat(cards), "PracticeAugment", Vector2.zero, Vector2.one).gameObject.AddComponent<Image>();
            _augment.raycastTarget = false;
            _augment.preserveAspect = true;
            _augment.enabled = false;
            seat.gameObject.SetActive(false);
        }

        static RectTransform Seat(Transform row)
        {
            var slot = MythicUi.Rect(row, "PracticeSlot", new Vector2(.147f, .02f), new Vector2(.313f, .62f));
            var seat = MythicUi.Rect(slot, "PracticeSeal", Vector2.zero, Vector2.one);
            var fit = seat.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fit.aspectRatio = 1f;
            return seat;
        }

        static void Caption(TMP_Text label, bool hasArt)
        {
            label.rectTransform.anchorMin = new Vector2(hasArt ? .32f : .14f, .02f);
            label.textWrappingMode = TextWrappingModes.NoWrap;
            var style = label.GetComponent<MythicTextScale>();
            style.FitBox = true;
            style.MinSize = 13f;
            style.Refit();
        }

        public void Show(TrainingConsoleSelectors.MobChoice mob, byte card)
        {
            if (!_loaded)
            {
                _loaded = true;
                _model.texture = Resources.Load<Texture2D>("GuidanceInk/Bestiary");
            }
            int k = mob.Position;
            if (_previousMob != k)
            {
                _previousMob = k;
                bool found = _model.texture && k >= 0 && k < Ids.Length && Ids[k] == mob.Id;
                _model.enabled = found;
                _halo.gameObject.SetActive(found);
                if (found)
                {
                    _model.uvRect = new Rect((k % Columns) / (float)Columns, (Rows - 1 - k / Columns) / (float)Rows,
                        1f / Columns, 1f / Rows);
                    _halo.Region(k / Columns);
                }
                Caption(_opponent, found);
            }
            if (_previousCard == card) return;
            _previousCard = card;
            _augment.enabled = PaperHallArt.CardImage(_augment, card);
            Caption(_card, _augment.enabled);
        }
    }
}
