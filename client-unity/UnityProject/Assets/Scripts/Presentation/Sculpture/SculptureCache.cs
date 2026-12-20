using System;
using System.Collections.Generic;
using Roguehalla.Net;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Roguehalla.Client
{
    /// <summary>Per-arena model bank and reusable figures. Only public appearance keys select art.</summary>
    internal sealed class SculptureCache : IDisposable
    {
        static readonly string[] Heroes = { "Eldra", "Varr", "Moss", "Torven", "Solvi" };
        static readonly string[] Enemies = EnemyKeys();
        static string[] EnemyKeys()
        {
            var keys = new string[256];
            foreach (MobTypeId type in Enum.GetValues(typeof(MobTypeId))) keys[(byte)type] = type.ToString();
            return keys;
        }

        readonly Dictionary<string, ChampionRig> _heroes = new Dictionary<string, ChampionRig>();
        readonly Dictionary<string, FieldRig> _field = new Dictionary<string, FieldRig>();
        readonly Dictionary<string, Stack<SculptedActor>> _spare = new Dictionary<string, Stack<SculptedActor>>();
        readonly Material _mineral, _silk;
        readonly HashSet<string> _bad = new HashSet<string>();
        readonly Transform _shelf;
        internal readonly ProjectedShadowPage ShadowPage;
        bool _closed;
        Mesh _ice;

        internal MeshRenderer Rime(Transform parent)
        {
            if (!_ice) _ice = RimeFringe.Carve();
            var stand = new GameObject("Rime") { layer = parent.gameObject.layer };
            stand.transform.SetParent(parent, false);
            stand.AddComponent<MeshFilter>().sharedMesh = _ice;
            var skin = stand.AddComponent<MeshRenderer>();
            skin.sharedMaterial = _mineral;
            skin.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            skin.receiveShadows = false;
            return skin;
        }

        public static string Key(ActorKind kind, FactionId? role, MobTypeId? mob, WeaponId? weapon)
        {
            switch (kind)
            {
                case ActorKind.Player:
                    return role.HasValue && (byte)role.Value < Heroes.Length ? Heroes[(byte)role.Value] : null;
                case ActorKind.RegionalMob:
                    return mob.HasValue ? Enemies[(byte)mob.Value] : null;
                case ActorKind.TrainingDummy: return weapon == WeaponId.Shield ? "TrainingDummy_Shield" : "TrainingDummy";
                case ActorKind.Zombie: return "Zombie";
                case ActorKind.QuestGiver: return "QuestArchivist";
                default: return null;
            }
        }

        public SculptureCache(Transform parent)
        {
            ShadowPage = new ProjectedShadowPage(parent);
            _shelf = new GameObject("Resting figures").transform;
            _shelf.SetParent(parent, false); _shelf.gameObject.SetActive(false);
            var shader = Resources.Load<Shader>("Sculpture/Figure");
            if (!shader || !shader.isSupported) throw new InvalidOperationException("Figure shader unavailable");
            _silk = new Material(shader) { name = "Brush cloth" };
            _mineral = new Material(shader) { name = "Mineral pigment" };
            _mineral.SetFloat("_Mineral", 1);
        }

        static byte[] Read(string id)
        {
            var text = Resources.Load<TextAsset>("Sculpture/" + id);
            if (!text) throw new InvalidOperationException("Missing actor art " + id);
            var data = text.bytes;
            Resources.UnloadAsset(text);
            return data;
        }

        public FieldRig Detail(string name)
        {
            string path = "Details/" + name;
            if (!_field.TryGetValue(path, out var piece))
                _field[path] = piece = new FieldRig(Read(path));
            return piece;
        }

        // Static models share uploaded meshes. Keep each instance's transform under the actual socket.
        public MeshRenderer Ornament(Transform parent, string name)
        {
            var piece = Detail(name);
            var root = new GameObject(name) { layer = parent.gameObject.layer };
            root.transform.SetParent(parent, false);
            root.AddComponent<MeshFilter>().sharedMesh = piece.mesh;
            var r = root.AddComponent<MeshRenderer>();
            r.sharedMaterial = _mineral;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            return r;
        }

        public SculptedActor Take(Transform parent, string key, bool player)
        {
            if (_closed || string.IsNullOrEmpty(key) || _bad.Contains(key)) return null;
            if (_spare.TryGetValue(key, out var list) && list.Count > 0)
            {
                var next = list.Pop();
                next.Attach(parent);
                return next;
            }
            var root = new GameObject("Figure · " + key).transform;
            root.SetParent(_shelf, false);
            try
            {
                ChampionRig person = null;
                FieldRig enemy = null;
                if (player)
                {
                    if (!_heroes.TryGetValue(key, out person)) _heroes[key] = person = new ChampionRig(Read(key));
                }
                else if (!_field.TryGetValue(key, out enemy)) _field[key] = enemy = new FieldRig(Read(key));
                var figure = new SculptedActor(root, key, person, enemy, player ? _silk : _mineral, this);
                figure.Attach(parent);
                return figure;
            }
            catch (Exception ex)
            {
                Free(root.gameObject);
                _bad.Add(key);
                Debug.LogException(ex);
                return null;
            }
        }

        public void Rest(SculptedActor pose)
        {
            if (pose == null || !pose.Root) return;
            if (!_spare.TryGetValue(pose.Key, out var list)) _spare[pose.Key] = list = new Stack<SculptedActor>();
            pose.Detach(_shelf);
            if (list.Count < 3) list.Push(pose);
            else Free(pose.Root.gameObject);
        }

        public static void Free(Object thing)
        {
            if (!thing) return;
            if (Application.isPlaying) Object.Destroy(thing);
            else Object.DestroyImmediate(thing);
        }

        public void Dispose()
        {
            if (_closed) return;
            _closed = true;
            if (_shelf) Free(_shelf.gameObject);
            foreach (var b in _heroes.Values) b.Release();
            foreach (var b in _field.Values) Free(b.mesh);
            ShadowPage.Dispose();
            Free(_ice); Free(_mineral); Free(_silk);
            _heroes.Clear(); _field.Clear(); _spare.Clear();
        }
    }
}
