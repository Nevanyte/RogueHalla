using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using UnityEngine;
using UnityEngine.UI;

namespace Roguehalla.Client
{
    /// <summary>Optional ledger brushwork and stat identities. Decorations never receive input.</summary>
    internal static class LedgerInk
    {
        static Sprite _edge, _wash;
        static bool _tried;

        internal static bool Ready
        {
            get
            {
                if (!Bootstrap.UseSculpture) return false;
                if (_tried) return _edge != null && _wash != null && InkHudArt.Get(InkHudArt.Part.Plate) != null;
                _tried = true;
                var page = Resources.Load<Texture2D>("LedgerInk/Edge");
                if (page == null) return false;
                if (page.width != 512 || page.height != 192) { Resources.UnloadAsset(page); return false; }
                if (InkHudArt.Get(InkHudArt.Part.Plate) == null) { Resources.UnloadAsset(page); return false; }
                var wash = Resources.Load<Texture2D>("LedgerInk/Wash");
                if (wash == null || wash.width != 256 || wash.height != 256)
                {
                    if (wash != null) Resources.UnloadAsset(wash);
                    Resources.UnloadAsset(page);
                    return false;
                }
                _wash = Sprite.Create(wash, new Rect(0, 0, 256, 256), new Vector2(.5f, .5f), 200f, 0,
                    SpriteMeshType.FullRect, new Vector4(24, 24, 24, 24));
                _wash.name = "Ledger indigo wash";
                _wash.hideFlags = HideFlags.HideAndDontSave;
                _edge = Sprite.Create(page, new Rect(0, 0, 512, 192), new Vector2(.5f, .5f), 200f, 0,
                    SpriteMeshType.FullRect, new Vector4(28, 28, 28, 28));
                _edge.name = "Ledger ink edge";
                _edge.hideFlags = HideFlags.HideAndDontSave;
                return true;
            }
        }

        /// <summary>Paint a panel while leaving the native children and hit area intact.</summary>
        internal static void Panel(RectTransform rect)
        {
            if (rect == null || !Ready) return;
            var image = rect.GetComponent<Image>();
            if (image != null)
            {
                image.sprite = _wash; image.type = Image.Type.Sliced; image.color = Color.white;
                var frame = image.transform.Find("Frame");
                var gloss = image.transform.Find("Gloss");
                if (frame != null) frame.gameObject.SetActive(false);
                if (gloss != null) gloss.gameObject.SetActive(false);
            }
            Edge(rect);
        }

        internal static Image Edge(RectTransform parent)
        {
            if (parent == null || !Ready) return null;
            var go = new GameObject("Ledger brush edge", typeof(RectTransform), typeof(Image));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            rect.SetAsFirstSibling();
            var image = go.GetComponent<Image>();
            image.sprite = _edge; image.type = Image.Type.Sliced; image.raycastTarget = false;
            return image;
        }

        internal static void HeaderSeal(RectTransform parent)
        {
            if (parent == null || !Ready) return;
            if (LootInkArt.Available)
            {
                LootInkArt.Seal(parent);
                var seal = (RectTransform)parent.Find("Loot seal");
                seal.name = "Ledger seal";
                seal.anchorMin = new Vector2(.014f, .937f);
                seal.anchorMax = new Vector2(.074f, .982f);
                return;
            }
            var sprite = InkHudArt.Get(InkHudArt.Part.Seal);
            if (sprite == null) return;
            var go = new GameObject("Ledger seal", typeof(RectTransform), typeof(Image));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0, 1);
            rect.pivot = new Vector2(0, 1);
            rect.sizeDelta = new Vector2(34, 34); rect.anchoredPosition = new Vector2(12, -12);
            var image = go.GetComponent<Image>();
            image.sprite = sprite; image.preserveAspect = true; image.raycastTarget = false;
        }

        internal static Sprite Boost(BoostId boost)
        {
            if (!Ready) return null;
            int slot = boost switch
            {
                BoostId.Ad => 0, BoostId.Ap => 1, BoostId.AttackSpeed => 3, BoostId.Lifesteal => 4,
                BoostId.MaxHp => 5, BoostId.Armor => 6, BoostId.Shield => 7, BoostId.MoveSpeed => 8, _ => -1
            };
            return InkHudArt.Stat(slot);
        }

        internal static Sprite Stat(TradeStat stat)
        {
            if (!Ready) return null;
            int slot = stat switch
            {
                TradeStat.Ad => 0, TradeStat.Ap => 1, TradeStat.AttackSpeed => 3,
                TradeStat.MaxHp => 5, TradeStat.Armor => 6, TradeStat.Shield => 7,
                TradeStat.MoveSpeed => 8, _ => -1
            };
            return InkHudArt.Stat(slot);
        }

        /// <summary>Add a passive, fixed-size stat stamp at the left of a text row.</summary>
        internal static void Mark(RectTransform parent, Sprite sprite, float x, float size)
        {
            if (parent == null || sprite == null || !Ready) return;
            var go = new GameObject("Ledger stat", typeof(RectTransform), typeof(Image));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0, .5f);
            rect.pivot = new Vector2(0, .5f);
            rect.sizeDelta = new Vector2(size, size); rect.anchoredPosition = new Vector2(x, 0);
            var image = go.GetComponent<Image>();
            image.sprite = sprite; image.preserveAspect = true; image.raycastTarget = false;
        }

        internal static void Offer(RectTransform row, TradeStat cost, TradeStat gain)
        {
            if (!Ready) return;
            Mark(row, Stat(cost), 9, 30);
            Mark(row, Stat(gain), 41, 30);
        }
    }
}
