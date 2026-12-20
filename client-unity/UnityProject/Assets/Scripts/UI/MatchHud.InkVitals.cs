using Roguehalla.Net;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Part = Roguehalla.Client.InkHudArt.Part;

namespace Roguehalla.Client
{
    /// <summary>Paint the delivered owner state. Retain the native text, fill anchors and click targets.</summary>
    public sealed partial class MatchHud
    {
        Image _inkPortrait;
        bool _strokeHealth;

        internal static bool InitialFold(bool sculpted, bool stored, bool remembered)
            => stored ? remembered : sculpted;

        void RestoreReadoutFolds()
        {
            var gains = InitialFold(Bootstrap.UseSculpture, PlayerPrefs.HasKey(UiDisplayPreferences.GainsFoldedKey),
                UiDisplayPreferences.GainsFoldedStored);
            var champion = InitialFold(Bootstrap.UseSculpture, PlayerPrefs.HasKey(UiDisplayPreferences.ChampionFoldedKey),
                UiDisplayPreferences.ChampionFoldedStored);
            ApplyFolds(gains, champion);
        }

        void PaintOwnerHealth()
        {
            var red = InkHudArt.Get(Part.Health);
            if (!red) return;
            _strokeHealth = true;
            InkHudArt.Frame(_vitalsPanel.GetComponent<Image>(), Part.Plate);
            InkHudArt.Frame(_hpTrough, Part.Trough);
            var bar = _hpTrough.rectTransform;
            HudUi.Place(bar, HudAnchor.TopLeft, 24, -.5f, PlateInner - 24, 16);
            // The server percentages are still written by OwnerVitalFills.
            InkHudArt.Fill(_healthBarFill.GetComponent<Image>(), red);
            InkHudArt.Fill(_barrierBarFill.GetComponent<Image>(), InkHudArt.Get(Part.Barrier));
            InkHudArt.Fill(_healthGhostFill.GetComponent<Image>(), InkHudArt.Get(Part.Ghost));
            HudUi.Place((RectTransform)_hpValue.transform.parent, HudAnchor.TopLeft, 28, 0, PlateInner - 32, 15);
            _hpValue.alignment = TextAlignmentOptions.Midline;
            _hpValue.color = UiTheme.Current.TextPrimary;
            var seal = (RectTransform)_healthRow.Find("HpLabel");
            HudUi.Place(seal, HudAnchor.TopLeft, 0, -.5f, 21, 16);
            var stamp = seal.gameObject.AddComponent<Image>();
            stamp.raycastTarget = false;
            stamp.sprite = InkHudArt.Get(Part.Seal);
            var caption = seal.GetComponentInChildren<TMP_Text>(true);
            caption.alignment = TextAlignmentOptions.Midline;
            caption.color = UiTheme.Current.TextPrimary;
        }

        void WriteHealthTone(Image fill, float share, UiTheme theme)
        {
            if (!_strokeHealth)
            {
                fill.color = share <= .18f ? theme.Danger : share <= .35f ? theme.Warning : theme.Success;
                return;
            }
            var key = share <= .18f ? Part.Last : share <= .35f ? Part.Hurt : Part.Health;
            InkHudArt.Fill(fill, InkHudArt.Get(key));
        }

        static Image StatMark(RectTransform cell, int slot, MythicGlyph fallback)
        {
            var mark = InkHudArt.Stat(slot, true);
            if (!mark) return MythicUi.Icon(cell, "StatIcon", fallback, 13f);
            var image = HudUi.At(cell, "StatIcon", 0, 0, 13f, 13f).gameObject.AddComponent<Image>();
            image.sprite = mark;
            image.preserveAspect = true;
            image.raycastTarget = false;
            return image;
        }

        void PaintChampionHeader()
        {
            if (!InkHudArt.Get(Part.Champion)) return;
            InkHudArt.Frame(_championHud.GetComponent<Image>(), Part.Champion);
            var box = HudUi.At(_championHud, "InkPortrait", 4, 2, 24, 24);
            _inkPortrait = box.gameObject.AddComponent<Image>();
            _inkPortrait.preserveAspect = true;
            _inkPortrait.raycastTarget = false;
            _inkPortrait.color = UiTheme.Current.TextPrimary;
            _inkPortrait.enabled = false;
            HudUi.Place(_championIcon.rectTransform, HudAnchor.TopLeft, 30, 6, 16, 16);
            HudUi.Place((RectTransform)_championName.transform.parent, HudAnchor.TopLeft, 49, 6, 85, 16);
        }

        void WriteChampionEmblem(int faction, UiTheme theme)
        {
            if (_championIcon == null) return;
            var index = Mathf.Clamp(faction, 0, 4);
            var crest = InkHudArt.Get((Part)((int)Part.Fire + index));
            if (!crest) crest = MapGlyphs.Sprite(LaunchCopy.Houses[index].Shape);
            if (_championIcon.sprite != crest) _championIcon.sprite = crest;
            _championIcon.color = theme.FactionColor(faction);
            if (_inkPortrait == null) return;
            var head = HubInkPortraits.Get(faction);
            if (_inkPortrait.sprite != head)
            {
                _inkPortrait.sprite = head;
                _inkPortrait.color = head != null ? Color.white : theme.TextPrimary;
            }
            if (_inkPortrait.enabled != (head != null)) _inkPortrait.enabled = head != null;
        }
    }
}
