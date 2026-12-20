using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;

namespace Roguehalla.Client
{
    /// <summary>Shared character geometry, sockets and original brush-painted joint tracks.</summary>
    internal sealed class ChampionRig
    {
        [Serializable] sealed class Index
        {
            public string[] names = null;
            public int[] parents = null;
            public Vector3[] shifts = null;
            public BrushFighter.Exposure[] moves = null;
            public int[] upper = null;
            public BrushFighter.Fitting[] props = null;
            public int role = 0, sections = 0;
        }

        internal ClothClearance[] Drapes { get; private set; } = Array.Empty<ClothClearance>();
        readonly Index index;
        readonly float[] samples;
        readonly Section[] parts;
        struct Section
        {
            public string key;
            public int socket;
            public Mesh mesh;
            public Vector3 scale;
        }

        public ChampionRig(byte[] bytes)
        {
            using var stream = new MemoryStream(bytes, false);
            using var input = new BinaryReader(stream);
            if (input.ReadUInt32() != 0x31304843) throw new InvalidDataException("Champion header");
            index = JsonUtility.FromJson<Index>(Encoding.UTF8.GetString(input.ReadBytes(input.ReadInt32())));
            if (index.names.Length != index.parents.Length || index.shifts.Length != index.names.Length ||
                index.sections < 10 || index.sections > 12 || index.moves.Length < 70)
                throw new InvalidDataException("Missing champion sections");
            parts = new Section[index.sections];
            var model = WardrobeCatalog.For(index.role);
            var pattern = model?.sections?.Length == parts.Length
                ? Resources.Load<TextAsset>("Wardrobe/Masks/" + model.name) : null;
            var mask = pattern ? pattern.bytes : null;
            for (int i = 0; i < parts.Length; i++)
                parts[i] = SectionFrom(input, index.names.Length, mask, mask != null ? model.sections[i] : null, i);
            int offset = (int)stream.Position;
            int remaining = bytes.Length - offset;
            foreach (var a in index.moves)
                if (a.start < 0 || a.start + (a.n + 1) * 28L * index.names.Length > remaining ||
                    a.n < 1 || a.mark < 0 || a.mark > a.n)
                    throw new InvalidDataException("Invalid key range " + a.name);
            samples = new float[remaining / 4];
            Buffer.BlockCopy(bytes, offset, samples, 0, remaining);
        }

        static Vector3 Triple(BinaryReader r) => new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());

        Section SectionFrom(BinaryReader r, int joints, byte[] mask, WardrobeCatalog.Part part, int section)
        {
            var info = new Section { key = r.ReadString(), socket = r.ReadInt32(), scale = Triple(r) };
            int n = r.ReadInt32(), count = r.ReadInt32();
            if (n < 3 || n > 65535 || count < 3 || count % 3 != 0 || count > 1200000 || info.socket >= joints)
                throw new InvalidDataException("Champion geometry");
            var positions = new Vector3[n];
            var normal = new Vector3[n];
            var pigment = new Color32[n];
            var tags = new List<Vector4>(n);
            var triangles = new int[count];
            for (int k = 0; k < n; k++) positions[k] = Triple(r);
            for (int k = 0; k < n; k++)
                normal[k] = new Vector3(r.ReadSByte(), r.ReadSByte(), r.ReadSByte()).normalized;
            for (int k = 0; k < n; k++)
                pigment[k] = new Color32(r.ReadByte(), r.ReadByte(), r.ReadByte(), 255);
            for (int k = 0; k < n; k++)
                tags.Add(new Vector4(r.ReadByte(), r.ReadByte(), r.ReadByte(), r.ReadByte()) / 255f);
            for (int k = 0; k < count; k++) triangles[k] = r.ReadUInt16();
            var mesh = new Mesh { name = info.key, vertices = positions, normals = normal, triangles = triangles };
            SrgbMeshColors.Upload(mesh, pigment, new Color[n]);
            mesh.SetUVs(0, tags);
            // The sculpted body and individual fittings carry one byte of independent dye flags per vertex.
            if (part != null && part.section == section && part.vertices == n && part.socket == info.socket &&
                part.key == info.key && part.offset >= 0 && part.offset <= mask.Length - n)
            {
                var regions = new Vector2[n];
                float body = part.key == "Body" ? 1 : 0;
                for (int k = 0; k < n; k++) regions[k] = new Vector2(mask[part.offset + k], body);
                mesh.SetUVs(1, regions);
            }
            if (info.socket == -1)
            {
                var weights = new BoneWeight[n];
                for (int k = 0; k < n; k++)
                {
                    var a = new BoneWeight
                    {
                        boneIndex0 = r.ReadByte(), boneIndex1 = r.ReadByte(), boneIndex2 = r.ReadByte(), boneIndex3 = r.ReadByte(),
                        weight0 = r.ReadUInt16(), weight1 = r.ReadUInt16(), weight2 = r.ReadUInt16(), weight3 = r.ReadUInt16()
                    };
                    float sum = a.weight0 + a.weight1 + a.weight2 + a.weight3;
                    if (sum < 1) throw new InvalidDataException("Unweighted vertex");
                    a.weight0 /= sum; a.weight1 /= sum; a.weight2 /= sum; a.weight3 /= sum;
                    weights[k] = a;
                }
                var bind = new Matrix4x4[joints];
                for (int j = 0; j < joints; j++)
                    for (int k = 0; k < 16; k++) bind[j][k] = r.ReadSingle();
                if (info.key == "Body") Drapes = ClothClearance.Measure(index.names, positions, weights, bind);
                mesh.bindposes = bind; mesh.boneWeights = weights;
            }
            mesh.UploadMeshData(true);
            info.mesh = mesh;
            return info;
        }

