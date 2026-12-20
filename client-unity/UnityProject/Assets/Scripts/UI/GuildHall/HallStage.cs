using System;
using Roguehalla.Net;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace Roguehalla.Client
{
    /// <summary>One depth-backed room under the existing controls. A manual camera sees
    /// only the hall. Its world objects are active only during the draw.</summary>
    [ExecuteAlways, DisallowMultipleComponent]
    internal sealed class HallStage : MonoBehaviour
    {
        const int StageLayer = 30;
        GameObject _root;
        Camera _lens;
        Mesh _stone, _training;
        Material _pigment;
        MeshRenderer _door;
        HallLanterns _fittings;
        internal bool Enamel => _fittings != null;
        RenderTexture _texture;
        Transform _seat;
        SculptureCache _cache;
        SculptedActor _hero;
        WardrobeLook _costume;

        internal void Wear(WardrobeLook look)
        {
            if (ReferenceEquals(_costume, look)) return;
            _costume = look;
            _ready = false;
        }
        int _faction = -1;
        float _heading = 1.57f, _sampleTime = -100, _movedAt = -100;
        bool _ready, _reduced;
        Vector2 _position;
        internal string Champion => _hero?.Key;
        internal bool Training => _door.enabled;
        internal int Draws { get; private set; }
        internal float Facing => _heading;
        internal Vector2 Feet => _position;

        public void Open(RawImage panel)
        {
            var shape = Resources.Load<TextAsset>("GuildHall/hall");
            var index = Resources.Load<TextAsset>("GuildHall/layout");
            var shader = Resources.Load<Shader>("GuildHall/Mineral");
            if (!shape || !index || !shader || !shader.isSupported)
                throw new InvalidOperationException("Missing Guild Hall art");
            try { HallStone.Open(shape.bytes, index.text, out _stone, out _training); }
            finally { Resources.UnloadAsset(shape); Resources.UnloadAsset(index); }
            _root = new GameObject("Guild Hall studio") { hideFlags = HideFlags.DontSave, layer = StageLayer };
            var origin = _root.transform;
            _root.SetActive(false);
            _pigment = new Material(shader) { name = "Stone and watercolour" };
            HallStone.Install(origin, _stone, _pigment);
            _door = HallStone.Install(origin, _training, _pigment);
            _fittings = HallLanterns.Open(origin);
            _seat = new GameObject("Champion").transform;
            _seat.SetParent(origin, false);
            _cache = new SculptureCache(origin);
            _texture = new RenderTexture(1120, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB)
            {
                name = "Guild Hall",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                useMipMap = false
            };
            var eye = new GameObject("Guild Hall lens");
            eye.transform.SetParent(origin, false);
            eye.transform.localPosition = new Vector3(0, 0, -15);
            _lens = eye.AddComponent<Camera>();
            _lens.enabled = false;
            _lens.clearFlags = CameraClearFlags.SolidColor;
            _lens.backgroundColor = new Color(.26f, .17f, .19f, 1);
            _lens.orthographic = true;
            _lens.orthographicSize = HubAtriumView.RoomH / (2 * HallStone.Tile);
            _lens.aspect = HubAtriumView.RoomW / HubAtriumView.RoomH;
            _lens.nearClipPlane = .5f;
            _lens.farClipPlane = 64;
            _lens.cullingMask = 1 << StageLayer;
            _lens.allowHDR = false;
            _lens.allowMSAA = false;
            _lens.useOcclusionCulling = false;
            _lens.targetTexture = _texture;
            panel.texture = _texture;
        }

        static void Own(Transform node)
        {
            node.gameObject.layer = StageLayer;
            for (int j = 0; j < node.childCount; j++) Own(node.GetChild(j));
        }

        void Select(int faction)
        {
            if (_hero != null) _cache.Rest(_hero);
            string key = SculptureCache.Key(ActorKind.Player, (FactionId)faction, null, null);
            _hero = _cache.Take(_seat, key, true) ?? throw new InvalidOperationException("Missing hall champion " + key);
            Own(_hero.Root);
            _hero.Root.localScale = Vector3.one * 1.17f;
            _faction = faction;
        }

        // Facing follows the actual floor displacement after the existing movement
        // and station constraints have settled. No animation writes to that state.
        public void Draw(Vector2 feet, int faction, bool training, float now, bool still, bool force)
        {
            if (!_root) return;
            bool changed = _faction != faction;
            Vector2 step = feet - _position;
            bool moved = _ready && step.sqrMagnitude > .0001f;
            if (moved)
            {
                _heading = Mathf.Atan2(step.y, step.x);
                _movedAt = now;
            }
            if (!force && _ready && !changed && _door.enabled == training && !moved && _reduced == still)
            {
                if (still || now - _sampleTime < (now - _movedAt < .24f ? .032f : .082f)) return;
            }
            if (changed) Select(faction);
            _position = feet;
            _seat.localPosition = HallStone.Point(feet);
            _pigment.SetVector("_Standing", _seat.localPosition);
            _door.enabled = training;
            _fittings?.Light(now, still, training, faction);
            _sampleTime = now;
            _reduced = still;
            _ready = true;
            _hero.Dress(_costume);
            _hero.Present(now, _heading, null, false, false, still, 4, 1, 1, Color.white, 0, -1);
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return;
            var previous = RenderTexture.active;
            try
            {
                if (!_texture.IsCreated() && !_texture.Create()) throw new InvalidOperationException("Hall render surface unavailable");
                _root.SetActive(true);
                _lens.Render();
                Draws++;
            }
            finally
            {
                _root.SetActive(false);
                RenderTexture.active = previous;
            }
        }

        void OnDisable()
        {
            if (_root) _root.SetActive(false);
            if (_texture && _texture.IsCreated()) _texture.Release();
            _ready = false;
        }

        void OnDestroy()
        {
            if (_lens) _lens.targetTexture = null;
            if (_texture) _texture.Release();
            _fittings?.Dispose();
            _cache?.Dispose();
            SculptureCache.Free(_root);
            SculptureCache.Free(_texture);
            SculptureCache.Free(_pigment);
            SculptureCache.Free(_stone);
            SculptureCache.Free(_training);
        }
    }
}
