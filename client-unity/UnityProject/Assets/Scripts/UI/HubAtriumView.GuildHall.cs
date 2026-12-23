using System;
using UnityEngine;
using UnityEngine.UI;

namespace Roguehalla.Client
{
    /// <summary>Present the established walkable plan without moving or replacing its hit targets.</summary>
    public sealed partial class HubAtriumView
    {
        HallStage _hall;
        readonly WardrobeObserver _visitor = new WardrobeObserver();
        WardrobeLook _costume;
        TMPro.TMP_Text _inscription;

        internal void Wear(Net.AccountHubSnapshot snapshot, string owner)
        {
            var look = _visitor.Read(snapshot, owner);
            if (ReferenceEquals(look, _costume)) return;
            _costume = look;
            DisplayHall(true);
        }

        void Sign()
        {
            string title = _costume?.Title;
            if (!_inscription && !string.IsNullOrEmpty(title))
            {
                // Use the empty stone threshold so the title never crosses the playable room.
                _inscription = LaunchUi.Text(_room, "GuildTitle", 292, RoomH - 31, 312, 27, "", 16,
                    _hall.Enamel ? new Color32(254, 222, 148, 255) : new Color32(56, 26, 39, 255), TMPro.TextAlignmentOptions.Center, true, UiFontRole.Display);
                _inscription.raycastTarget = false;
                _inscription.richText = false;
                var fit = _inscription.GetComponent<MythicTextScale>();
                fit.MinSize = Mathf.Max(fit.MinSize, TextFloor / RoomScale);
            }
            if (_inscription)
            {
                _inscription.enabled = !string.IsNullOrEmpty(title);
                _inscription.text = title ?? string.Empty;
            }
        }
        bool _comparison;
        CanvasGroup _inlay;
        bool _trainingOffered = true;

        // The same button and focus halo remain. The physical carving carries
        // the identity on the plaques, so only the counters need a painted icon.
        void Letter(Station s)
        {
            bool selected = s.Kind == Kind.Pedestal && _faction == s.Faction;
            bool arena = s.Kind == Kind.Arena;
            bool counts = s.Kind == Kind.Counters;
            var b = s.Button;
            var rt = (RectTransform)b.transform;
            bool enamel = _hall.Enamel && !counts;
            var color = b.colors;
            color.normalColor = !s.Available ? new Color(.28f, .21f, .26f, .27f) :
                selected ? new Color(1, .79f, .22f, .11f) : Color.clear;
            color.highlightedColor = new Color(1, .89f, .55f, enamel ? .17f : .44f);
            color.selectedColor = new Color(.99f, .75f, .38f, enamel ? .19f : .45f);
            color.pressedColor = new Color(.98f, .48f, .16f, enamel ? .23f : .43f);
            color.disabledColor = new Color(.27f, .21f, .29f, .24f);
            b.colors = color;
            b.targetGraphic.color = Color.white;
            if (!Application.isPlaying) b.targetGraphic.canvasRenderer.SetColor(color.normalColor);
            var gloss = b.transform.Find("Gloss");
            if (gloss) gloss.gameObject.SetActive(false);
            var shadow = b.GetComponent<Shadow>();
            if (shadow) shadow.enabled = false;
            HudUi.SetFrame(rt, selected ? (Color)(enamel ? new Color32(246, 190, 85, 255) : new Color32(125, 58, 23, 255)) : Color.clear);
            var face = s.NameText;
            face.color = enamel ? new Color32(255, 242, 212, 255) : new Color32(49, 24, 39, 255);
            s.HintText.color = enamel ? new Color32(243, 205, 138, 255) : new Color32(65, 34, 39, 255);
            if (s.IconImage)
            {
                s.IconImage.enabled = counts;
                if (counts) s.IconImage.color = new Color32(111, 51, 30, 255);
            }
            if (counts && !_inlay) _inlay = b.gameObject.AddComponent<CanvasGroup>();
            if (s.Kind == Kind.Pedestal)
            {
                // The bottom half of the pedestal is reserved for the two lines.
                HudUi.Place((RectTransform)face.transform.parent, HudAnchor.TopLeft, 0, 34, s.W, 15);
                HudUi.Place((RectTransform)s.HintText.transform.parent, HudAnchor.TopLeft, 0, 51, s.W, 13);
                s.HintText.fontStyle |= TMPro.FontStyles.Bold;
            }
            if (arena)
            {
                HudUi.Place((RectTransform)face.transform.parent, HudAnchor.TopLeft, 24, enamel ? 3 : 0, s.W - 48, enamel ? 22 : 24);
                HudUi.Place((RectTransform)s.HintText.transform.parent, HudAnchor.TopLeft, 24, enamel ? 26 : 22, s.W - 48, enamel ? 16 : 18);
                face.alignment = s.HintText.alignment = TMPro.TextAlignmentOptions.Center;
            }
            ShapeStation(s);
            if (s.Kind == Kind.Pedestal)
            {
                // Re-lettering a pedestal (a faction pick, start-up) sizes its words again, floor included.
                Resize(face, 13f);
                Resize(s.HintText, 11f);
            }
        }

        static void Resize(TMPro.TMP_Text label, float size)
        {
            var fit = label.GetComponent<MythicTextScale>();
            fit.BaseSize = size;
            fit.Refit();
        }

        void ClearAisle()
        {
            if (!_inlay) return;
            // The counters are walkable. Fade only their painted sign when
            // the avatar passes underneath. Its original button stays live.
            Vector2 p = AvatarPosition;
            float dx = Mathf.Max(Mathf.Abs(p.x - 448) - 152, 0);
            float dy = Mathf.Max(Mathf.Abs(p.y - 309) - 37, 0);
            float d = Mathf.Sqrt(dx * dx + dy * dy);
            float strength = Mathf.SmoothStep(.21f, 1, d / 22);
            if (Mathf.Abs(_inlay.alpha - strength) > .001f) _inlay.alpha = strength;
        }

        void DisplayHall(bool force = false)
        {
            if (!_initialized || !IsVisible) return;
            if (_comparison || Application.isPlaying && !Bootstrap.UseSculpture)
            {
                ShowFlatHall();
                return;
            }
            try
            {
                bool first = !_hall;
                if (first)
                {
                    var room = HudUi.Inset(_room, "Guild Hall", 0, 0, 0, 0);
                    var view = room.gameObject.AddComponent<RawImage>();
                    view.raycastTarget = false;
                    room.SetSiblingIndex(_room.Find("Floor").GetSiblingIndex() + 1);
                    _hall = room.gameObject.AddComponent<HallStage>();
                    _hall.Open(view);
                }
                var options = ShowcaseSettings.Current;
                _hall.Wear(_costume);
                Sign();
                _hall.Draw(AvatarPosition, _faction, _trainingOffered, Time.unscaledTime,
                    options && options.ReducedMotion, force);
                if (first)
                {
                    _avatar.gameObject.SetActive(false);
                    foreach (var station in _stations) Letter(station);
                }
                ClearAisle();
            }
            catch (Exception e)
            {
                _comparison = true;
                ShowFlatHall();
                if (_hall)
                {
                    _hall.gameObject.SetActive(false);
                    SculptureCache.Free(_hall.gameObject);
                }
                _avatar.gameObject.SetActive(true);
                foreach (var station in _stations) RefreshStation(station);
                Debug.LogWarning("Falling back to the flat Guild Hall. " + e.Message);
            }
        }
    }
}
