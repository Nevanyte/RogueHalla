using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Roguehalla.Client
{
    /// <summary>Optional painted edges for the native chest controls.</summary>
    internal static class LootInkArt
    {
        static Sprite _edge, _seal;
        static bool _tried;

        internal static bool Available
        {
            get
            {
                if (!Bootstrap.UseSculpture) return false;
                if (_tried) return _edge != null && _seal != null;
                _tried = true;
                var page = Resources.Load<Texture2D>("LootInk/Edge");
                if (page == null) return false;
                if (page.width != 512 || page.height != 192)
                {
                    Resources.UnloadAsset(page);
                    return false;
                }
                var stamp = Resources.Load<Texture2D>("LootInk/Seal");
                if (stamp == null || stamp.width != 64 || stamp.height != 64)
                {
                    if (stamp != null) Resources.UnloadAsset(stamp);
                    Resources.UnloadAsset(page);
                    return false;
                }
                _seal = Sprite.Create(stamp, new Rect(0, 0, 64, 64), new Vector2(.5f, .5f), 100f);
                _seal.name = "Loot vermilion seal";
                _seal.hideFlags = HideFlags.HideAndDontSave;
                _edge = Sprite.Create(page, new Rect(0, 0, 512, 192), new Vector2(.5f, .5f), 200f, 0,
                    SpriteMeshType.FullRect, new Vector4(28, 28, 28, 28));
                _edge.name = "Loot ink edge";
                _edge.hideFlags = HideFlags.HideAndDontSave;
                return true;
            }
        }

        /// <summary>Place a non-interactive wash behind the native labels and above the button fill.</summary>
        internal static void Edge(RectTransform parent)
        {
            if (parent == null || !Available) return;
            var go = new GameObject("Loot ink edge", typeof(RectTransform), typeof(Image));
            var r = (RectTransform)go.transform;
            r.SetParent(parent, false);
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
            r.offsetMin = r.offsetMax = Vector2.zero;
            r.SetAsFirstSibling();
            var image = go.GetComponent<Image>();
            image.sprite = _edge; image.type = Image.Type.Sliced;
            image.color = Color.white; image.raycastTarget = false;
        }

        /// <summary>Place the small carved seal in the chest heading.</summary>
        internal static void Seal(RectTransform parent)
        {
            if (parent == null || !Available || _seal == null) return;
            var go = new GameObject("Loot seal", typeof(RectTransform), typeof(Image));
            var r = (RectTransform)go.transform;
            r.SetParent(parent, false);
            r.anchorMin = new Vector2(.04f, .925f); r.anchorMax = new Vector2(.10f, .995f);
            r.offsetMin = r.offsetMax = Vector2.zero;
            r.SetAsFirstSibling();
            var image = go.GetComponent<Image>();
            image.sprite = _seal; image.preserveAspect = true; image.raycastTarget = false;
        }

        /// <summary>Allow the same field fitter as the HUD to keep multiline quest labels within their native bounds.</summary>
        internal static void FitQuest(Transform parent)
        {
            if (!Available) return;
            foreach (var fit in parent.GetComponentsInChildren<MythicTextScale>(true))
            {
                var text = fit.GetComponent<TMP_Text>();
                if (text == null || fit.FitBox) continue;
                // TMP rounds preferred height to hundredths. Keep a fractional pixel clear of the lower line.
                var margin = text.margin;
                margin.w -= .15f;
                text.margin = margin;
                fit.FitBox = true;
                fit.MinSize = 10f;
                fit.Apply(ShowcaseSettings.Current != null ? ShowcaseSettings.Current.TextScale : 1f);
            }
        }

        /// <summary>The stat palette follows boost order. Damage has its own colour on the gains row.</summary>
        static Color TrophyTone(TrophyStatKey key)
        {
            int boost = key switch
            {
                TrophyStatKey.Ad => (int)BoostId.Ad, TrophyStatKey.Ap => (int)BoostId.Ap,
                TrophyStatKey.Armor => (int)BoostId.Armor, TrophyStatKey.Mr => (int)BoostId.Shield,
                TrophyStatKey.Health => (int)BoostId.MaxHp, TrophyStatKey.AttackSpeed => (int)BoostId.AttackSpeed,
                TrophyStatKey.Speed => (int)BoostId.MoveSpeed, TrophyStatKey.Leech => (int)BoostId.Lifesteal,
                _ => -1
            };
            return boost < 0 ? UiTheme.Current.Danger : UiTheme.Current.StatColor(boost);
        }

        /// <summary>Use the stat family for boosts and trophies, retaining the card's existing identity art.</summary>
        internal static void Mark(Image badge, RewardOptionView option)
        {
            if (badge == null) return;
            Sprite sprite = null;
            if (!option.Card.HasValue && option.Boost.HasValue) sprite = InkHudArt.Boost(option.Boost.Value);
            else if (!option.Card.HasValue && option.KillKey.HasValue) sprite = InkHudArt.Trophy(option.KillKey.Value);
            if (sprite == null) { PaperHallArt.Chest(badge, option); return; }
            Color color = option.Boost.HasValue ? UiTheme.Current.StatColor((int)option.Boost.Value)
                : TrophyTone(option.KillKey.Value);
            if (option.Taken) color.a *= .46f;
            PaperHallArt.Paint(badge, sprite, color);
        }
    }
}
