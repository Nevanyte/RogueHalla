using System.Collections.Generic;
using Roguehalla.Net;
using Roguehalla.Net.Ui;
using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Shared ink marks for public actor and objective cues. Call on Unity's main thread.</summary>
    public static class MatchInkArt
    {
        // Page order runs left to right from the top row. Unity's sprite origin is at the bottom.
        sealed class Sheet
        {
            const int Cell = 128;
            readonly string _path;
            readonly int _cols;
            readonly Sprite[] _cuts;
            Texture2D _page;
            bool _failed;

            public Sheet(string path, int columns)
            {
                _path = path;
                _cols = columns;
                _cuts = new Sprite[columns * columns];
            }

            public Sprite Get(int index)
            {
                if (_failed || index < 0 || index >= _cuts.Length) return null;
                if (_cuts[index] != null) return _cuts[index];
                if (_page == null)
                {
                    _page = Resources.Load<Texture2D>(_path);
                    if (_page == null || _page.width != Cell * _cols || _page.height != Cell * _cols)
                    {
                        _failed = true;
                        return null;
                    }
                }
                var rect = new Rect((index % _cols) * Cell, (_cols - 1 - index / _cols) * Cell, Cell, Cell);
                var sprite = Sprite.Create(_page, rect, new Vector2(.5f, .5f), Cell, 0, SpriteMeshType.FullRect);
                sprite.name = "Match ink / " + _path + " " + index;
                sprite.hideFlags = HideFlags.HideAndDontSave;
                _cuts[index] = sprite;
                return sprite;
            }

            public void Release()
            {
                for (int i = 0; i < _cuts.Length; ++i)
                {
                    Drop(_cuts[i]);
                    _cuts[i] = null;
                }
                if (_page != null) Resources.UnloadAsset(_page);
                _page = null;
                _failed = false;
            }
        }

        static readonly Sheet Marks = new Sheet("MatchInk/marks", 2);
        static readonly Sheet Strokes = new Sheet("MatchInk/strokes", 4);
        static readonly Dictionary<Sprite, Sprite> Units = new Dictionary<Sprite, Sprite>();

        // Paper Hall uses pixels per unit suited to UI slices. The world cues
        // expect a unit square, so share centred unit-sized views of those pages.
        static Sprite Unit(Sprite source)
        {
            if (source == null) return null;
            if (Units.TryGetValue(source, out var unit) && unit != null) return unit;
            var rect = source.rect;
            unit = Sprite.Create(source.texture, rect, new Vector2(.5f, .5f), rect.width,
                0, SpriteMeshType.FullRect);
            unit.name = "Match ink / " + source.name;
            unit.hideFlags = HideFlags.HideAndDontSave;
            Units[source] = unit;
            return unit;
        }

        public static Sprite Elite => Marks.Get(0) ?? Crown;
        public static Sprite Crown => Unit(PaperHallArt.Get("G.indicator.crown", true));

        public static Sprite Weapon(WeaponId value)
        {
            // The first six cuts follow WeaponId, including the unarmed symbol.
            if ((int)value > (int)WeaponId.Fists) return null;
            return Strokes.Get((int)value) ?? Unit(PaperHallArt.Weapon(value));
        }

        public static Sprite WeaponColour(WeaponId value) => value switch
        {
            WeaponId.Sword => PaperHallArt.Get("G.icon.weapon.sword"),
            WeaponId.Bow => PaperHallArt.Get("G.icon.weapon.bow"),
            WeaponId.Wand => PaperHallArt.Get("G.icon.weapon.wand"),
            WeaponId.Shield => PaperHallArt.Get("G.icon.weapon.shield"),
            WeaponId.Axe => PaperHallArt.Get("G.icon.weapon.axe"),
            WeaponId.Fists => PaperHallArt.Get("G.icon.weapon.fists"),
            _ => null
        };
        public static Sprite Ability(AbilityId value)
        {
            if ((int)value > (int)AbilityId.LastStand) return null;
            return Strokes.Get(6 + (int)value) ?? Unit(PaperHallArt.Ability(value));
        }

        public static Sprite Wish(byte value)
            => Ability((AbilityId)value) ?? Strokes.Get(11) ?? Unit(PaperHallArt.Get("G.icon.wish.generic", true));

        public static Sprite Spark => Strokes.Get(12) ?? Elite;
        public static Sprite Halo => Strokes.Get(13) ?? WorldMark("dashring");
        public static Sprite Stroke => Strokes.Get(14) ?? WorldMark("bang");

        // Match-space quest markers and the short-lived death decal.
        public static Sprite WorldMark(string key) => key switch
        {
            "bang" => Unit(PaperHallArt.Get("G.indicator.bang", true)),
            "query" => Unit(PaperHallArt.Get("paper:control.help", true)),
            "diamond" => Unit(PaperHallArt.Get("G.indicator.diamond", true)),
            "dashring" => Unit(PaperHallArt.Get("G.indicator.dashring", true)),
            "crate" => Unit(PaperHallArt.Get("G.indicator.crate", true)),
            "xmark" => Strokes.Get(15) ?? Unit(PaperHallArt.Get("paper:map.cross", true)),
            _ => null
        };

        public static Sprite Status(StatusKind value)
        {
            switch (value)
            {
                case StatusKind.Casting: return Marks.Get(1) ?? Unit(PaperHallArt.Status(value));
                case StatusKind.LastStand: return Marks.Get(2) ?? Unit(PaperHallArt.Status(value));
                case StatusKind.Untargetable: return Marks.Get(3) ?? Unit(PaperHallArt.Status(value));
                default: return Unit(PaperHallArt.Status(value));
            }
        }

        public static Sprite Stat(StatKey value)
        {
            switch (value)
            {
                case StatKey.Ad: return Unit(PaperHallArt.Get("G.icon.stat.ad", true));
                case StatKey.Ap: return Unit(PaperHallArt.Get("G.icon.stat.ap", true));
                case StatKey.Damage: return Unit(PaperHallArt.Get("G.icon.stat.damage", true));
                case StatKey.Health: return Unit(PaperHallArt.Get("G.icon.stat.health", true));
                case StatKey.AttackSpeed: return Unit(PaperHallArt.Get("G.icon.stat.attackspeed", true));
                case StatKey.Armor: return Unit(PaperHallArt.Get("G.icon.stat.armor", true));
                case StatKey.Mr: return Unit(PaperHallArt.Get("G.icon.stat.mr", true));
                case StatKey.Speed: return Unit(PaperHallArt.Get("G.icon.stat.speed", true));
                case StatKey.Leech: return Unit(PaperHallArt.Get("G.icon.stat.leech", true));
                default: return null;
            }
        }

        static void Drop(Sprite sprite)
        {
            if (sprite == null) return;
            if (Application.isPlaying) Object.Destroy(sprite);
            else Object.DestroyImmediate(sprite);
        }

        // Run after the last world renderer has gone, before releasing the UI pages.
        public static void ReleaseAfterSceneTeardown()
        {
            Marks.Release();
            Strokes.Release();
            foreach (Sprite view in Units.Values) Drop(view);
            Units.Clear();
        }
    }
}
