using UnityEngine;
using UnityEngine.Audio;

namespace Roguehalla.Client
{
    /// <summary>Audio references only. Loading this asset must not pull in the visual catalog.</summary>
    public sealed class ShowcaseSoundBank : ScriptableObject
    {
        public AudioClip Music, Ambience;
        public AudioClip[] Hits, Swings, Ui;
        public ShowcaseAudioLibrary AudioLibrary;
        public AudioMixerGroup MusicGroup, AmbienceGroup, SfxGroup;

        static ShowcaseSoundBank _bank;
        static bool _tried;

        public static ShowcaseSoundBank Load()
        {
            if (_tried) return _bank;
            _tried = true;
            _bank = Resources.Load<ShowcaseSoundBank>("Showcase/SoundBank");
            // An unbuilt or older content package must retain the original audio.
            if (_bank == null)
            {
                var old = LegacyVisualCatalog.Load();
                if (old != null)
                {
                    _bank = CreateInstance<ShowcaseSoundBank>();
                    _bank.hideFlags = HideFlags.HideAndDontSave;
                    _bank.CopyFrom(old);
                    Debug.LogWarning("Showcase/SoundBank missing; using legacy audio references.");
                }
            }
            return _bank;
        }

        public void CopyFrom(ShowcaseCatalog source)
        {
            Music = source.Music; Ambience = source.Ambience;
            Hits = source.Hits; Swings = source.Swings; Ui = source.Ui;
            AudioLibrary = source.AudioLibrary;
            MusicGroup = source.MusicGroup; AmbienceGroup = source.AmbienceGroup; SfxGroup = source.SfxGroup;
        }
    }

    /// <summary>Compatibility boundary for the original sprite catalog.</summary>
    public static class LegacyVisualCatalog
    {
        static ShowcaseCatalog _catalog;
        static bool _tried;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        public static int LoadAttempts { get; private set; }
#endif
        public static ShowcaseCatalog Load()
        {
            if (!_tried)
            {
                _tried = true;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                LoadAttempts++;
                if (LatencyTrace.Enabled) Debug.Log("LegacyVisualCatalog: loading sprite catalog");
#endif
                _catalog = Resources.Load<ShowcaseCatalog>("Showcase/Catalog");
            }
            return _catalog;
        }
    }
}
