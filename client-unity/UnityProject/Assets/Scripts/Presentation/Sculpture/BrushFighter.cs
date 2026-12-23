using System;
using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Exact local pose stream shared by the interchange files and this studio.
    /// Bones are addressed once, never found by name while a clip is running.</summary>
    public sealed class BrushFighter
    {
        [Serializable]
        public struct Exposure
        {
            public string name, arm;
            public int n, mark, start;
            public bool repeat;
            public float Duration => n / 30f;
            public float Release => mark / 30f;
        }
        [Serializable]
        public sealed class Fitting
        {
            public string key;
            public int joint;
            public Vector3 pos;
            public Quaternion turn;
        }
        internal int[] upper;
        internal Fitting[] fittings;
        public Transform transform;
        public int identity;
        public Transform[] joints;
        public Transform right, left;
        internal float[] pose;
        public Exposure[] motion;
        public SkinnedMeshRenderer body;
        public Transform flame;
        public Transform[] equipment;
        public Transform bowString;
        public Transform nock;
        public Transform grip;
        public Exposure Find(string key)
        {
            if (key == "Arrow") key = "Bow";
            if (key == "Orb") key = "Wand";
            for(int i=0;i<motion.Length;i++) if(motion[i].name==key)return motion[i];
            throw new ArgumentException("Figure "+identity+" is missing "+key);
        }
        // Read a single authored key without moving a live joint.
        internal void BoneKey(Exposure clip, int key, int index, out Vector3 shift, out Quaternion turn)
        {
            int start = clip.start / 4, size = joints.Length;
            int i = key * size + index;
            shift = Point(start + 3 * i);
            turn = Rotation(start + (clip.n + 1) * size * 3 + 4 * i);
        }

        // Object.name makes a new string on every read.
        Transform[] _namedParts;
        string[] _partNames;
        string PartName(int k)
        {
            if(_namedParts!=equipment)
            {
                _namedParts=equipment;
                _partNames=new string[equipment.Length];
                for(int i=0;i<equipment.Length;i++) if(equipment[i]) _partNames[i]=equipment[i].name;
            }
            return _partNames[k];
        }

        public void Show(Exposure a,float seconds)
        {
            float tick=Mathf.Clamp(30f*seconds,0f,a.n);
            var j=Mathf.FloorToInt(tick);
            float t=tick-j;
            int count=joints.Length, offset=a.start/4;
            int p=offset+j*count*3;
            int r=offset+(a.n+1)*count*3+j*count*4;
            int step=j<a.n?count:0;
            for(int b=0;b<count;b++)
            {
                var loc=Vector3.LerpUnclamped(Point(p),Point(p+step*3),t);
                var q=Quaternion.SlerpUnclamped(Rotation(r),Rotation(r+step*4),t);
                joints[b].SetLocalPositionAndRotation(loc,q);
                p+=3;
                r+=4;
            }
            if(equipment!=null)
                for(int k=0;k<equipment.Length;k++)
                {
                    var part=equipment[k];
                    if(!part) continue;
                    bool on=PartName(k)==a.arm;
                    if(part.gameObject.activeSelf!=on)part.gameObject.SetActive(on);
                }
            if(flame)
            {
                bool visible=a.arm!="Shield"&&a.arm!="Bow"&&a.arm!="Fists";
                if(flame.gameObject.activeSelf!=visible)flame.gameObject.SetActive(visible);
            }
            if(a.arm=="Bow"&&bowString&&grip)
            {
                // Two fine string halves meet the actual drawing hand until the loose.
                Vector3 indent=grip.InverseTransformPoint(right.position);
                float draw=Mathf.SmoothStep(0,1,tick/11f)*(1-Mathf.SmoothStep(0,1,(tick-a.mark)/1.55f));
                var point=Vector3.Lerp(new Vector3(0,0,-.163f),indent,draw);
                for(int i=0;i<2;i++)
                {
                    var half=bowString.GetChild(i);
                    Vector3 end=new Vector3(0,(i==0?1:-1)*.69f,-.163f);
                    half.localPosition=(end+point)*.5f;
                    half.localRotation=Quaternion.FromToRotation(Vector3.up,end-point);
                    half.localScale=new Vector3(.0035f,(end-point).magnitude,.0035f);
                }
                if(nock)
                {
                    nock.gameObject.SetActive(tick<=a.mark+1);
                    nock.localPosition=point;
                    nock.localRotation=Quaternion.FromToRotation(Vector3.forward,new Vector3(-.016f,0,.14f)-point);
                }
            }
        }
        // Apply only the authored upper joints over the present walk or idle. Keep the hips,
        // roots and legs from that pose. A hit may also move the upper joints along its own track.
        internal void Upper(Exposure a, float seconds, float influence, bool positions = false)
        {
            float tick = Mathf.Clamp(seconds * 30, 0, a.n);
            int frame = (int)tick, n = joints.Length;
            int at = a.start / 4 + (a.n + 1) * n * 3 + frame * n * 4;
            int next = frame < a.n ? n * 4 : 0;
            foreach (int index in upper)
            {
                int i = at + index * 4;
                var q = Quaternion.SlerpUnclamped(Rotation(i), Rotation(i + next), tick - frame);
                var joint = joints[index];
                joint.localRotation = influence >= 1 ? q : Quaternion.Slerp(joint.localRotation, q, influence);
                if (positions)
                {
                    int p = a.start / 4 + (frame * n + index) * 3;
                    int step = frame < a.n ? n * 3 : 0;
                    var point = Vector3.LerpUnclamped(Point(p), Point(p + step), tick - frame);
                    joint.localPosition = Vector3.LerpUnclamped(joint.localPosition, point, influence);
                }
            }
        }

        // The grip keeps its registration. Share breath and fabric movement
        // with the walk or idle cycle even when a weapon occupies both hands.
        public void Carry(Exposure a, float seconds, bool reduced)
        {
            if (!reduced) ApplyCarry(new CarrySample(this, a, seconds), default, 0);
        }

        // Cache authored tracks once. No arrays or time history are needed per frame.
        Exposure _travelIdle, _travelWalk, _travelRun;
        bool _travelReady;

        internal static float StartWeight(float speed) => Mathf.SmoothStep(0, 1, (speed - .1f) / .65f);

        float Stride(float speed, out Exposure a, out Exposure b)
        {
            if (!_travelReady)
            {
                _travelIdle = Find("Idle");
                _travelWalk = Find("Walk");
                _travelRun = Find("Run");
                _travelReady = true;
            }
            bool starting = speed < .75f;
            a = starting ? _travelIdle : _travelWalk;
            b = starting ? _travelWalk : _travelRun;
            return starting ? StartWeight(speed) : Mathf.SmoothStep(0, 1, (speed - 3.3f) / 1.2f);
        }

        internal void CarryTravel(float clock, float speed, bool reduced)
        {
            if (reduced) return;
            float mix = Stride(speed, out var a, out var b);
            if (mix >= 1) { Carry(b, Mathf.Repeat(clock, b.Duration), false); return; }
            var first = new CarrySample(this, a, Mathf.Repeat(clock, a.Duration));
            var second = mix > 0 ? new CarrySample(this, b, Mathf.Repeat(clock, b.Duration)) : default;
            ApplyCarry(first, second, mix);
        }

        /// <summary>Blend local travel keys continuously at the walk/run boundary.</summary>
        internal void Travel(float clock, float speed)
        {
            float mix = Stride(speed, out var a, out var b);
            if (mix >= 1) { Show(b, Mathf.Repeat(clock, b.Duration)); return; }
            Show(a, Mathf.Repeat(clock, a.Duration));
            if (mix > 0) BlendPose(b, Mathf.Repeat(clock, b.Duration), mix);
        }

        // The source pose is resampled every time. Never mix in a solved limb from the previous frame.
        internal void BlendPose(Exposure b, float seconds, float mix)
        {
            float tick = Mathf.Clamp(seconds * 30, 0, b.n);
            int key = Mathf.FloorToInt(tick);
            int next = Mathf.Min(key + 1, b.n);
            for (int i = 0; i < joints.Length; i++)
            {
                BoneKey(b, key, i, out var p, out var q);
                BoneKey(b, next, i, out var p2, out var q2);
                var joint = joints[i];
                joint.SetLocalPositionAndRotation(
                    Vector3.LerpUnclamped(joint.localPosition, Vector3.LerpUnclamped(p, p2, tick - key), mix),
                    Quaternion.SlerpUnclamped(joint.localRotation, Quaternion.SlerpUnclamped(q, q2, tick - key), mix));
            }
        }

        readonly struct CarrySample
        {
            readonly BrushFighter _rig;
            readonly int _turn, _step;
            readonly float _phase;
            public readonly float Lift;

            public CarrySample(BrushFighter rig, Exposure a, float seconds)
            {
                _rig = rig;
                int n = rig.joints.Length;
                float sample = Mathf.Clamp(seconds * 30, 0, a.n);
                int k = (int)sample, m = k < a.n ? n : 0;
                int p = a.start / 4 + k * n * 3;
                _turn = a.start / 4 + (a.n + 1) * n * 3 + k * n * 4;
                _phase = sample - k;
                _step = m * 4;
                Lift = Mathf.Lerp(rig.Point(p).y, rig.Point(p + m * 3).y, _phase);
            }

            public Quaternion Turn(int joint)
            {
                int i = _turn + joint * 4;
                return Quaternion.SlerpUnclamped(_rig.Rotation(i), _rig.Rotation(i + _step), _phase);
            }
        }

        void ApplyCarry(CarrySample a, CarrySample b, float mix)
        {
            var hips = joints[0].localPosition;
            hips.y = Mathf.Lerp(hips.y, Mathf.Lerp(a.Lift, b.Lift, mix), .58f);
            joints[0].localPosition = hips;
            for (int i = 1; i < Math.Min(9, joints.Length); i++)
            {
                var turn = a.Turn(i);
                if (mix > 0) turn = Quaternion.SlerpUnclamped(turn, b.Turn(i), mix);
                joints[i].localRotation = Quaternion.Slerp(joints[i].localRotation, turn, i < 5 ? .22f : .8f);
            }
        }

        public bool Try(string key, out Exposure clip)
        {
            foreach (var item in motion) if (item.name == key) { clip = item; return true; }
            clip = default; return false;
        }
        Vector3 Point(int k)=>new Vector3(-pose[k],pose[k+1],pose[k+2]);
        Quaternion Rotation(int k)=>new Quaternion(pose[k],-pose[k+1],-pose[k+2],pose[k+3]);
    }
}