        public void Release()
        {
            foreach (var part in parts) SculptureCache.Free(part.mesh);
        }

        static Transform Child(Transform parent, string key)
        {
            var child = new GameObject(key).transform;
            child.SetParent(parent, false); child.gameObject.layer = parent.gameObject.layer;
            return child;
        }

        static void Setup(Renderer renderer, Material material)
        {
            renderer.sharedMaterial = material;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
        }

        static Transform Tool(Section part, Transform parent, Material material)
        {
            var t = Child(parent, part.key);
            t.localScale = part.scale;
            t.gameObject.AddComponent<MeshFilter>().sharedMesh = part.mesh;
            Setup(t.gameObject.AddComponent<MeshRenderer>(), material);
            return t;
        }

        public BrushFighter Create(Transform root, Material material)
        {
            var h = new BrushFighter
            {
                transform = root, identity = index.role, pose = samples, motion = index.moves,
                upper = index.upper, fittings = index.props,
                joints = new Transform[index.names.Length], equipment = new Transform[7]
            };
            for (int j = 0; j < h.joints.Length; j++)
            {
                int parent = index.parents[j];
                var t = Child(parent < 0 ? root : h.joints[parent], index.names[j]);
                t.localPosition = index.shifts[j];
                if (t.name == "Grip.R") h.right = t;
                if (t.name == "Grip.L") h.left = t;
                h.joints[j] = t;
            }
            int item = 0;
            foreach (var p in parts)
            {
                if (p.socket == -1)
                {
                    var skin = Child(root, p.key).gameObject.AddComponent<SkinnedMeshRenderer>();
                    skin.rootBone = root; skin.bones = h.joints; skin.sharedMesh = p.mesh;
                    skin.quality = SkinQuality.Bone4;
                    skin.localBounds = new Bounds(new Vector3(0, 1, 0), new Vector3(5, 4, 5));
                    Setup(skin, material);
                    if (p.key == "Body") h.body = skin;
                    else h.flame = skin.transform;
                }
                else if (p.key == "String")
                {
                    h.bowString = Child(h.grip, "String");
                    Tool(p, h.bowString, material); Tool(p, h.bowString, material);
                }
                else if (p.key == "Arrow") h.nock = Tool(p, h.grip, material);
                else
                {
                    var tool = Tool(p, h.joints[p.socket], material);
                    if (p.key == "Bow") h.grip = tool;
                    h.equipment[item++] = tool;
                    tool.gameObject.SetActive(false);
                }
            }
            h.Show(h.Find("Idle"), 0);
            return h;
        }
    }
}
