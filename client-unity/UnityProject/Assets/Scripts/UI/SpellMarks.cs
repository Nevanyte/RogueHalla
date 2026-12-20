using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Dedicated corner art. This table uses public Award IDs and the existing wall variant.</summary>
    internal static class SpellMarks
    {
        const int Width = 256, Size = 48, Step = 50, Margin = 4;
        static readonly Sprite[] Marks = new Sprite[25];
        static Texture2D _page;
        static bool _tried;
        static Sprite _wallPortrait;
        static bool _portraitTried;

        internal static Sprite Award(byte id)
        {
            switch (id)
            {
                case 0: return At(6, "WardensCage");
                case 2: return At(7, "Hook");
                case 3: return At(8, "ShoulderCharge");
                case 4: return At(9, "Tornado");
                case 5: return At(10, "Turret");
                case 6: return At(11, "RebirthEgg");
                case 7: return At(12, "Warhorn");
                case 8: return At(13, "Smite");
                case 9: return At(14, "SpellShield");
                case 12: return At(15, "ForgetMeNotSeed");
                case 13: return At(16, "SwapStick");
                case 15: return At(17, "LanternWard");
                case 16: return At(18, "Cleanse");
                case 17: return At(19, "ScoutFalcon");
                case 18: return At(20, "Stasis");
                case 19: return At(21, "Bolas");
                case 20: return At(22, "WallBuster");
                case 21: return At(23, "BlindRage");
                case 22: return At(24, "StillMind");
                default: return null;
            }
        }

        internal static Sprite Wall() => At(5, "IceWall");

        // The Wish portrait and the small spell mark share a drawing. Import both sizes directly
        // so an observed wall needs no GPU copy, synchronous readback or readable atlas on Web.
        internal static Sprite WallPortrait()
        {
            if (!Bootstrap.UseSculpture) return null;
            if (_portraitTried) return _wallPortrait;
            _portraitTried = true;
            var paint = Resources.Load<Texture2D>("SpellArt/FrostWall");
            if (paint == null || paint.width != 64 || paint.height != 64) return null;
            _wallPortrait = Sprite.Create(paint, new Rect(0, 0, 64, 64), new Vector2(.5f, .5f), 64, 0, SpriteMeshType.FullRect);
            _wallPortrait.name = "Frost Wall";
            _wallPortrait.hideFlags = HideFlags.HideAndDontSave;
            return _wallPortrait;
        }

        internal static bool Contains(Sprite item) =>
            item != null && (item == _wallPortrait || (_page != null && item.texture == _page));

        static Sprite At(int slot, string key)
        {
            if (!Bootstrap.UseSculpture) return null;
            if (Marks[slot] != null) return Marks[slot];
            if (!_tried)
            {
                _tried = true;
                _page = Resources.Load<Texture2D>("SpellArt/Marks");
                if (_page != null && (_page.width != Width || _page.height != Width)) _page = null;
            }
            if (_page == null) return null;
            int x = Margin + Step * (slot % 5);
            int y = Width - Margin - Size - Step * (slot / 5);
            var item = Sprite.Create(_page, new Rect(x, y, Size, Size), new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect);
            item.name = "Spell mark / " + key;
            item.hideFlags = HideFlags.HideAndDontSave;
            return Marks[slot] = item;
        }
    }
}
