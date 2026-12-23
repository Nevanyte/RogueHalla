using System;
using System.IO;
using Roguehalla.Net;
using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>The champion of the splash: the game's own model and clips, held in one frame of the signature ability. Breath, a shift of
    /// weight on planted feet and moving hair and cloth lie over the held frame. The move runs on from that frame, through the clip and
    /// back to it.</summary>
    internal sealed class SplashSitter : IDisposable
    {
        const float Blend = .16f, Rate = 1 / 30f, Leave = .20f, Settle = .42f;
        internal readonly string Name;
        internal readonly Transform Root;
        /// <summary>One texel for each vertex of the body: how freely that point of hair or cloth hangs.</summary>
        internal readonly Texture2D Loose;

        readonly ChampionRig _rig;
        readonly BrushFighter _hero;
        readonly SplashHand _hand;
        readonly BrushFighter.Exposure _clip, _idle;
        readonly Leg _right, _left;
        readonly int _spine, _chest, _neck, _head, _locks, _train, _hem, _tunic, _halo;
        readonly int[] _living, _bent;
        readonly int _fingers; readonly Quaternion _grip;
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
            Loose = Weigh(bytes, _hero.joints);
            _clip = _hero.Find(_hand.Clip); _idle = _hero.Find("Idle");
            _spine = Joint("Spine"); _chest = Joint("Chest"); _neck = Joint("Neck"); _head = Joint("Head"); _locks = Joint("Locks"); _train = Joint("Train"); _hem = Joint("Hem");
            _tunic = Joint("Tunic"); _halo = Joint("Halo");
            _living = Array.FindAll(new[] { _spine, _chest, _neck, _head, _locks, _train, _hem, _tunic, _halo, Joint("Bell.R"), Joint("Bell.L") }, j => j >= 0);
            _bent = Array.ConvertAll(_hand.Bends, b => Joint(b.joint));
            _right = Limb("R"); _left = Limb("L");
            _fingers = Joint(_hand.Gear == "Bow" ? "Fingers.L" : "Fingers.R");
            if (_fingers >= 0) _hero.BoneKey(_idle, 0, _fingers, out _, out _grip);
            foreach (var piece in _hero.equipment) if (piece && piece.name == _hand.Gear) _tool = piece;
            if (_tool)
            {
                var box = _tool.GetComponent<MeshFilter>().sharedMesh.bounds;
                _tip = _hand.Gear == "Shield" ? box.center : new Vector3(box.center.x, box.max.y * .94f, box.center.z);
            }
            // Feet are planted where the held pose has them.
            Show(_hand.Frame); if (_hand.Stride) Bend(1);
            foreach (var leg in new[] { _right, _left }) { leg.At = Root.InverseTransformPoint(leg.Foot.position); leg.Turn = Quaternion.Inverse(Root.rotation) * leg.Foot.rotation; }
            _follow = Mathf.Max(.3f, (_clip.n - _hand.Frame) * Rate); _return = Mathf.Max(.45f, _hand.Frame * Rate * (_hand.Frame > _clip.mark ? 1.3f : 1.6f));
            Lands = _follow;
            for (float s = 0; s < ActTime; s += .01f)
                if (Tick(s) <= _clip.mark && Tick(s + .01f) >= _clip.mark && Tick(s + .01f) > Tick(s)) { Lands = s; break; }
        }

        int Joint(string name) => Array.FindIndex(_hero.joints, j => j.name == name);

        Leg Limb(string side) => new Leg
        { Thigh = _hero.joints[Joint("Thigh." + side)], Shin = _hero.joints[Joint("Shin." + side)], Foot = _hero.joints[Joint("Foot." + side)] };

        // The clip's frame at a moment of the move: on from the held frame to the end, then from the beginning up to the held frame.
        float Tick(float s)
        {
            if (s < _follow) return Mathf.Lerp(_hand.Frame, _clip.n, Mathf.Pow(s / _follow, 1.35f));
            float y = Mathf.Clamp01((s - _follow) / _return);
            return _hand.Frame * (_hand.Frame > _clip.mark ? Mathf.SmoothStep(0, 1, y) : 1 - Mathf.Pow(1 - y, 1.9f));
        }

        // Ability clips are cut for empty hands. The splash keeps the champion's weapon in them, held as in the idle stance.
        void Show(float tick)
        {
            _hero.Show(_clip, tick * Rate);
            if (_fingers >= 0) _hero.joints[_fingers].localRotation = _grip;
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
            if (acting)
            {
                Show(Tick(act));
                if (act < _follow && act > _follow - Blend) _hero.BlendPose(_clip, 0, Mathf.SmoothStep(0, 1, (act - _follow + Blend) / Blend));
            }
            else Show(_hand.Frame + (still ? 0 : _hand.Swing * Mathf.Sin(now * 1.13f)));
            Bend(hold);
            if (!still) Live(now, hold);
            if (hold > 0) { Plant(_right, hold); Plant(_left, hold); }
            foreach (var piece in _rig.Drapes) piece.Fit(_hero);
        }

        void Live(float now, float hold)
        {
            var joints = _hero.joints;
            float idle = Mathf.Repeat(now, _idle.Duration) * 30; int key = (int)idle, next = Mathf.Min(key + 1, _idle.n);
            foreach (int j in _living)
            {
                _hero.BoneKey(_idle, 0, j, out _, out var first); _hero.BoneKey(_idle, key, j, out _, out var a); _hero.BoneKey(_idle, next, j, out _, out var b);
                joints[j].localRotation *= Quaternion.SlerpUnclamped(Quaternion.identity, Quaternion.Inverse(first) * Quaternion.Slerp(a, b, idle - key), 1.3f);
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

        // The rig keeps bone weights on the graphics card alone, so read how much of each vertex hangs on hair or cloth from its file.
        static Texture2D Weigh(byte[] bytes, Transform[] joints)
        {
            using var input = new BinaryReader(new MemoryStream(bytes, false));
            input.ReadUInt32(); input.ReadBytes(input.ReadInt32());
            while (true)
            {
                input.ReadString(); int socket = input.ReadInt32(); input.ReadBytes(12);
                int n = input.ReadInt32(), count = input.ReadInt32();
                input.ReadBytes(22 * n + 2 * count);
                if (socket != -1) continue;
                var loose = new Color32[256 * Mathf.CeilToInt(n / 256f)];
                for (int v = 0; v < n; v++)
                {
                    var bones = input.ReadBytes(4); float sum = 0, free = 0;
                    for (int k = 0; k < 4; k++)
                    {
                        float w = input.ReadUInt16(); sum += w;
                        string name = joints[bones[k]].name;
                        free += w * (name == "Hem" || name == "Locks" || name == "Train" ? 1 : name == "Tunic" ? .35f : name.StartsWith("Bell") ? .5f : 0);
                    }
                    loose[v] = new Color32((byte)Mathf.RoundToInt(255 * free / Mathf.Max(1, sum)), 0, 0, 255);
                }
                var map = new Texture2D(256, loose.Length / 256, TextureFormat.RGBA32, false, true) { name = "Splash loose cloth", filterMode = FilterMode.Point, hideFlags = HideFlags.HideAndDontSave };
                map.SetPixels32(loose); map.Apply(false, true);
                return map;
            }
        }

        public void Dispose()
        {
            if (Root) SculptureCache.Free(Root.gameObject);
            _rig.Release(); SculptureCache.Free(Loose);
        }
    }
}
