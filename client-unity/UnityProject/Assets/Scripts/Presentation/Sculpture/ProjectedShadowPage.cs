using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Roguehalla.Client
{
    /// <summary>One draw for the entire visible cast. Each 64 x 64 cell contains a union, never stacked opacity.</summary>
    internal sealed class ProjectedShadowPage
    {
        const int Columns = 4, Rows = 3, Capacity = Columns * Rows;
        const int Size = 64, Width = Size * Columns, Height = Size * Rows;
        readonly Transform _parent;
        readonly Vector3[] _xyz = new Vector3[4 * Capacity];
        readonly Vector2[] _uv = new Vector2[4 * Capacity];
        readonly Color[] _wash = new Color[4 * Capacity];
        readonly int[] _indices = new int[6 * Capacity];
        Dictionary<string, ProjectedShadowForms.Piece[]> _bank;
        ProjectedInkMask _brush;
        Material _ink;
        Mesh _mesh;
        Texture2D _paper;
        MeshRenderer _renderer;
        byte[] _bytes;
        bool _loaded;
        int _order;
        Matrix4x4 _local;

        internal Vector2[] Dots;
        internal int[] Corners;
        internal int Count;
        internal int Samples;

        internal ProjectedShadowPage(Transform parent) { _parent = parent; }

        internal ProjectedShadowForms.Piece[] Get(string key) =>
            _bank.TryGetValue(key, out var groups) ? groups : null;

        // Do not open the shape bank or allocate a texture on Low.
        internal bool Ready()
        {
            if (_loaded) return _renderer && _ink && _paper;
            _loaded = true;
            if (!SystemInfo.SupportsTextureFormat(TextureFormat.R8)) return false;
            var shader = Resources.Load<Shader>("Sculpture/ProjectedFigureShadow");
            if (!shader || !shader.isSupported) return false;
            var source = Resources.Load<TextAsset>("Sculpture/ShadowForms");
            if (!source) return false;
            try { _bank = ProjectedShadowForms.Read(source.bytes); }
            catch (System.IO.IOException) { return false; }
            catch (System.IO.InvalidDataException) { return false; }
            finally { Resources.UnloadAsset(source); }

            _brush = new ProjectedInkMask();
            Dots = new Vector2[ProjectedShadowForms.MaxPoints];
            Corners = new int[ProjectedShadowForms.MaxGroups];
            _bytes = new byte[Width * Height];
            _paper = new Texture2D(Width, Height, TextureFormat.R8, false, true)
            {
                name = "Pose ink", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            _ink = new Material(shader) { name = "Projected figure ink", hideFlags = HideFlags.HideAndDontSave };
            _ink.SetTexture("_InkPage", _paper);
            _mesh = new Mesh { name = "Posed shadows", hideFlags = HideFlags.HideAndDontSave };
            _mesh.MarkDynamic();
            for (int i = 0; i < Capacity; i++)
            {
                int at = 6 * i, v = 4 * i;
                _indices[at] = v; _indices[at+1] = v+1; _indices[at+2] = v+2;
                _indices[at+3] = v; _indices[at+4] = v+2; _indices[at+5] = v+3;
                float u = (i % Columns) / (float)Columns, t = (i / Columns) / (float)Rows;
                _uv[v] = new Vector2(u, t);
                _uv[v+1] = new Vector2(u + 1f / Columns, t);
                _uv[v+2] = new Vector2(u + 1f / Columns, t + 1f / Rows);
                _uv[v+3] = new Vector2(u, t + 1f / Rows);
            }
            var go = new GameObject("Projected sun ink");
            if (_parent) go.layer = _parent.gameObject.layer;
            go.transform.SetParent(_parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = _mesh;
            _renderer = go.AddComponent<MeshRenderer>();
            _renderer.sharedMaterial = _ink;
            _renderer.shadowCastingMode = ShadowCastingMode.Off;
            _renderer.receiveShadows = false;
            _renderer.lightProbeUsage = LightProbeUsage.Off;
            _renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            _renderer.enabled = false;
            return true;
        }

        internal void Begin()
        {
            Count = Samples = 0;
            _order = int.MaxValue;
        }

        internal void Paint(SpriteRenderer contact, Vector3 origin, Vector2 low, Vector2 high, int groups, Color tint)
        {
            if (Count >= Capacity || groups == 0) return;
            if (Count == 0)
            {
                System.Array.Clear(_bytes, 0, _bytes.Length);
                _local = _renderer.transform.worldToLocalMatrix;
                _renderer.sortingLayerID = contact.sortingLayerID;
            }
            _order = Mathf.Min(_order, contact.sortingOrder);
            Vector2 span = high - low;
            float scale = (Size - 6f) / Mathf.Max(1.68f, Mathf.Max(span.x, span.y));
            float side = Size / scale;
            Vector2 corner = (low + high - new Vector2(side, side)) * .5f;
            int cell = Count % Columns * Size + Count / Columns * Size * Width;
            int start = 0;
            for (int g = 0; g < groups; g++)
            {
                _brush.Mark(_bytes, cell, Width, Size, Dots, start, Corners[g], corner, scale);
                start += Corners[g];
            }
            Samples += start;
            int at = Count * 4;
            Vector3 point = origin + new Vector3(corner.x, corner.y * ArenaView.GroundSquash, 0);
            Vector3 right = Vector3.right * side, up = Vector3.up * (side * ArenaView.GroundSquash);
            _xyz[at] = _local.MultiplyPoint3x4(point);
            _xyz[at+1] = _local.MultiplyPoint3x4(point + right);
            _xyz[at+2] = _local.MultiplyPoint3x4(point + right + up);
            _xyz[at+3] = _local.MultiplyPoint3x4(point + up);
            _wash[at] = _wash[at+1] = _wash[at+2] = _wash[at+3] = tint;
            Count++;
        }

        internal void Commit()
        {
            if (!_renderer) return;
            _renderer.enabled = Count > 0;
            if (Count == 0) return;
            _paper.LoadRawTextureData(_bytes);
            _paper.Apply(false, false);
            int n = Count * 4;
            _mesh.Clear();
            _mesh.SetVertices(_xyz, 0, n);
            _mesh.SetUVs(0, _uv, 0, n);
            SrgbMeshColors.UploadLinear(_mesh, _wash, n);
            _mesh.SetIndices(_indices, 0, Count * 6, MeshTopology.Triangles, 0, true);
            _renderer.sortingOrder = _order;
        }

        internal void Dispose()
        {
            if (_renderer)
            {
                _renderer.enabled = false;
                SculptureCache.Free(_renderer.gameObject);
            }
            SculptureCache.Free(_mesh);
            SculptureCache.Free(_ink);
            SculptureCache.Free(_paper);
        }
    }
}
