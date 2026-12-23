using System;
using Roguehalla.Net;
using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>The champion of the splash: the game's own model, standing still in one frame of the signature ability's clip, with the
    /// splash's own bends, both feet on the ground and the weapon in closed hands.</summary>
    internal sealed class SplashSitter : IDisposable
    {
        const float Rate = 1 / 30f;
        internal readonly string Name;
        internal readonly Transform Root;

        readonly ChampionRig _rig;
        readonly BrushFighter _hero;
        readonly SplashHand _hand;
        readonly BrushFighter.Exposure _clip, _idle;
        readonly Leg _right, _left;
        readonly int _chest;
        readonly int[] _bent;
        readonly SplashGrasp _grasp;
        readonly Arm _main, _second;
        readonly Transform _grip;

        sealed class Arm
        {
            internal Transform Upper, Lower, Hand;
            internal SplashGrasp.Hold Hold;
        }
        readonly Transform _tool;

        sealed class Leg
        {
            internal Transform Thigh, Shin, Foot;
            internal Vector3 At; internal Quaternion Turn;
        }

        internal SplashSitter(Transform parent, int faction, Material ink)
        {
            _hand = SplashHand.Of(faction);
            Name = SculptureCache.Key(ActorKind.Player, (FactionId)faction, null, null);
            var text = Resources.Load<TextAsset>("Sculpture/" + Name);
            if (!text) throw new InvalidOperationException("Missing champion " + Name);
            var bytes = text.bytes; Resources.UnloadAsset(text);
            _rig = new ChampionRig(bytes);
            Root = new GameObject("Splash champion") { layer = parent.gameObject.layer }.transform; Root.SetParent(parent, false);
            Root.localRotation = Quaternion.Euler(0, 90 + _hand.View, 0);
            _hero = _rig.Create(Root, ink);
            _hero.body.sharedMaterial = ink;
            // The echo and the figure can be drawn in one frame, in two poses.
            foreach (var skin in Root.GetComponentsInChildren<SkinnedMeshRenderer>(true)) { skin.forceMatrixRecalculationPerRender = true; skin.updateWhenOffscreen = true; }
            bool bow = _hand.Gear == "Bow";
            _grasp = new SplashGrasp(bytes, _hero.joints, _hand.Handle, _hand.Fingers, !bow, bow || _hand.Second > -9);
            _hero.body.sharedMesh = _grasp.Body;
            _main = Reach(bow ? "L" : "R", bow ? _grasp.Left : _grasp.Right); _second = Reach("L", _grasp.Left); _grip = bow ? _hero.left : _hero.right;
            _clip = _hero.Find(_hand.Clip); _idle = _hero.Find("Idle");
            _chest = Joint("Chest");
            _bent = Array.ConvertAll(_hand.Bends, b => Joint(b.joint));
            _right = Limb("R"); _left = Limb("L");
            foreach (var piece in _hero.equipment) if (piece && piece.name == _hand.Gear) _tool = piece;
            // Feet are planted where the held pose has them.
            Show(); if (_hand.Stride) Bend();
            foreach (var leg in new[] { _right, _left }) { leg.At = Root.InverseTransformPoint(leg.Foot.position); leg.Turn = Quaternion.Inverse(Root.rotation) * leg.Foot.rotation; }
        }

        int Joint(string name) => Array.FindIndex(_hero.joints, j => j.name == name);

        Leg Limb(string side) => new Leg
        { Thigh = _hero.joints[Joint("Thigh." + side)], Shin = _hero.joints[Joint("Shin." + side)], Foot = _hero.joints[Joint("Foot." + side)] };

        Arm Reach(string side, SplashGrasp.Hold hold) => new Arm { Upper = _hero.joints[Joint("Arm." + side)], Lower = _hero.joints[Joint("Forearm." + side)], Hand = _hero.joints[Joint("Hand." + side)], Hold = hold };

        // Ability clips are cut for empty hands. The splash keeps the champion's weapon in them, and lays it across the closed palm.
        void Show()
        {
            _hero.Show(_clip, _hand.Frame * Rate);
            if (_main.Hold.Closed)
            {
                var turn = _main.Hold.Turn;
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

        void Bend()
        {
            _hero.joints[0].localPosition += _hand.Sink;
            for (int i = 0; i < _bent.Length; i++)
                if (_bent[i] >= 0) _hero.joints[_bent[i]].localRotation *= Quaternion.Euler(_hand.Bends[i].turn);
        }

        /// <summary>Poses the model for one picture. <paramref name="plain"/> shows its idle stance instead of the held pose.</summary>
        internal void Pose(bool plain)
        {
            foreach (var piece in _rig.Drapes) piece.Unfold(_hero.joints);
            if (plain) { _hero.Show(_idle, 0); return; }
            Show(); Bend(); Plant(_right); Plant(_left);
            if (_hand.Along != default && _main.Hold.Closed)
            {
                Grip(_main, _hero.joints[_chest].position + _hand.At, _hand.Along.normalized, _hand.Elbow);
                if (_hand.Second > -9 && _second.Hold.Closed) Grip(_second, _grip.TransformPoint(0, _hand.Second, 0), _grip.up, _hand.Other);
            }
            foreach (var piece in _rig.Drapes) piece.Fit(_hero);
        }

        // Two bones reach for the handle. The hand turns about the handle until it lies in line with the forearm.
        static void Grip(Arm arm, Vector3 at, Vector3 along, Vector3 elbow)
        {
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
            arm.Hand.rotation = turn;
        }

        // The hips sink over feet that stay where they are: bend the knee to the length, then turn the leg to the spot.
        void Plant(Leg leg)
        {
            Vector3 goal = Root.TransformPoint(leg.At), hip = leg.Thigh.position, knee = leg.Shin.position, ankle = leg.Foot.position;
            float upper = (knee - hip).magnitude, lower = (ankle - knee).magnitude, reach = Mathf.Clamp((goal - hip).magnitude, .05f, upper + lower - .0005f);
            Vector3 axis = Vector3.Cross(ankle - knee, hip - knee);
            if (axis.sqrMagnitude < 1e-8f) axis = Root.right;
            float wanted = Mathf.Acos(Mathf.Clamp((upper * upper + lower * lower - reach * reach) / (2 * upper * lower), -1, 1)) * Mathf.Rad2Deg;
            leg.Shin.rotation = Quaternion.AngleAxis(Vector3.Angle(ankle - knee, hip - knee) - wanted, axis) * leg.Shin.rotation;
            leg.Thigh.rotation = Quaternion.FromToRotation(leg.Foot.position - hip, goal - hip) * leg.Thigh.rotation;
            leg.Foot.rotation = Root.rotation * leg.Turn;
        }

        /// <summary>Puts the flame in the palm out until the next pose: an echo of fire is only a pale blot.</summary>
        internal void Snuff() { if (_hero.flame) _hero.flame.gameObject.SetActive(false); }

        /// <summary>The flame in the palm, or null.</summary>
        internal Renderer Flame => _hero.flame && _hero.flame.gameObject.activeSelf ? _hero.flame.GetComponent<Renderer>() : null;

        public void Dispose()
        {
            if (Root) SculptureCache.Free(Root.gameObject);
            _rig.Release(); _grasp.Dispose();
        }
    }
}
