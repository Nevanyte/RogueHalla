using System;
using Roguehalla.Net;
using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>The champion of the splash: the game's own model and clips, held in one frame of the signature ability. Breath, a shift of
    /// weight on planted feet and moving hair and cloth lie over the held frame. The move either runs on from
    /// that frame through the clip and back to it, or gathers and rushes from the clip's start into it.</summary>
    internal sealed class SplashSitter : IDisposable
    {
        const float Blend = .16f, Rate = 1 / 30f, Leave = .20f, Settle = .42f;
        internal readonly string Name;
        internal readonly Transform Root;
        internal Texture2D Loose => _grasp.Loose;

        readonly ChampionRig _rig;
        readonly BrushFighter _hero;
        readonly SplashHand _hand;
        readonly BrushFighter.Exposure _clip, _idle;
        readonly Leg _right, _left;
        readonly int _spine, _chest, _neck, _head, _locks, _train, _hem, _tunic, _halo;
        readonly int[] _living, _bent;
        readonly SplashGrasp _grasp;
        readonly Arm _main, _second;
        readonly Transform _grip;

        sealed class Arm
        {
            internal Transform Upper, Lower, Hand;
            internal SplashGrasp.Hold Hold;
        }
        readonly Transform _tool;
        readonly Vector3 _tip;
        readonly float _follow, _return;

        /// <summary>Length of the move in seconds, and when its blow lands.</summary>
        internal float ActTime => _follow + _return;
        internal readonly float Lands;

        sealed class Leg
        {
            internal Transform Thigh, Shin, Foot;
            internal Vector3 At; internal Quaternion Turn;
        }

        internal SplashSitter(Transform parent, int faction, Material body, Material tools)
        {
            _hand = SplashHand.Of(faction);
            Name = SculptureCache.Key(ActorKind.Player, (FactionId)faction, null, null);
            var text = Resources.Load<TextAsset>("Sculpture/" + Name);
            if (!text) throw new InvalidOperationException("Missing champion " + Name);
            var bytes = text.bytes; Resources.UnloadAsset(text);
            _rig = new ChampionRig(bytes);
            Root = new GameObject("Splash champion") { layer = parent.gameObject.layer }.transform; Root.SetParent(parent, false);
            Root.localRotation = Quaternion.Euler(0, 90 + _hand.View, 0);
            _hero = _rig.Create(Root, tools);
            _hero.body.sharedMaterial = body;
            // The echo and the figure can be drawn in one frame, in two poses.
            foreach (var skin in Root.GetComponentsInChildren<SkinnedMeshRenderer>(true)) { skin.forceMatrixRecalculationPerRender = true; skin.updateWhenOffscreen = true; }
            bool bow = _hand.Gear == "Bow";
            _grasp = new SplashGrasp(bytes, _hero.joints, _hand.Handle, _hand.Fingers, !bow, bow || _hand.Second > -9);
            _hero.body.sharedMesh = _grasp.Body;
            _main = Reach(bow ? "L" : "R", bow ? _grasp.Left : _grasp.Right); _second = Reach("L", _grasp.Left); _grip = bow ? _hero.left : _hero.right;
            _clip = _hero.Find(_hand.Clip); _idle = _hero.Find("Idle");
            _spine = Joint("Spine"); _chest = Joint("Chest"); _neck = Joint("Neck"); _head = Joint("Head"); _locks = Joint("Locks"); _train = Joint("Train"); _hem = Joint("Hem");
            _tunic = Joint("Tunic"); _halo = Joint("Halo");
            _living = Array.FindAll(new[] { _spine, _chest, _neck, _head, _locks, _train, _hem, _tunic, _halo, Joint("Bell.R"), Joint("Bell.L") }, j => j >= 0);
            _bent = Array.ConvertAll(_hand.Bends, b => Joint(b.joint));
            _right = Limb("R"); _left = Limb("L");
            foreach (var piece in _hero.equipment) if (piece && piece.name == _hand.Gear) _tool = piece;
            if (_tool)
            {
                var box = _tool.GetComponent<MeshFilter>().sharedMesh.bounds;
                _tip = _hand.Gear == "Shield" ? box.center : new Vector3(box.center.x, box.max.y * .94f, box.center.z);
            }
            // Feet are planted where the held pose has them.
            Show(_hand.Frame); if (_hand.Stride) Bend(1);
            foreach (var leg in new[] { _right, _left }) { leg.At = Root.InverseTransformPoint(leg.Foot.position); leg.Turn = Quaternion.Inverse(Root.rotation) * leg.Foot.rotation; }
            bool gathers = _hand.Gather > 0;
            _follow = gathers ? _hand.Gather : Mathf.Max(.3f, (_clip.n - _hand.Frame) * Rate * _hand.Pace);
            _return = gathers ? _hand.Rush : Mathf.Max(.45f, _hand.Frame * Rate * (_hand.Frame > _clip.mark ? 1.3f : 1.6f));
            Lands = gathers ? ActTime - .05f : _follow;
            if (!gathers)
                for (float s = 0; s < ActTime; s += .01f)
                    if (Tick(s) <= _clip.mark && Tick(s + .01f) >= _clip.mark && Tick(s + .01f) > Tick(s)) { Lands = s; break; }
            foreach (var key in _hand.Carries) if (key.Strike) Lands = key.When * ActTime;
        }

        int Joint(string name) => Array.FindIndex(_hero.joints, j => j.name == name);

        Leg Limb(string side) => new Leg
        { Thigh = _hero.joints[Joint("Thigh." + side)], Shin = _hero.joints[Joint("Shin." + side)], Foot = _hero.joints[Joint("Foot." + side)] };

        Arm Reach(string side, SplashGrasp.Hold hold) => new Arm { Upper = _hero.joints[Joint("Arm." + side)], Lower = _hero.joints[Joint("Forearm." + side)], Hand = _hero.joints[Joint("Hand." + side)], Hold = hold };

        // The clip's frame at a moment of the move: on from the held frame to the end, then from the beginning up to the held frame.
        float Tick(float s)
        {
            if (s < _follow) return Mathf.Lerp(_hand.Frame, _clip.n, Mathf.Pow(s / _follow, _hand.Ease));
            float y = Mathf.Clamp01((s - _follow) / _return);
            if (_hand.Gather > 0) return _hand.Frame * Mathf.Pow(y, _hand.Ease);
            return _hand.Frame * (_hand.Frame > _clip.mark ? Mathf.SmoothStep(0, 1, y) : 1 - Mathf.Pow(1 - y, 1.9f));
        }

        // Ability clips are cut for empty hands. The splash keeps the champion's weapon in them, and lays it across the closed palm.
        void Show(float tick)
        {
            _hero.Show(_clip, tick * Rate);
            if (_main.Hold.Closed)
            {
                var turn = _main.Hold.Turn * Quaternion.Euler(0, _hand.Roll, 0);
                _grip.SetLocalPositionAndRotation(_main.Hold.At - turn * new Vector3(0, _hand.First, 0), turn);
            }
            foreach (var piece in _hero.equipment)
                if (piece && piece.gameObject.activeSelf != (piece == _tool)) piece.gameObject.SetActive(piece == _tool);
            if (_hero.flame && !_hero.flame.gameObject.activeSelf) _hero.flame.gameObject.SetActive(true);
            if (_hand.Gear != "Bow" || _clip.arm == "Bow" || !_hero.bowString) return;
            if (_hero.nock) _hero.nock.gameObject.SetActive(false);
            for (int i = 0; i < 2; i++)
            {
                var half = _hero.bowString.GetChild(i);
                half.localPosition = new Vector3(0, i == 0 ? .345f : -.345f, -.163f); half.localRotation = Quaternion.identity; half.localScale = new Vector3(.0035f, .69f, .0035f);
            }
        }

        void Bend(float weight)
        {
            if (weight <= 0) return;
            _hero.joints[0].localPosition += _hand.Sink * weight;
            for (int i = 0; i < _bent.Length; i++)
                if (_bent[i] >= 0) _hero.joints[_bent[i]].localRotation *= Quaternion.SlerpUnclamped(Quaternion.identity, Quaternion.Euler(_hand.Bends[i].turn), weight);
        }

        /// <summary>Poses the model. <paramref name="act"/> is the time since the move began, negative while the pose is held.
        /// <paramref name="plain"/> shows the model's idle clip alone.</summary>
        internal void Pose(float now, float act, bool still, bool plain = false)
        {
            bool acting = act >= 0 && act < ActTime;
            foreach (var piece in _rig.Drapes) piece.Unfold(_hero.joints);
            if (plain) { _hero.Show(_idle, still ? 0 : Mathf.Repeat(now, _idle.Duration)); return; }
            float hold = !acting ? 1 : Mathf.Max(1 - Mathf.SmoothStep(0, 1, act / Leave), Mathf.SmoothStep(0, 1, (act - ActTime + Settle) / Settle));
            hold = Mathf.Lerp(_hand.Keep, 1, hold);
            float swing = still ? 0 : _hand.Swing * Mathf.Sin(now * 1.13f);
            if (acting && _hand.Gather > 0)
            {
                float near = Mathf.SmoothStep(0, 1, (act - ActTime + Settle) / Settle);
                Show(act < _follow ? _hand.Frame + swing : Tick(act) + swing * near);
                if (act < _follow) _hero.BlendPose(_clip, 0, Mathf.SmoothStep(0, 1, act / _follow));
            }
            else if (acting)
            {
                Show(Tick(act));
                if (act < _follow && act > _follow - Blend) _hero.BlendPose(_clip, 0, Mathf.SmoothStep(0, 1, (act - _follow + Blend) / Blend));
            }
            else Show(_hand.Frame + swing);
            Bend(hold);
            if (!still) Live(now, hold);
            if (hold > 0) { Plant(_right, hold); Plant(_left, hold); }
            Carry(acting ? act / ActTime : 0, hold);
            foreach (var piece in _rig.Drapes) piece.Fit(_hero);
        }

        // Brings the weapon to where the splash wants it, and the hands with it. Keys are relative to the chest, in the picture's axes.
        void Carry(float share, float hold)
        {
            var keys = _hand.Carries;
            if (keys.Length == 0 || !_main.Hold.Closed) return;
            var key = keys[0];
            for (int i = 1; i < keys.Length && share > keys[i - 1].When; i++)
            {
                float t = Mathf.Clamp01((share - keys[i - 1].When) / (keys[i].When - keys[i - 1].When)); t = keys[i].Strike ? t * t : Mathf.SmoothStep(0, 1, t);
                key.At = Vector3.Lerp(keys[i - 1].At, keys[i].At, t); key.Along = Vector3.Slerp(keys[i - 1].Along.normalized, keys[i].Along.normalized, t); key.Elbow = Vector3.Lerp(keys[i - 1].Elbow, keys[i].Elbow, t); key.Other = Vector3.Lerp(keys[i - 1].Other, keys[i].Other, t);
            }
            float weight = keys.Length > 1 ? 1 : hold;
            if (weight > 0) Grip(_main, _hero.joints[_chest].position + key.At, key.Along.normalized, key.Elbow, weight);
            if (_hand.Second > -9 && _second.Hold.Closed) Grip(_second, _grip.TransformPoint(0, _hand.Second, 0), _grip.up, key.Other, 1);
        }

        // Two bones reach for the handle. The hand turns about the handle until it lies in line with the forearm.
        static void Grip(Arm arm, Vector3 at, Vector3 along, Vector3 elbow, float weight)
        {
            Quaternion upper = arm.Upper.rotation, lower = arm.Lower.rotation, hand = arm.Hand.rotation;
            Vector3 shoulder = arm.Upper.position, forward = Vector3.ProjectOnPlane(at - shoulder, along).normalized, joint = shoulder, wrist = at;
            float a = (arm.Lower.position - shoulder).magnitude, b = (arm.Hand.position - arm.Lower.position).magnitude;
            var turn = Quaternion.identity;
            for (int i = 0; i < 6; i++)
            {
                turn = Quaternion.LookRotation(Vector3.Cross(forward, along), along) * Quaternion.Inverse(arm.Hold.Turn);
                wrist = at - turn * arm.Hold.At;
                Vector3 way = wrist - shoulder; float reach = Mathf.Clamp(way.magnitude, .05f, a + b - .002f); way = way.normalized;
                float x = (a * a - b * b + reach * reach) / (2 * reach);
                joint = shoulder + way * x + Vector3.ProjectOnPlane(elbow, way).normalized * Mathf.Sqrt(Mathf.Max(0, a * a - x * x)); wrist = shoulder + way * reach;
                forward = Vector3.ProjectOnPlane(wrist - joint, along).normalized;
            }
            arm.Upper.rotation = Quaternion.FromToRotation(arm.Lower.position - shoulder, joint - shoulder) * arm.Upper.rotation;
            arm.Lower.rotation = Quaternion.FromToRotation(arm.Hand.position - arm.Lower.position, wrist - joint) * arm.Lower.rotation;
            // The forearm takes half of the hand's twist, as a real one does.
            Vector3 axis = (wrist - joint).normalized; var twist = turn * Quaternion.Inverse(arm.Hand.rotation); float half = Mathf.Atan2(Vector3.Dot(new Vector3(twist.x, twist.y, twist.z), axis), twist.w) * Mathf.Rad2Deg;
            arm.Lower.rotation = Quaternion.AngleAxis(Mathf.DeltaAngle(0, 2 * half) * .5f, axis) * arm.Lower.rotation;
            Quaternion newUpper = arm.Upper.rotation, newLower = arm.Lower.rotation;
            arm.Upper.rotation = Quaternion.Slerp(upper, newUpper, weight); arm.Lower.rotation = Quaternion.Slerp(lower, newLower, weight); arm.Hand.rotation = Quaternion.Slerp(hand, turn, weight);
        }

        void Live(float now, float hold)
        {
            var joints = _hero.joints;
            float idle = Mathf.Repeat(now, _idle.Duration) * 30; int key = (int)idle, next = Mathf.Min(key + 1, _idle.n);
            foreach (int j in _living)
            {
                _hero.BoneKey(_idle, 0, j, out _, out var first); _hero.BoneKey(_idle, key, j, out _, out var a); _hero.BoneKey(_idle, next, j, out _, out var b);
                joints[j].localRotation *= Quaternion.SlerpUnclamped(Quaternion.identity, Quaternion.Inverse(first) * Quaternion.Slerp(a, b, idle - key), j == _head || j == _neck ? _hand.Gaze : 1.3f);
            }
            float breath = Mathf.Sin(now * 1.75f) * _hand.Breath, shift = Mathf.Sin(now * .92f);
            joints[0].position += Root.TransformVector(new Vector3(.026f * shift, -.014f + .012f * breath, .014f * Mathf.Sin(now * .71f + 1))) * hold;
            void Turn(int j, float x, float y, float z) { if (j >= 0) joints[j].localRotation *= Quaternion.Euler(x, y, z); }
            Turn(_spine, .9f * breath, 1.4f * shift * hold, 1.1f * shift * hold);
            Turn(_chest, -2.1f * breath, 1.1f * shift, 0);
            Turn(_neck, .7f * breath, -.9f * shift, 0);
            Turn(_head, .9f * breath, 2.2f * Mathf.Sin(now * .57f), 1.2f * Mathf.Sin(now * .83f));
            // Hair and cloth ride the same wind; each lower piece follows the one it hangs from.
            float gale = _hand.Gale;
            Turn(_locks, gale * (4.5f * Mathf.Sin(now * 2.1f) + 2f * Mathf.Sin(now * 3.7f)), gale * 5f * Mathf.Sin(now * 1.6f + 1), gale * 4f * Mathf.Sin(now * 1.9f + 2));
            Turn(_train, gale * (6f * Mathf.Sin(now * 1.7f) + 2f * Mathf.Sin(now * 3.1f)), gale * 4f * Mathf.Sin(now * 1.3f + 2), gale * 4f * Mathf.Sin(now * 1.5f + 1));
            Turn(_hem, gale * (8f * Mathf.Sin(now * 1.7f - 1.1f) + 3f * Mathf.Sin(now * 3.1f - 1.1f)), gale * 5f * Mathf.Sin(now * 1.3f + .9f), gale * 5f * Mathf.Sin(now * 1.5f - .1f));
            Turn(_tunic, 2.5f * Mathf.Sin(now * 1.9f), 0, 2.5f * Mathf.Sin(now * 1.4f + 1));
            Turn(_halo, 0, 0, 5f * Mathf.Sin(now * .5f));
            foreach (var arm in _hand.FreeArms) Turn(Joint(arm), 1.8f * Mathf.Sin(now * 1.75f - .6f), 2f * Mathf.Sin(now * .92f - .5f), 1.4f * Mathf.Sin(now * 1.2f));
        }

        // The hips move over feet that stay where they are: bend the knee to the length, then turn the leg to the spot.
        void Plant(Leg leg, float weight)
        {
            Vector3 goal = Vector3.Lerp(leg.Foot.position, Root.TransformPoint(leg.At), weight), hip = leg.Thigh.position, knee = leg.Shin.position, ankle = leg.Foot.position;
            var flat = Quaternion.Slerp(leg.Foot.rotation, Root.rotation * leg.Turn, weight);
            float upper = (knee - hip).magnitude, lower = (ankle - knee).magnitude, reach = Mathf.Clamp((goal - hip).magnitude, .05f, upper + lower - .0005f);
            Vector3 axis = Vector3.Cross(ankle - knee, hip - knee);
            if (axis.sqrMagnitude < 1e-8f) axis = Root.right;
            float wanted = Mathf.Acos(Mathf.Clamp((upper * upper + lower * lower - reach * reach) / (2 * upper * lower), -1, 1)) * Mathf.Rad2Deg;
            leg.Shin.rotation = Quaternion.AngleAxis(Vector3.Angle(ankle - knee, hip - knee) - wanted, axis) * leg.Shin.rotation;
            leg.Thigh.rotation = Quaternion.FromToRotation(leg.Foot.position - hip, goal - hip) * leg.Thigh.rotation;
            leg.Foot.rotation = flat;
        }

        /// <summary>Puts the flame in the palm out until the next pose: an echo of fire is only a pale blot.</summary>
        internal void Snuff() { if (_hero.flame) _hero.flame.gameObject.SetActive(false); }

        /// <summary>The weapon's point in the world, for the trail.</summary>
        internal Vector3 Tip => _tool ? _tool.TransformPoint(_tip) : _hero.right.position;

        public void Dispose()
        {
            if (Root) SculptureCache.Free(Root.gameObject);
            _rig.Release(); _grasp.Dispose();
        }
    }
}
