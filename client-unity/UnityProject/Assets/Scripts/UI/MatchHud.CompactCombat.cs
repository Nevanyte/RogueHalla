using Roguehalla.Net.Ui;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Roguehalla.Client
{
    /// <summary>Fits the combat controls and folded champion tab into the space left by the minimap.</summary>
    public sealed partial class MatchHud
    {
        CombatCompactFit _compactCombat;
        bool _compactCombatApplied;

        CombatCompactFit _foldedHead;
        string _potionCounts, _potionStatus, _windStatus;
        TMP_Text _healCaption;

        // Reserve only the room used by the closed champion tab. The minimap and
        // journal still own the opposite edge and the existing paired prompt lane.
        void FitLowerPanels(HudViewport viewport)
        {
            if (viewport.UiWidth <= 0) return;
            float width = HudLayout.ChampionWidth(viewport.UiWidth, viewport.Narrow);
            bool narrowHead = Bootstrap.UseSculpture && _championFolded && viewport.UiWidth < 1000f
                && _championHud != null && _inkPortrait != null;
            if (narrowHead)
            {
                width = Mathf.Min(width, 188f);
                if (_foldedHead == null)
                {
                    _foldedHead = new CombatCompactFit();
                    _foldedHead.Place((RectTransform)_championName.transform.parent, HudAnchor.TopLeft, 48, 5, 66, 18);
                    _foldedHead.Place((RectTransform)_damageWeapon.transform.parent, HudAnchor.TopLeft, 115, 5, 50, 18);
                    _foldedHead.Style(_championName, 13, 10, false);
                    _foldedHead.Style(_damageWeapon, 12, 9, false);
                }
            }
            else if (_foldedHead != null)
            {
                _foldedHead.Restore();
                _foldedHead = null;
            }
            if (_championHud != null) _championHud.sizeDelta = new Vector2(width, _championHud.sizeDelta.y);
            if (_weaponBar == null) return;
            float mm = HudLayout.MinimapSize(viewport.UiWidth, viewport.UiHeight, _uiPrefs != null ? _uiPrefs.MinimapScale : 1f);
            float scale = HudRegions.AbilityRowScale(viewport.UiWidth, ChampionLeft + width, viewport.UiWidth - HudLayout.MinimapGutter - mm);
            _weaponBar.localScale = new Vector3(scale, scale, 1f);
        }

        // The values come from the same owner inventory and timer key as the full
        // text. Compact words are only built when one of those values changes.
        void WriteCompactInventory()
        {
            if (_healText == null) return;
            var key = _potionKey;
            bool small = _compactCombatApplied;
            bool healing = !string.IsNullOrEmpty(_potionStatus);
            if (_healCaption != null) _healCaption.enabled = !(small && healing);
            if (small)
            {
                Set(_healText, key.Delivered ? key.Large + " L · " + key.Small + " S" : "— L · — S");
                string time = key.HealSec > 0 ? key.HealSec + "s" : "";
                Set(_healStatus, !healing ? "" : key.Healing == 1 && time.Length != 0 ? time :
                    "×" + key.Healing + (time.Length != 0 ? " " + time : ""));
                if (_windText != null)
                    Set(_windText, key.WindSec > 0 ? "+50% · " + key.WindSec + "s" : "Step on seal");
            }
            else
            {
                Set(_healText, _potionCounts ?? "— large · — small");
                Set(_healStatus, _potionStatus ?? "");
                if (_windText != null) Set(_windText, _windStatus ?? "Walk over emblems");
            }
            _healText.GetComponent<MythicTextScale>()?.Refit();
            if (_healStatus != null) _healStatus.GetComponent<MythicTextScale>()?.Refit();
            if (_windText != null) _windText.GetComponent<MythicTextScale>()?.Refit();
        }

        void FitCompactCombatStrip()
        {
            if (_weaponBar == null || _viewport.Scale <= 0f) return;
            bool compact = (!Application.isPlaying || Bootstrap.UseSculpture) && _viewport.Scale * _weaponBar.localScale.x < .87f;
            if (compact == _compactCombatApplied) return;
            _compactCombatApplied = compact;
            if (!compact) { _compactCombat?.Restore(); WriteCompactInventory(); return; }
            if (_compactCombat == null) _compactCombat = new CombatCompactFit();
            var fit = _compactCombat;
            const float bottom = RowRaise;
            for (int i = 0; i < 2; i++)
            {
                var slot = _slots[i];
                if (slot == null) continue;
                fit.Place((RectTransform)slot.transform, HudAnchor.BottomLeft, i == 0 ? 0 : 127, bottom, 67, 76);
                // A full dominant scaling line can take four rows on this tile.
                // Its existing hover and focus hint keeps the delivered numbers.
                fit.DetailInHint(_slotScaling[i]);
                if (_weaponIcons[i] != null) fit.Place(_weaponIcons[i].rectTransform, HudAnchor.TopCenter, 0, 5, 32, 32);
                fit.Label(_slotNames[i], 2, 38, 63, 27, 21, 16);
                if (_attackBars[i] != null)
                    fit.Place(_attackBars[i].rectTransform, HudAnchor.BottomLeft, 5, 4, 57, 3);
            }
            if (_swapChip != null)
            {
                var chip = (RectTransform)_swapChip.transform;
                fit.Place(chip, HudAnchor.BottomLeft, 73, bottom + 8, 48, 60);
                fit.Label(ChildLabel(chip, "Key"), 0, 2, 48, 29, 20, 16);
                fit.Label(ChildLabel(chip, "Caption"), 0, 31, 48, 25, 17, 14);
            }
            _wishAbilityTile?.CompactLayout(fit, 200, bottom);
            _questTiles[0]?.CompactLayout(fit, 288, bottom);
            _questTiles[1]?.CompactLayout(fit, 376, bottom);

            for (int i = 0; i < _spellMarks.Length; i++)
                if (_spellMarks[i] != null) fit.Place(_spellMarks[i].rectTransform, HudAnchor.TopLeft, 55, 3, 24, 24);

            if (_potionButton == null) return;
            var row = _potionButton.transform.parent as RectTransform;
            if (row == null) return;
            // Keep one line of large digits in the existing bottom inset. A live
            // healing timer takes the caption's place, leaving both counts visible.
            fit.Place(row, HudAnchor.BottomCenter, 0, -10, 458, 40);
            var heal = (RectTransform)_potionButton.transform;
            fit.Place(heal, HudAnchor.BottomLeft, 0, 0, 236, 40);
            if (_potionIcon != null) fit.Place(_potionIcon.rectTransform, HudAnchor.TopLeft, 6, 7, 25, 25);
            fit.Label(ChildLabel(heal, "Key"), 30, 0, 23, 40, 19, 18);
            _healCaption = ChildLabel(heal, "Name");
            fit.Label(_healCaption, 55, 1, 64, 38, 21, 16);
            fit.Label(_healStatus, 53, 1, 74, 38, 20, 13);
            fit.Label(_healText, 128, 1, 102, 38, 22, 15);
            var wind = row.Find("Wind") as RectTransform;
            if (wind != null)
            {
                fit.Place(wind, HudAnchor.BottomLeft, 242, 0, 216, 40);
                fit.Label(ChildLabel(wind, "Name"), 4, 1, 60, 38, 20, 16);
                fit.Label(_windText, 65, 1, 145, 38, 20, 15);
            }
            WriteCompactInventory();
        }

        static TMP_Text ChildLabel(Transform parent, string name)
        {
            var box = parent.Find(name);
            var label = box != null ? box.Find("Label") : null;
            return label != null ? label.GetComponent<TMP_Text>() : null;
        }
    }
}
