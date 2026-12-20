using System;
using System.Collections.Generic;
using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Small, texture-free copy of the timing and height facts used by overheads and cue clocks.</summary>
    public sealed class SculptureActorFacts : ScriptableObject
    {
        [Serializable]
        public sealed class Entry
        {
            public string Key;
            public float DefaultFps, Height, HeadTop, IdleFps, WalkFps, AttackFps, BlockFps, HitFps, DeathFps, CastFps, ShootFps;
            public int Idle, Walk, Attack, Block, Hit, Death, Cast, Shoot;

            // Null sprite slots retain the original frame counts for clip-duration calculations.
            // These appearances must never be passed to the sprite renderer.
            internal ShowcaseCatalog.Appearance Timing()
            {
                return new ShowcaseCatalog.Appearance
                {
                    Key = Key, FramesPerSecond = DefaultFps, WorldHeight = Height, IdleFPS = IdleFps, WalkFPS = WalkFps,
                    AttackFPS = AttackFps, BlockFPS = BlockFps, HitFPS = HitFps, DeathFPS = DeathFps,
                    CastFPS = CastFps, ShootFPS = ShootFps,
                    Idle = Slots(Idle), Walk = Slots(Walk), Attack = Slots(Attack), Block = Slots(Block),
                    Hit = Slots(Hit), Death = Slots(Death), Cast = Slots(Cast), Shoot = Slots(Shoot)
                };
            }

            static Sprite[] Slots(int count) => count > 0 ? new Sprite[count] : Array.Empty<Sprite>();
        }

        public Entry[] Entries;
        static SculptureActorFacts _asset;
        static bool _tried;
        readonly Dictionary<string, ShowcaseCatalog.Appearance> _looks = new Dictionary<string, ShowcaseCatalog.Appearance>(StringComparer.Ordinal);
        readonly Dictionary<ShowcaseCatalog.Appearance, float> _tops = new Dictionary<ShowcaseCatalog.Appearance, float>();

        public static SculptureActorFacts Load()
        {
            if (!_tried) { _tried = true; _asset = Resources.Load<SculptureActorFacts>("Showcase/SculptureActorFacts"); }
            return _asset;
        }

        public void ResetIndex()
        {
            _looks.Clear();
            _tops.Clear();
        }

        public bool Ready => Entries != null && Entries.Length > 0;

        public ShowcaseCatalog.Appearance Find(string key)
        {
            if (key == null || !Ready) return null;
            if (_looks.TryGetValue(key, out var found)) return found;
            foreach (var e in Entries)
            {
                if (e == null || e.Key != key) continue;
                found = e.Timing();
                _looks.Add(key, found);
                _tops.Add(found, e.HeadTop);
                return found;
            }
            return null;
        }

        public bool TryHeadTop(ShowcaseCatalog.Appearance look, out float top)
        {
            top = 0;
            return look != null && _tops.TryGetValue(look, out top);
        }
    }
}
