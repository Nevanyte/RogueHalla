using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using UnityEngine;
using UnityEngine.UI;

namespace Roguehalla.Client
{
    /// <summary>Lazy native sprites for the stat row, champion crests and brushwork on owner health.</summary>
    internal static class InkHudArt
    {
        // These are visual slots. Boost, trophy and gained-stat orders are different.
        internal enum Part
        {
            Health, Barrier, Ghost, Hurt, Last, Trough, Plate, Champion, Seal,
            Fire, Sentenced, Plague, Frost, Holy
        }

        static readonly Sprite[] Marks = new Sprite[36], Layers = new Sprite[14];
        static Texture2D _stats, _vitals;
        static bool _triedStats, _triedVitals;

        internal static bool Enabled => !Application.isPlaying || Bootstrap.UseSculpture;

        static Texture2D Sheet(ref Texture2D page, ref bool tried, string path, int height)
        {
            if (page != null || tried) return page;
            tried = true;
            page = Resources.Load<Texture2D>(path);
            if (page != null && (page.width != 1024 || page.height != height)) page = null;
            return page;
        }

        static Sprite Cut(Texture2D texture, int x, int y, int w, int h, string name, int border = 0, float density = 200f)
        {
            var rect = new Rect(x, texture.height - y - h, w, h);
            var s = Sprite.Create(texture, rect, new Vector2(.5f, .5f), density, 0, SpriteMeshType.FullRect,
                new Vector4(border, border, border, border));
            s.name = "Ink HUD / " + name;
            s.hideFlags = HideFlags.HideAndDontSave;
            return s;
        }

        internal static Sprite Stat(int index, bool neutral = false, bool large = false) =>
            StatMark(index, neutral, large, false);

        // SpriteRenderer draws the whole mark at one unit before the camp row applies its own scale.
        // Share the tintable pixels with the HUD, keeping separate sprites for the two densities.
        internal static Sprite CampStat(int index) => StatMark(index, true, false, true);

        static Sprite StatMark(int index, bool neutral, bool large, bool world)
        {
            if ((uint)index >= 9 || !Enabled) return null;
            int slot = index + (world ? 27 : large ? 18 : neutral ? 9 : 0);
            if (Marks[slot] != null) return Marks[slot];
            var page = Sheet(ref _stats, ref _triedStats, "InkHud/Stats", 176);
            if (page == null) return null;
            int size = large ? 100 : 50;
            int x = 8 + index * 112 + (neutral && !large ? 55 : 0);
            return Marks[slot] = Cut(page, x, large ? 8 : 120, size, size, "Stat " + slot, density: world ? size : 200f);
        }

        internal static Sprite Boost(BoostId key) => Stat(key switch
        {
            BoostId.Ad => 0, BoostId.Ap => 1, BoostId.AttackSpeed => 3, BoostId.Lifesteal => 4,
            BoostId.MaxHp => 5, BoostId.Armor => 6, BoostId.Shield => 7, BoostId.MoveSpeed => 8,
            _ => -1
        }, true);

        internal static Sprite Trophy(TrophyStatKey key) => Stat(key switch
        {
            TrophyStatKey.Ad => 0, TrophyStatKey.Ap => 1, TrophyStatKey.Damage => 2,
            TrophyStatKey.AttackSpeed => 3, TrophyStatKey.Leech => 4, TrophyStatKey.Health => 5,
            TrophyStatKey.Armor => 6, TrophyStatKey.Mr => 7, TrophyStatKey.Speed => 8,
            _ => -1
        }, true);

        internal static Sprite Get(Part part)
        {
            int i = (int)part;
            if (!Enabled || (uint)i >= Layers.Length) return null;
            if (Layers[i] != null) return Layers[i];
            var page = Sheet(ref _vitals, ref _triedVitals, "InkHud/Vitals", 512);
            if (page == null) return null;
            string label = part.ToString();
            if (i < 5) return Layers[i] = Cut(page, 8, 8 + 36 * i, 496, 28, label);
            return Layers[i] = part switch
            {
                Part.Trough => Cut(page, 8, 190, 496, 36, label, 11),
                Part.Plate => Cut(page, 520, 8, 496, 176, label, 24),
                Part.Champion => Cut(page, 520, 192, 496, 136, label, 22),
                Part.Seal => Cut(page, 8, 234, 52, 46, label),
                _ => Cut(page, 70 + 86 * (i - (int)Part.Fire), 242, 80, 80, label)
            };
        }

        internal static void Frame(Image image, Part part)
        {
            var sprite = Get(part);
            if (image == null || sprite == null) return;
            image.sprite = sprite;
            image.color = Color.white;
            image.type = Image.Type.Sliced;
            var border = image.transform.Find("Frame");
            var gloss = image.transform.Find("Gloss");
            if (border) border.gameObject.SetActive(false);
            if (gloss) gloss.gameObject.SetActive(false);
        }

        internal static void Fill(Image image, Sprite sprite)
        {
            if (image == null || sprite == null) return;
            if (image.sprite != sprite) image.sprite = sprite;
            if (image.color != Color.white) image.color = Color.white;
        }
    }
}
