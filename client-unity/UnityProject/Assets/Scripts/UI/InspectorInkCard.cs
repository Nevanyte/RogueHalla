using System.Collections.Generic;
using Roguehalla.Net;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Roguehalla.Client
{
    /// <summary>Passive art for the lines already approved by InspectorCard.Build.</summary>
    internal sealed class InspectorInkCard
    {
        const float Pad = 10f, Gutter = 25f, Mark = 18f, Gap = 3f;
        readonly RectTransform _root;
        readonly InspectorInkEdge _edge;
        readonly TMP_Text[] _labels = new TMP_Text[4];
        readonly Image[] _marks = new Image[4];
        readonly Image _trough, _health;
        int _count;
        float _share;

        internal InspectorInkCard(RectTransform parent)
        {
            _root = HudUi.Inset(parent, "Inspector pigments", 0, 0, 0, 0);
            _edge = _root.gameObject.AddComponent<InspectorInkEdge>();
            _edge.raycastTarget = false;
            for (int i = 0; i < _labels.Length; i++)
            {
                var mark = HudUi.At(_root, "Mark " + i, Pad, Pad, Mark, Mark).gameObject.AddComponent<Image>();
                mark.raycastTarget = false; mark.preserveAspect = true; _marks[i] = mark;
                var rect = HudUi.At(_root, "Line " + i, Pad + Gutter, Pad, 100, 24);
                var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
                label.font = UiTheme.Current.Font(UiFontRole.Body);
                label.richText = false; label.raycastTarget = false;
                label.alignment = TextAlignmentOptions.TopLeft;
                label.textWrappingMode = TextWrappingModes.Normal;
                label.overflowMode = TextOverflowModes.Overflow;
                label.margin = Vector4.zero; label.enableAutoSizing = false;
                _labels[i] = label;
            }
            _trough = HudUi.At(_root, "Health ground", 0, 0, 100, 5).gameObject.AddComponent<Image>();
            _health = HudUi.At(_trough.transform, "Health ink", 0, 0, 100, 5).gameObject.AddComponent<Image>();
            _health.rectTransform.anchorMin = Vector2.zero; _health.rectTransform.anchorMax = Vector2.one;
            _health.rectTransform.offsetMin = _health.rectTransform.offsetMax = Vector2.zero;
            _trough.raycastTarget = _health.raycastTarget = false;
            _health.type = Image.Type.Filled; _health.fillMethod = Image.FillMethod.Horizontal;
            _health.fillOrigin = (int)Image.OriginHorizontal.Left;
            _root.gameObject.SetActive(false);
        }

        // The caller has already passed the model's visibility check. Reject inconsistent
        // lines or missing artwork so the original text-only card can be used unchanged.
        internal bool Set(in InterpActor row, IReadOnlyList<string> lines)
        {
            if (lines == null || lines.Count < 2 || lines.Count > 4 ||
                !row.Faction.HasValue || (uint)(int)row.Faction.Value >= 5) return false;
            int a = StatIndex(row.TopStat1), b = StatIndex(row.TopStat2);
            if (2 + (a >= 0 ? 1 : 0) + (b >= 0 ? 1 : 0) != lines.Count) return false;
            var crest = InkHudArt.Get((InkHudArt.Part)((int)InkHudArt.Part.Fire + (int)row.Faction.Value));
            var weapon = row.Weapon.HasValue ? MatchInkArt.Weapon(row.Weapon.Value) : crest;
            var health = InkHudArt.Stat(5);
            var trough = InkHudArt.Get(InkHudArt.Part.Trough);
            var fill = InkHudArt.Get(InkHudArt.Part.Health);
            var first = a >= 0 ? InkHudArt.Stat(a) : null;
            var second = b >= 0 ? InkHudArt.Stat(b) : null;
            if (weapon == null || health == null || trough == null || fill == null ||
                (a >= 0 && first == null) || (b >= 0 && second == null)) return false;
            _marks[0].sprite = weapon; _marks[1].sprite = health;
            int next = 2;
            if (a >= 0) _marks[next++].sprite = first;
            if (b >= 0) _marks[next++].sprite = second;
            _trough.sprite = trough; _health.sprite = fill;
            _health.fillAmount = Mathf.Clamp01(row.HpPct / 100f);
            _share = _health.fillAmount; _count = lines.Count;
            _edge.SetTone(UiTheme.Current.FactionColor((int)row.Faction.Value));
            for (int i = 0; i < _labels.Length; i++)
            {
                bool shown = i < _count;
                _labels[i].gameObject.SetActive(shown); _marks[i].gameObject.SetActive(shown);
                if (!shown) continue;
                _labels[i].text = lines[i];
                _labels[i].fontStyle = i == 0 ? FontStyles.Bold : FontStyles.Normal;
                _labels[i].color = i == 0 ? new Color32(246, 226, 179, 255) : UiTheme.Current.TextPrimary;
                _marks[i].color = Color.white;
            }
            _trough.gameObject.SetActive(true);
            return true;
        }

        internal static int StatIndex(StatKey? key)
        {
            if (!key.HasValue) return -1;
            switch (key.Value)
            {
                case StatKey.Ad: return 0;
                case StatKey.Ap: return 1;
                case StatKey.Damage: return 2;
                case StatKey.Health: return 5;
                case StatKey.AttackSpeed: return 3;
                case StatKey.Armor: return 6;
                case StatKey.Mr: return 7;
                case StatKey.Speed: return 8;
                case StatKey.Leech: return 4;
                default: return -1;
            }
        }

        internal float Arrange(float width, float size)
        {
            _root.gameObject.SetActive(true);
            float y = Pad, textWidth = Mathf.Max(1f, width - Gutter - 2f * Pad);
            _edge.BeginRows();
            for (int i = 0; i < _count; i++)
            {
                var label = _labels[i]; label.fontSize = size;
                float height = Mathf.Max(Mark, Mathf.Ceil(label.GetPreferredValues(label.text, textWidth, 0f).y));
                HudUi.Place(label.rectTransform, HudAnchor.TopLeft, Pad + Gutter, y, textWidth, height);
                HudUi.Place(_marks[i].rectTransform, HudAnchor.TopLeft, Pad, y + 1f, Mark, Mark);
                y += height;
                if (i == 1)
                {
                    HudUi.Place(_trough.rectTransform, HudAnchor.TopLeft, Pad + Gutter, y + 1f, textWidth, 5f);
                    y += 7f;
                }
                _edge.Row(y + 1f);
                y += Gap;
            }
            _edge.SetVerticesDirty();
            return Mathf.Ceil(y - Gap + Pad);
        }

        internal void Hide() { _root.gameObject.SetActive(false); }
    }

}
