using System;
using System.Collections.Generic;
using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using UnityEngine;
using UnityEngine.Rendering;

namespace Roguehalla.Client
{
    /// <summary>Reuses a small set of renderers for exactly the delivered field items. A slot owns no game identity.</summary>
    internal sealed partial class FieldObjects : IDisposable
    {
        static readonly int Paint = Shader.PropertyToID("_Paint");
        static readonly int Placement = Shader.PropertyToID("_Placement");
        static readonly int PoseId = Shader.PropertyToID("_SpellPose");
        static readonly int Hatch = Shader.PropertyToID("_Hatch");
        static readonly Quaternion Pitch = Quaternion.Euler(
            -Mathf.Asin(ArenaView.GroundSquash) * Mathf.Rad2Deg, 0, 0);
        static Quaternion Aim(float yaw) => Pitch * Quaternion.Euler(0, yaw, 0);

        const int Glacial = -1, Solid = 0, Air = 1, Ground = 2, Shadow = 3;
        readonly FieldBook _book;
        readonly GameObject _root;
        readonly List<Form> _pool = new List<Form>();
        readonly MaterialPropertyBlock _values = new MaterialPropertyBlock();
        int _used, _shown;
        float _clock;
        double _serverMs;
        bool _calm, _cull;
        Vector2 _centre, _margin;
        MapBlob _map;
        Func<float, float, bool> _visible;

        sealed class Form
        {
            internal readonly Transform Pivot;
            internal readonly MeshFilter Filter;
            internal readonly MeshRenderer Skin;
            internal Mesh Surface;
            internal Vector4 Placement, Color, Pose;
            internal Material Material;
            internal Vector2 Opening;
            internal int Order = int.MinValue;

            public Form(Transform parent, Material ink)
            {
                var go = new GameObject("Field sculpture");
                Pivot = go.transform;
                Pivot.SetParent(parent, false);
                Filter = go.AddComponent<MeshFilter>();
                Skin = go.AddComponent<MeshRenderer>();
                Skin.shadowCastingMode = ShadowCastingMode.Off;
                Skin.receiveShadows = false;
                Skin.lightProbeUsage = LightProbeUsage.Off;
                Skin.reflectionProbeUsage = ReflectionProbeUsage.Off;
                Skin.sharedMaterial = Material = ink;
            }
        }

        public FieldObjects(Transform parent)
        {
            _book = new FieldBook();
            _root = new GameObject("Painted field objects");
            _root.transform.SetParent(parent, false);
        }

        public void Map(MapBlob room)
        {
            if (!ReferenceEquals(_map, room))
            {
                _hinges.Clear();
                NextMarks(true);
            }
            _map = room;
        }

        public void Begin(bool reduced, float clock, double serverMs, bool cull, Vector2 centre, Vector2 half,
            Func<float, float, bool> visible)
        {
            NextMarks(clock < _clock || serverMs < _serverMs);
            _used = 0;
            _clock = clock;
            _serverMs = serverMs;
            _calm = reduced;
            _cull = cull;
            _centre = centre;
            _margin = half + new Vector2(3f, 3f);
            _visible = visible;
            _shopCount = 0;
            _frame++;
        }

        bool Outside(Vector3 p) => _cull &&
            (Mathf.Abs(p.x - _centre.x) > _margin.x || Mathf.Abs(p.y - _centre.y) > _margin.y);

        static int Order(float y) => 2000 + Mathf.RoundToInt(y * .5f);

        void Place(string key, Vector3 at, Quaternion orientation, float scale, int order,
            float light = 1, float glow = 0, float cover = 1, float grey = 0,
            int layer = Solid, float crack = 0, float stretch = 1, float pivotY = 0, Vector2 hatch = default,
            Mesh surface = null, Material material = null, Vector4 pose = default)
        {
            if (cover <= 0 || scale <= 0) return;
            if (_used == _pool.Count) _pool.Add(new Form(_root.transform, _book.Ink));
            var slot = _pool[_used++];
            var mesh = surface != null ? surface : _book.Get(key).Mesh;
            var glaze = material != null ? material : _book.Ink;
            if (slot.Material != glaze) slot.Skin.sharedMaterial = slot.Material = glaze;
            if (slot.Surface != mesh) slot.Filter.sharedMesh = slot.Surface = mesh;
            slot.Pivot.SetPositionAndRotation(at, orientation);
            slot.Pivot.localScale = new Vector3(scale, scale, scale * stretch);
            var colour = new Vector4(light, glow, cover, layer == Shadow ? 1 : 0);
            // Keep the assembly on one depth plane as individual hinges move.
            var placement = new Vector4(at.y - pivotY, layer, grey, crack);
            if (slot.Color != colour || slot.Placement != placement || slot.Opening != hatch || slot.Pose != pose)
            {
                slot.Color = colour;
                slot.Placement = placement;
                slot.Opening = hatch;
                slot.Pose = pose;
                _values.SetVector(PoseId, pose);
                _values.SetVector(Hatch, new Vector4(hatch.x, hatch.y, 0, 0));
                _values.SetVector(Paint, colour);
                _values.SetVector(Placement, placement);
                slot.Skin.SetPropertyBlock(_values);
            }
            if (slot.Order != order) slot.Skin.sortingOrder = slot.Order = order;
            if (_used > _shown) slot.Skin.enabled = true;
        }

        void Shade(Vector3 at, float scale, int order, float strength = .75f, float depth = 1) =>
            Place("Shadow", at, Pitch, scale, order - 7, cover: strength, layer: Shadow, stretch: depth);

        void Focus(Vector3 at, int order, float size = 1f, float cover = 1) =>
            Place("Focus", at, Pitch, size, order - 2, glow: .47f, cover: cover, layer: Ground);

        public void End()
        {
            for (int i = _used; i < _shown; i++) _pool[i].Skin.enabled = false;
            _shown = _used;
            CleanHinges();
            RetireTraders();
        }

        public void Dispose()
        {
            _traders?.Dispose();
            SculptureCache.Free(_root);
            _spellForms?.Dispose();
            _book.Dispose();
            _pool.Clear();
            _hinges.Clear();
            NextMarks(true);
            _shops.Clear();
            _visible = null;
            _map = null;
        }
    }
}
