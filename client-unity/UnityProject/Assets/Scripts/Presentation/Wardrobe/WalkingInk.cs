using System;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace Roguehalla.Client
{
    /// <summary>Deform a brush mesh along a short history of actual drawn positions. Never extrapolate a route.</summary>
    [ExecuteAlways]
    internal sealed class WalkingInk : MonoBehaviour
    {
        const float Span = 2.8f, LengthScale = 1.57f, Squash = ArenaView.GroundSquash;
        const int Steps = 72;
        readonly Vector2[] _path = new Vector2[96];
        readonly Vector2[] _samples = new Vector2[Steps + 1], _axes = new Vector2[Steps + 1];
        int _count;
        string _id;
        int _period;
        float _duration, _idle, _phase, _flow;
        Vector3[] _poses, _target;
        Color32[] _paint;
        Color[] _tint;
        Material _colour;
        MeshRenderer _brush;
        Mesh _mesh;
        static readonly int Weight = Shader.PropertyToID("_Weight");
        static readonly int Floor = Shader.PropertyToID("_Floor");
        internal bool Visible => _brush && _brush.enabled;

        internal static WalkingInk Attach(Transform owner)
        {
            var child = new GameObject("Walking ink") { layer = owner.gameObject.layer };
            child.transform.SetParent(owner, false);
            return child.AddComponent<WalkingInk>();
        }

        internal void Stop()
        {
            if (_brush) _brush.enabled = false;
            _count = 0;
            _flow = _phase = _idle = 0;
        }

        internal void SetStyle(string id)
        {
            Stop();
            if (string.IsNullOrEmpty(id) || _id == id) return;
            _id = id;
            _target = null;
            var asset = Resources.Load<TextAsset>("Wardrobe/Trails/" + id);
            var shader = Resources.Load<Shader>("Wardrobe/Thread");
            if (!asset || !shader) return;
            byte[] bank = asset.bytes;
            using var input = new BinaryReader(new MemoryStream(bank, false));
            if (bank.Length < 20 || input.ReadUInt32() != 0x31544852u) return;
            int count = input.ReadInt32(), faces = input.ReadInt32();
            _period = input.ReadInt32();
            _duration = input.ReadSingle();
            if (count < 3 || count > 4096 || faces < 3 || faces > 65535 || faces % 3 != 0 ||
                _period != 24 || !(_duration > 0 && _duration <= 30) ||
                bank.Length != 20 + faces * 2 + count * (4 + _period * 6)) return;
            var indices = new int[faces];
            for (int i = 0; i < faces; i++)
                if ((indices[i] = input.ReadUInt16()) >= count) return;
            _tint = new Color[count];
            _paint = new Color32[count];
            for (int i = 0; i < count; i++)
                _paint[i] = new Color32(input.ReadByte(), input.ReadByte(), input.ReadByte(), input.ReadByte());
            _poses = new Vector3[count * _period];
            for (int i = 0; i < _poses.Length; i++)
                _poses[i] = new Vector3(input.ReadInt16(), input.ReadInt16(), input.ReadInt16()) / 8192f;
            _target = new Vector3[count];
            if (!_mesh)
            {
                _mesh = new Mesh { name = "Turned ink" };
                _mesh.MarkDynamic();
                gameObject.AddComponent<MeshFilter>().sharedMesh = _mesh;
                _colour = new Material(shader);
                _brush = gameObject.AddComponent<MeshRenderer>();
                _brush.enabled = false;
                _brush.sharedMaterial = _colour;
                _brush.shadowCastingMode = ShadowCastingMode.Off;
                _brush.receiveShadows = false;
                _brush.lightProbeUsage = LightProbeUsage.Off;
                _brush.reflectionProbeUsage = ReflectionProbeUsage.Off;
                _brush.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            }
            _mesh.Clear();
            _mesh.vertices = _target;
            _mesh.triangles = indices;
        }

        internal void Fade(float opacity)
        {
            if (opacity <= .001f) Stop();
            if (_colour) _colour.SetFloat(Weight, .86f * _flow * Mathf.Clamp01(opacity));
        }

        // Keep one tip, then samples separated by about 3 cm. Fill the final gap by clamping at the tail.
        float Sample(Vector2 tip)
        {
            if (_count < 2 || (_path[1] - tip).sqrMagnitude > .001f)
            {
                _count = Mathf.Min(_count + 1, _path.Length);
                for (int i = _count - 1; i > 0; i--) _path[i] = _path[i - 1];
            }
            _path[0] = tip;
            float distance = 0;
            int j = 0;
            Vector2 axis = Vector2.zero;
            for (int i = 1; i < _count && j <= Steps; i++)
            {
                Vector2 along = _path[i] - _path[i - 1];
                float segment = along.magnitude;
                if (segment < .00001f) continue;
                along /= segment;
                axis = new Vector2(along.y, -along.x);
                while (j <= Steps && j * (Span / Steps) <= distance + segment)
                {
                    _samples[j] = _path[i - 1] - tip + along * (j * (Span / Steps) - distance);
                    _axes[j++] = axis;
                }
                distance += segment;
            }
            while (j <= Steps)
            {
                _samples[j] = _path[_count - 1] - tip;
                _axes[j++] = axis;
            }
            return distance;
        }

        internal void Follow(Vector3 world, float dt, bool cut, bool still, int order, float opacity)
        {
            if (_target == null) return;
            if (still || opacity <= .001f) { Stop(); return; }
            Vector2 tip = new Vector2(world.x, world.y / Squash);
            float delta = _count == 0 ? 0 : (tip - _path[0]).magnitude;
            if (cut || delta > Mathf.Min(1.1f, .24f + dt * 10))
            {
                Stop();
                Sample(tip);
                return;
            }
            if (dt <= .0001f) { Fade(opacity); return; }
            _idle = delta < .001f ? _idle + dt : 0;
            if (_idle >= .22f) { Stop(); Sample(tip); return; }
            float length = Sample(tip);
            _flow = Mathf.SmoothStep(0, 1, length / .4f) * (1 - Mathf.SmoothStep(0, 1, _idle / .22f));
            if (_flow < .001f) { _brush.enabled = false; return; }
            _phase = Mathf.Repeat(_phase + dt / _duration, 1);
            int n = _target.Length;
            float tick = _phase * _period;
            int a = (int)tick, b = (a + 1) % _period;
            float ratio = tick - a;
            Vector3 scale = transform.lossyScale;
            for (int i = 0; i < n; i++)
            {
                Vector3 fleck = Vector3.LerpUnclamped(_poses[a * n + i], _poses[b * n + i], ratio);
                // A downward walk puts the painted tail behind the pitched shoulders.
                // Fit its length to the last 2.5 metres, never drawing beyond the observed path.
                float back = fleck.z * LengthScale;
                float unit = Mathf.Clamp(back * (Steps / Span), 0, Steps);
                int j = Mathf.Min((int)unit, Steps - 1);
                Vector2 line = Vector2.LerpUnclamped(_samples[j], _samples[j + 1], unit - j);
                Vector2 side = Vector2.LerpUnclamped(_axes[j], _axes[j + 1], unit - j);
                Vector2 xy = line + side * fleck.x;
                _target[i] = new Vector3(xy.x / scale.x, (xy.y * Squash + fleck.y * .6258f) / scale.y, -fleck.y);
                Color32 c = _paint[i];
                c.a = (byte)Mathf.RoundToInt(c.a * Mathf.Clamp01((length - back) / .22f));
                _tint[i] = c;
            }
            _mesh.SetVertices(_target);
            SrgbMeshColors.UploadLinear(_mesh, _tint);
            _mesh.RecalculateBounds();
            _brush.sortingOrder = order - 2;
            _colour.SetFloat(Floor, world.y);
            Fade(opacity);
            _brush.enabled = true;
        }

        void OnDestroy()
        {
            SculptureCache.Free(_mesh);
            SculptureCache.Free(_colour);
        }
    }
}
