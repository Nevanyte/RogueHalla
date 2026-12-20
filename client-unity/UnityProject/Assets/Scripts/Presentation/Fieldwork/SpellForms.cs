using System;
using System.IO;
using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>One rigid mesh per compact spell. A shared read-only half texture holds the local poses.</summary>
    internal sealed class SpellForms : IDisposable
    {
        internal enum Shape { Turret, LanternWard, ScoutFalcon, Hook, Bolas, ForgetMeNotSeed, Tornado, RebirthEgg,
            QuestCageRail_0, QuestCageRail_1, QuestCageRail_2 }
        internal enum Motion { Reveal, Flight, Hold, Finish }

        internal readonly struct Take
        {
            public readonly int Start, Count;
            public readonly float Seconds;

            public Take(BinaryReader reader, int height)
            {
                Start = reader.ReadUInt16();
                Count = reader.ReadUInt16();
                Seconds = reader.ReadSingle();
                if (Count < 1 || Start + Count > height || !(Seconds >= 0 && Seconds <= 5))
                    throw new InvalidDataException("Pose outside the spell sheet");
            }

            public float Row(float age, bool loop)
            {
                float phase = Seconds > .0001f ? age / Seconds : 0;
                return Start + (Count - 1) * (loop ? Mathf.Repeat(phase, 1) : Mathf.Clamp01(phase));
            }
        }

        internal sealed class ShapeInk
        {
            public Mesh Surface;
            public int Rest;
            public readonly Take[] Tracks = new Take[4];
        }

        readonly ShapeInk[] _shapes = new ShapeInk[11];
        Texture2D _palette;
        public Material Paint { get; private set; }
        public int Rows { get; private set; }
        public ShapeInk this[Shape id] => _shapes[(int)id];

        public static SpellForms Open()
        {
            var shader = Resources.Load<Shader>("SpellArt/Glaze");
            if (shader == null || !shader.isSupported || !SystemInfo.SupportsTextureFormat(TextureFormat.RGBAHalf)) return null;
            var source = Resources.Load<TextAsset>("SpellArt/Forms");
            if (source == null) return null;
            var book = new SpellForms();
            try
            {
                using (var data = new BinaryReader(new MemoryStream(source.bytes, false))) book.Read(data, shader);
                return book;
            }
            catch (Exception e)
            {
                book.Dispose();
                Debug.LogWarning("Could not open the compact spell forms. " + e.Message);
                return null;
            }
            finally { Resources.UnloadAsset(source); }
        }

        void Read(BinaryReader r, Shader shader)
        {
            if (r.ReadUInt32() != 0x31414852 || r.ReadByte() != _shapes.Length) throw new InvalidDataException("Expected RHA1");
            int width = r.ReadByte();
            Rows = r.ReadUInt16();
            if (width != 48 || Rows < 1 || Rows > 2048) throw new InvalidDataException("Unexpected transform page extent");
            for (int i = 0; i < _shapes.Length; i++)
            {
                var id = (Shape)i;
                string title = id.ToString();
                string key = System.Text.Encoding.ASCII.GetString(r.ReadBytes(r.ReadByte()));
                if (title.Replace("QuestCage", "WardensCage") != key) throw new InvalidDataException("Wrong spell slot " + key);
                int vertices = r.ReadUInt16(), indices = r.ReadUInt16();
                if (vertices < 3 || vertices > 4096 || indices < 3 || indices % 3 != 0 || indices > 3000)
                    throw new InvalidDataException("Invalid spell geometry");
                var form = _shapes[i] = new ShapeInk { Rest = r.ReadUInt16() };
                if (form.Rest >= Rows) throw new InvalidDataException("Invalid neutral pose");
                for (int track = 0; track < form.Tracks.Length; track++) form.Tracks[track] = new Take(r, Rows);
                form.Surface = Build(r, title, vertices, indices, width);
            }

            int size = width * Rows * 8;
            if (r.BaseStream.Length - r.BaseStream.Position != size) throw new InvalidDataException("Incomplete pose page");
            _palette = new Texture2D(width, Rows, TextureFormat.RGBAHalf, false, true)
            {
                name = "Spell poses", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            _palette.LoadRawTextureData(r.ReadBytes(size));
            _palette.Apply(false, true);
            Paint = new Material(shader) { name = "Storm Ink spells", hideFlags = HideFlags.HideAndDontSave };
            Paint.SetTexture("_Poses", _palette);
        }

        static Mesh Build(BinaryReader r, string title, int vertices, int indices, int width)
        {
            var points = new Vector3[vertices];
            var normals = new Vector3[vertices];
            var colours = new Color32[vertices];
            var axes = new Vector2[vertices];
            var bone = new Vector2[vertices];
            var elements = new int[indices];
            for (int i = 0; i < vertices; i++)
            {
                points[i] = new Vector3(r.ReadInt16(), r.ReadInt16(), r.ReadInt16()) * (1f / 8192);
                normals[i] = new Vector3(r.ReadSByte(), r.ReadSByte(), r.ReadSByte()) * (1f / 127);
                colours[i] = new Color32(r.ReadByte(), r.ReadByte(), r.ReadByte(), r.ReadByte());
                int column = r.ReadByte() * 3, plate = r.ReadByte();
                if (column + 2 >= width || plate > 5) throw new InvalidDataException("Invalid hinge");
                bone[i] = new Vector2((column + .5f) / width, 1f / width);
                if (plate != 0)
                {
                    float angle = (plate - 1) * (.4f * Mathf.PI);
                    axes[i] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                }
            }
            for (int i = 0; i < indices; i++)
            {
                elements[i] = r.ReadUInt16();
                if (elements[i] >= vertices) throw new InvalidDataException("Invalid spell index");
            }
            var surface = new Mesh { name = title, vertices = points, normals = normals, uv = axes, uv2 = bone };
            try
            {
                SrgbMeshColors.Upload(surface, colours, new Color[vertices], vertices);
                surface.triangles = elements;
                // Include the full range of the wing tips, the shell hinges and the counter-rotating wind.
                surface.bounds = new Bounds(new Vector3(0, .65f, 0), new Vector3(2.6f, 2.6f, 2.6f));
                surface.UploadMeshData(true);
                return surface;
            }
            catch { SculptureCache.Free(surface); throw; }
        }

        public void Dispose()
        {
            foreach (var form in _shapes) if (form != null && form.Surface != null) SculptureCache.Free(form.Surface);
            if (Paint != null) SculptureCache.Free(Paint);
            if (_palette != null) SculptureCache.Free(_palette);
        }
    }
}
