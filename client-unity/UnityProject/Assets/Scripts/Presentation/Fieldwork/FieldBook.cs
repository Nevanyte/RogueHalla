using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Per-arena mesh library for the painted field objects, clip tracks and projectile bodies.</summary>
    internal sealed class FieldBook : IDisposable
    {
        internal sealed class Model
        {
            public Mesh Mesh;
            public Vector3 Pivot;
            public float[] Open;

            public float Angle(float seconds)
            {
                if (Open == null || Open.Length == 0) return 0;
                float t = Mathf.Clamp(seconds * 30f, 0, Open.Length - 1);
                int frame = (int)t;
                return Mathf.Lerp(Open[frame], Open[Mathf.Min(frame + 1, Open.Length - 1)], t - frame);
            }
        }

        readonly Dictionary<string, Model> _models = new Dictionary<string, Model>(StringComparer.Ordinal);
        public readonly Material Ink;
        public int Count => _models.Count;

        public FieldBook()
        {
            var shader = Resources.Load<Shader>("Fieldwork/Enamel");
            if (!shader || !shader.isSupported) throw new InvalidOperationException("Missing field shader");
            var source = Resources.Load<TextAsset>("Fieldwork/Fieldbook");
            if (!source) throw new InvalidOperationException("Missing field library");
            var bytes = source.bytes;
            Resources.UnloadAsset(source);
            try
            {
                Read(bytes);
                Ink = new Material(shader) { name = "Enamel and ink" };
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        public Model Get(string key)
        {
            if (!_models.TryGetValue(key, out var model)) throw new InvalidOperationException("Field form " + key);
            return model;
        }

        internal void Add(string key, Mesh mesh) => _models.Add(key, new Model { Mesh = mesh });

        // Quest models share the arena lifetime, but most never come into
        // sight during a match. Upload just the requested model on first use.
        internal bool ReadQuest(string id, string key, string token = null)
        {
            if (!_models.ContainsKey(key))
            {
                var source = Resources.Load<TextAsset>("QuestArt/" + id);
                if (!source) return false;
                try { Read(source.bytes); }
                finally { Resources.UnloadAsset(source); }
            }
            return _models.ContainsKey(key) && (token == null || _models.ContainsKey(token));
        }

        // RHF2 little endian, variable-length named records. Decode once and release
        // all CPU streams except the short lid curves after the graphics upload.
        void Read(byte[] data)
        {
            int offset = 0;
            void Check(int count)
            {
                if (count < 0 || data.Length - offset < count) throw new InvalidOperationException("Short field library");
            }
            int Int() { Check(4); offset += 4; return BitConverter.ToInt32(data, offset - 4); }
            int Word() { Check(2); offset += 2; return data[offset - 2] | data[offset - 1] << 8; }
            float Float() { Check(4); offset += 4; return BitConverter.ToSingle(data, offset - 4); }
            Vector3 Vec() => new Vector3(Float(), Float(), Float());
            if (Int() != 0x32464852) throw new InvalidOperationException("Field library header");
            int count = Int();
            if (count <= 0 || count > 1024) throw new InvalidOperationException("Invalid field library count");
            for (int k = 0; k < count; k++)
            {
                Check(1);
                int n = data[offset++];
                Check(n);
                string key = Encoding.ASCII.GetString(data, offset, n);
                offset += n;
                int vertices = Word(), indices = Int();
                if (vertices < 3 || indices < 3 || indices > 600000 || indices % 3 != 0)
                    throw new InvalidOperationException("Invalid field mesh " + key);
                var low = Vec();
                var step = Vec() / 65535f;
                var record = new Model { Pivot = Vec() };
                _models.Add(key, record);
                int frames = Word();
                if (frames > 0)
                {
                    record.Open = new float[frames];
                    for (int j = 0; j < frames; j++) record.Open[j] = Float();
                }
                Check(1);
                bool rim = data[offset++] != 0;
                int total = vertices * (rim ? 2 : 1);
                if (total > 65535) throw new InvalidOperationException("Field mesh too large " + key);
                Check((rim ? 16 : 13) * vertices + 2 * indices);
                // Each ink shell is part of the original mesh. The shader uses
                // smoothed normals only for its contour and keeps the facets.
                var points = new Vector3[total];
                var normals = new Vector3[total];
                var colors = new Color32[total];
                var triangles = new ushort[indices * (rim ? 2 : 1)];
                if (rim)
                    for (int j = vertices; j < total; j++)
                    {
                        normals[j] = new Vector3(unchecked((sbyte)data[offset++]) / 127f,
                            unchecked((sbyte)data[offset++]) / 127f, unchecked((sbyte)data[offset++]) / 127f);
                        colors[j] = new Color32(0, 0, 0, 255);
                    }
                for (int i = 0; i < vertices; i++)
                {
                    points[i] = new Vector3(low.x + Word() * step.x, low.y + Word() * step.y, low.z + Word() * step.z);
                    normals[i] = new Vector3(unchecked((sbyte)data[offset++]) / 127f,
                        unchecked((sbyte)data[offset++]) / 127f, unchecked((sbyte)data[offset++]) / 127f);
                    if (rim) points[i + vertices] = points[i];
                    colors[i] = new Color32(data[offset++], data[offset++], data[offset++], data[offset++]);
                }
                for (int i = 0; i < indices; i++)
                {
                    int at = Word();
                    if (at >= vertices) throw new InvalidOperationException("Field triangle " + key);
                    triangles[i] = (ushort)at;
                    if (rim) triangles[i + indices] = (ushort)(at + vertices);
                }
                var mesh = record.Mesh = new Mesh { name = key, vertices = points, normals = normals };
                mesh.SetTriangles(triangles, 0);
                if (key == "RebirthEgg") HatchInk.Fit(mesh, colors, vertices);
                SrgbMeshColors.Upload(mesh, colors, new Color[total], total);
                mesh.UploadMeshData(true);
            }
            if (offset != data.Length) throw new InvalidOperationException("Trailing field data");
        }

        public void Dispose()
        {
            foreach (var model in _models.Values) SculptureCache.Free(model.Mesh);
            _models.Clear();
            SculptureCache.Free(Ink);
        }
    }
}
