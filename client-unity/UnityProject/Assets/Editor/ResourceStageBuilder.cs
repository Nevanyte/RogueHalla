using System;
using Roguehalla.Client;
using UnityEditor;
using UnityEngine;

namespace Roguehalla.Editor
{
    /// <summary>Import timing and audio data without a dependency on the original sprite graph.</summary>
    public static class ResourceStageBuilder
    {
        const string Source = "Assets/Resources/Showcase/Catalog.asset";
        const string Sound = "Assets/Resources/Showcase/SoundBank.asset";
        const string Facts = "Assets/Resources/Showcase/SculptureActorFacts.asset";

        [MenuItem("Roguehalla/Presentation/Build narrow resource banks")]
        public static void Build()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<ShowcaseCatalog>(Source);
            if (catalog == null || catalog.Actors == null || catalog.Actors.Length == 0)
                throw new InvalidOperationException("Missing source presentation catalog or actors.");

            var sound = GetOrCreate<ShowcaseSoundBank>(Sound);
            sound.CopyFrom(catalog);
            EditorUtility.SetDirty(sound);

            var facts = GetOrCreate<SculptureActorFacts>(Facts);
            facts.Entries = new SculptureActorFacts.Entry[catalog.Actors.Length];
            for (int i = 0; i < catalog.Actors.Length; i++)
            {
                var a = catalog.Actors[i];
                if (a == null) continue;
                float top = 0;
                foreach (var clip in new[] { a.Idle, a.Walk })
                    if (clip != null)
                        foreach (var sprite in clip)
                            if (sprite != null) top = Mathf.Max(top, sprite.bounds.max.y);
                facts.Entries[i] = new SculptureActorFacts.Entry
                {
                    Key = a.Key, DefaultFps = a.FramesPerSecond, Height = a.WorldHeight, HeadTop = .08f + top * a.WorldHeight,
                    IdleFps = a.IdleFPS, WalkFps = a.WalkFPS, AttackFps = a.AttackFPS,
                    BlockFps = a.BlockFPS, HitFps = a.HitFPS, DeathFps = a.DeathFPS,
                    CastFps = a.CastFPS, ShootFps = a.ShootFPS,
                    Idle = Length(a.Idle), Walk = Length(a.Walk), Attack = Length(a.Attack),
                    Block = Length(a.Block), Hit = Length(a.Hit), Death = Length(a.Death),
                    Cast = Length(a.Cast), Shoot = Length(a.Shoot)
                };
            }
            facts.ResetIndex();
            EditorUtility.SetDirty(facts);
            AssetDatabase.SaveAssetIfDirty(sound);
            AssetDatabase.SaveAssetIfDirty(facts);
            Debug.Log("Resource stage banks generated from " + Source + ". Run ResourceStageTests.");
        }

        static int Length(Sprite[] sprites) => sprites == null ? 0 : sprites.Length;

        static T GetOrCreate<T>(string path) where T : ScriptableObject
        {
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null) return existing;
            if (AssetDatabase.LoadMainAssetAtPath(path) != null)
                throw new InvalidOperationException("Asset type conflict: " + path);
            var created = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(created, path);
            return created;
        }
    }
}
