using System;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;

namespace Roguehalla.Client
{
    /// <summary>A single immutable pigment mesh and pose bank shared by all instances.</summary>
    public sealed class FieldRig
    {
        [Serializable] public sealed class Clip
        {
            public string key;
            public int first,frames;
            public float duration,sourceStart;
        }
        [Serializable] public sealed class Support
        {
            public int bone;
            public Vector3[] points;
        }
        [Serializable] public sealed class Leg
        {
            public int[] joints;
            public float[] floor;
            public Support[] probes;
        }
        [Serializable] public sealed class Index
        {
            public string id;
            public string[] nodes;
            public int[] parents;
            public int vertices,indices;
            public Clip[] clips;
            public int releaseFrame;
            public Leg[] soles;
        }
        public readonly Index info;
        internal readonly ResponseAnchor Response;
        public readonly Mesh mesh;
        internal readonly Vector3 Preparation;
        readonly float[] keys;
        static float Pigment(byte encoded){float x=encoded/255f;return x*x;}
        static Vector3 RGB(BinaryReader r)=>new Vector3(Pigment(r.ReadByte()),Pigment(r.ReadByte()),Pigment(r.ReadByte()));

        public FieldRig(byte[] bytes)
        {
            using var input=new MemoryStream(bytes,false);
            using var reader=new BinaryReader(input);
            if(reader.ReadUInt32()!=0x31304852)throw new InvalidDataException("Field figure signature");
            info=JsonUtility.FromJson<Index>(Encoding.UTF8.GetString(reader.ReadBytes(reader.ReadInt32())));
            int n=info.vertices,bones=info.nodes.Length;
            if(n<3||n>500000||info.indices%3!=0||info.indices>3000000||bones<1||bones>255||info.parents.Length!=bones)
                throw new InvalidDataException("Field figure dimensions");
            var pos=new Vector3[n];var normals=new Vector3[n];var weights=new BoneWeight[n];
            var colors=new Color[n];
            Preparation = PreparationPigment.Colour(info.id);
            bool accented = Preparation != Vector3.zero;
            var glint = accented ? null : new System.Collections.Generic.List<Vector3>(n);
            var marked = accented ? new System.Collections.Generic.List<Vector4>(n) : null;
            var triangles=new int[info.indices];
            var bind=new Matrix4x4[bones];
            for(int j=0;j<bones;j++)bind[j]=Matrix4x4.identity;
            for(int j=0;j<n;j++)pos[j]=new Vector3(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
            for(int j=0;j<n;j++)normals[j]=new Vector3(reader.ReadSByte(),reader.ReadSByte(),reader.ReadSByte()).normalized;
            for(int j=0;j<n;j++)weights[j]=new BoneWeight{boneIndex0=reader.ReadByte(),weight0=1f};
            for(int j=0;j<n;j++){
                var c=RGB(reader);colors[j]=new Color(c.x,c.y,c.z,1);
            }
            for(int j=0;j<n;j++)
            {
                var light = RGB(reader) * 4;
                if (!accented) { glint.Add(light); continue; }
                int bone = weights[j].boneIndex0;
                if ((uint)bone >= bones) throw new InvalidDataException("Field pigment joint");
                string part = info.nodes[bone];
                float amount = info.id == "AshDrake" && part == "Head joint"
                    ? PreparationPigment.Throat(pos[j]) : PreparationPigment.Weight(part, pos[j]);
                marked.Add(new Vector4(light.x, light.y, light.z, amount));
            }
            Response = ResponseAnchor.FromField(info, pos, weights);
            bool large=n>65535;
            for(int j=0;j<triangles.Length;j++)triangles[j]=large?reader.ReadInt32():reader.ReadUInt16();
            int frames=0;
            foreach(var c in info.clips)
            {
                if(c.first!=frames||c.frames<1)throw new InvalidDataException("Pose bank");
                frames+=c.frames;
            }
            int floats=checked(frames*bones*10);
            if(input.Length-input.Position!=floats*4)throw new InvalidDataException("Pose byte count");
            keys=new float[floats];Buffer.BlockCopy(bytes,(int)input.Position,keys,0,floats*4);
            // Finish the shared local keys once. Sampling and mixed poses use the same curves.
            CreatureSettle.Apply(info, keys);
            CreatureFollowThrough.Apply(info, keys);
            FieldPerformance.Apply(info, keys);
            mesh=new Mesh{name=info.id+" · pigment",indexFormat=large?IndexFormat.UInt32:IndexFormat.UInt16};
            mesh.vertices=pos;mesh.normals=normals;SrgbMeshColors.UploadLinear(mesh, colors);
            if (accented) mesh.SetUVs(0,marked); else mesh.SetUVs(0,glint);
            mesh.triangles=triangles;mesh.bindposes=bind;mesh.boneWeights=weights;
            mesh.UploadMeshData(true);
        }
        public Clip Find(string key)
        {
            foreach(var c in info.clips)if(c.key==key)return c;
            return null;
        }
        Vector3 Triple(int offset)=>new Vector3(keys[offset],keys[offset+1],keys[offset+2]);
        Quaternion Rot(int offset)=>new Quaternion(keys[offset+3],keys[offset+4],keys[offset+5],keys[offset+6]);
        internal void StepJoint(int baseFrame, int frame, int joint, float fraction, out Vector3 shift, out Quaternion turn)
        {
            int n = info.nodes.Length;
            int start = (baseFrame * n + joint) * 10, a = (frame * n + joint) * 10;
            int b = a + n * 10;
            shift = Vector3.LerpUnclamped(Triple(a), Triple(b), fraction) - Triple(start);
            turn = Quaternion.SlerpUnclamped(Rot(a), Rot(b), fraction) * Quaternion.Inverse(Rot(start));
        }

        internal Quaternion Rest(int frame, int joint) => Rot((frame * info.nodes.Length + joint) * 10);

        public void Sample(Clip clip,float seconds,Transform[] bones)
        {
            float t=Mathf.Clamp(seconds*30,0,clip.frames-1);
            int frame=Mathf.FloorToInt(t);float u=t-frame;
            int i=(clip.first+frame)*bones.Length*10;
            int j=i+(frame+1<clip.frames?bones.Length*10:0);
            for(int k=0;k<bones.Length;k++,i+=10,j+=10)
            {
                bones[k].SetLocalPositionAndRotation(Vector3.LerpUnclamped(Triple(i),Triple(j),u),Quaternion.SlerpUnclamped(Rot(i),Rot(j),u));
                bones[k].localScale=Vector3.LerpUnclamped(Triple(i+7),Triple(j+7),u);
            }
        }
        // Blend two freshly sampled clips without storing or reusing a previous pose.
        internal void Blend(Clip a, float at, Clip b, float bt, float weight, Transform[] bones)
        {
            if (weight <= 0) { Sample(a, at, bones); return; }
            if (weight >= 1) { Sample(b, bt, bones); return; }

            float ta = Mathf.Clamp(at * 30, 0, a.frames - 1);
            float tb = Mathf.Clamp(bt * 30, 0, b.frames - 1);
            int fa = Mathf.FloorToInt(ta), fb = Mathf.FloorToInt(tb);
            float ua = ta - fa, ub = tb - fb;
            int n = bones.Length;
            int ai = (a.first + fa) * n * 10, bi = (b.first + fb) * n * 10;
            int aj = ai + (fa + 1 < a.frames ? n * 10 : 0);
            int bj = bi + (fb + 1 < b.frames ? n * 10 : 0);
            for (int k = 0; k < n; k++, ai += 10, aj += 10, bi += 10, bj += 10)
            {
                var pa = Vector3.LerpUnclamped(Triple(ai), Triple(aj), ua);
                var pb = Vector3.LerpUnclamped(Triple(bi), Triple(bj), ub);
                var qa = Quaternion.SlerpUnclamped(Rot(ai), Rot(aj), ua);
                var qb = Quaternion.SlerpUnclamped(Rot(bi), Rot(bj), ub);
                var sa = Vector3.LerpUnclamped(Triple(ai + 7), Triple(aj + 7), ua);
                var sb = Vector3.LerpUnclamped(Triple(bi + 7), Triple(bj + 7), ub);
                bones[k].SetLocalPositionAndRotation(Vector3.LerpUnclamped(pa, pb, weight),
                    Quaternion.SlerpUnclamped(qa, qb, weight));
                bones[k].localScale = Vector3.LerpUnclamped(sa, sb, weight);
            }
        }

        public SkinnedMeshRenderer Create(Transform root,Material material,out Transform[] bones)
        {
            bones=new Transform[info.nodes.Length];
            for(int k=0;k<bones.Length;k++)
            {
                int parent=info.parents[k];
                if(parent>=k||parent< -1)throw new InvalidDataException("Pose parent order");
                var t=new GameObject(info.nodes[k]).transform;
                t.gameObject.layer=root.gameObject.layer;
                t.SetParent(parent<0?root:bones[parent],false);
                bones[k]=t;
            }
            Sample(Find("Idle")??info.clips[0],0,bones);
            var surface=root.gameObject.AddComponent<SkinnedMeshRenderer>();
            surface.sharedMesh=mesh;surface.rootBone=root;surface.bones=bones;
            surface.sharedMaterial=material;surface.quality=SkinQuality.Bone1;
            surface.shadowCastingMode=ShadowCastingMode.Off;
            surface.lightProbeUsage=LightProbeUsage.Off;surface.reflectionProbeUsage=ReflectionProbeUsage.Off;
            surface.localBounds=new Bounds(new Vector3(0,1.25f,0),new Vector3(12,10,12));
            return surface;
        }
    }
}
