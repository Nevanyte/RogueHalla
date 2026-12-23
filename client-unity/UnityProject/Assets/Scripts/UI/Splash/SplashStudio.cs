using System;
using Roguehalla.Net;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Roguehalla.Client
{
    /// <summary>A small room for one sitter: the champion's model upright before a camera of its own. It draws the live portrait, and
    /// once per pick the same model at the height of its attack as an ink painting. Its objects are active only during a drawing.</summary>
    internal sealed class SplashStudio : IDisposable
    {
        const int Layer = 30;
        /// <summary>The live picture reaches past the figure on every side, so a swung weapon stays inside it.</summary>
        internal const float PictureHigh = 1.34f, PictureWide = 1.62f, Feet = .12f;
        const float Lens = 20f;
        static readonly int InkId = Shader.PropertyToID("_Ink"), EdgeId = Shader.PropertyToID("_Edge"), KeyId = Shader.PropertyToID("_Key"),
            PalId = Shader.PropertyToID("_Pal"), FlowId = Shader.PropertyToID("_Flow"), TonesId = Shader.PropertyToID("_Tones"), FormId = Shader.PropertyToID("_Form");

        readonly GameObject _root;
        readonly Transform _seat;
        readonly Camera _camera;
        readonly SculptureCache _cache;
        readonly Material _portrait, _painting;
        SculptedActor _sitter;
        SplashHand _hand;
        int _faction = -1;
        WeaponId? _held;
        float _end;

        internal string Sitter => _sitter?.Key ?? "";
        internal bool Acting(float now) => _held.HasValue && now < _end;

        internal SplashStudio()
        {
            var portrait = Resources.Load<Shader>("Splash/Portrait"); var painting = Resources.Load<Shader>("Splash/Painting");
            if (!portrait || !portrait.isSupported || !painting || !painting.isSupported) throw new InvalidOperationException("Splash shaders unavailable");
            _root = new GameObject("Splash studio") { hideFlags = HideFlags.DontSave, layer = Layer };
            _root.SetActive(false);
            _portrait = new Material(portrait) { name = "Splash portrait" }; _painting = new Material(painting) { name = "Splash painting" };
            // Fighters are built to lie back under the arena's high camera. Here the sitter is stood upright again.
            _seat = new GameObject("Splash seat").transform; _seat.SetParent(_root.transform, false);
            _seat.localRotation = Quaternion.Euler(Mathf.Asin(ArenaView.GroundSquash) * Mathf.Rad2Deg, 0, 0);
            _cache = new SculptureCache(_root.transform);
            var eye = new GameObject("Splash eye"); eye.transform.SetParent(_root.transform, false);
            _camera = eye.AddComponent<Camera>();
            _camera.enabled = false; _camera.clearFlags = CameraClearFlags.SolidColor; _camera.backgroundColor = Color.clear;
            _camera.cullingMask = 1 << Layer; _camera.allowHDR = false; _camera.allowMSAA = true; _camera.useOcclusionCulling = false;
            _camera.nearClipPlane = .5f; _camera.farClipPlane = 40f;
            eye.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = false;
        }

        static void Own(Transform node)
        {
            node.gameObject.layer = Layer;
            for (int i = 0; i < node.childCount; i++) Own(node.GetChild(i));
        }

        internal void Seat(int faction)
        {
            if (_sitter != null) _cache.Rest(_sitter);
            string key = SculptureCache.Key(ActorKind.Player, (FactionId)faction, null, null);
            _sitter = _cache.Take(_seat, key, true) ?? throw new InvalidOperationException("Missing champion " + key);
            _faction = faction; _hand = SplashHand.Of(faction); _held = null; _end = 0;
            Own(_sitter.Root);
            foreach (var part in _sitter.Root.GetComponentsInChildren<Renderer>(true))
            {
                part.sharedMaterial = _portrait;
                // Two poses can be drawn in one frame.
                if (part is SkinnedMeshRenderer skin) skin.forceMatrixRecalculationPerRender = true;
            }
        }

        void Pose(float now, float degrees, bool still) =>
            _sitter.Present(now, degrees * Mathf.Deg2Rad, _held, false, false, still, 4, 1, 1, Color.white, 0, -1);

        /// <summary>Raises the weapon; <see cref="Strike"/> lets it go. Together they are the game's own attack.</summary>
        internal void Raise(float now, float windup)
        {
            _held = _hand.Weapon; _end = now + windup + 10;
            Pose(now, _hand.Facing, false);
            _sitter.Cue(_hand.Move, _hand.Facing * Mathf.Deg2Rad, windup, now);
        }

        internal void Strike(float now, float rest)
        {
            _sitter.Cue(_hand.Move, _hand.Facing * Mathf.Deg2Rad, 0, now);
            _end = now + rest;
        }

        internal void Calm() { _held = null; _end = 0; _sitter?.Cancel(); }

        void Look(float lens, float metresHigh, Vector3 centre, float tilt, float lean, float aspect)
        {
            _camera.orthographic = false; _camera.fieldOfView = lens; _camera.aspect = aspect;
            var turn = Quaternion.Euler(tilt, 0, 0);
            _camera.transform.localRotation = turn * Quaternion.Euler(0, 0, lean);
            _camera.transform.localPosition = centre - turn * Vector3.forward * (metresHigh * .5f / Mathf.Tan(lens * .5f * Mathf.Deg2Rad));
        }

        void Shoot(RenderTexture target)
        {
            var before = RenderTexture.active;
            try { _root.SetActive(true); _camera.targetTexture = target; _camera.Render(); }
            finally { _camera.targetTexture = null; _root.SetActive(false); RenderTexture.active = before; }
        }

        internal void Portrait(RenderTexture target, float now, bool still)
        {
            if (_held.HasValue && now >= _end) _held = null;
            Pose(now, _hand.Facing, still);
            _portrait.SetFloat(InkId, 0);
            var edge = _hand.Colours[SplashHand.Light].linear; edge.a = .55f;
            _portrait.SetVector(EdgeId, edge); _portrait.SetVector(KeyId, new Vector4(-.55f, .62f, -.62f));
            float metres = _hand.Metres / _hand.Tall * PictureHigh;
            Look(Lens, metres, new Vector3(0, metres * (.5f - Feet / PictureHigh), 0), 3f, 0, PictureWide / PictureHigh);
            Shoot(target);
        }

        /// <summary>Paints the attack. The sitter is back at rest afterwards.</summary>
        internal void Paint(RenderTexture target, float now)
        {
            var hand = _hand; float at = now - 60;
            _held = hand.Weapon; Pose(at, hand.View, false);
            float aim = hand.View * Mathf.Deg2Rad;
            for (int i = 0; i < hand.Blow; i++) { at += .2f; Pose(at, hand.View, false); _sitter.Cue(hand.Move, aim, 0, at); }
            at += .2f; Pose(at, hand.View, false);
            _sitter.Cue(hand.Move, aim, 1, at);
            if (hand.Frame >= Mark) { at += .1f; Pose(at, hand.View, false); _sitter.Cue(hand.Move, aim, 0, at); at += (hand.Frame - Mark) / 30f; }
            else at += hand.Frame / (Mark - 1f);
            for (float t = at - .001f; t <= at; t += .001f) Pose(t, hand.View, false);
            var values = RenderTexture.GetTemporary(target.width, target.height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear, 4);
            values.name = "Splash values"; values.wrapMode = TextureWrapMode.Clamp;
            _portrait.SetFloat(InkId, 1); _portrait.SetVector(KeyId, new Vector4(hand.Mirror ? -.85f : .85f, .55f, -.18f));
            Look(hand.Lens, hand.Span, new Vector3(hand.Middle.x, hand.Middle.y, 0), hand.Tilt, hand.Lean, target.width / (float)target.height);
            Shoot(values);
            _painting.SetVectorArray(PalId, hand.Palette);
            Vector2 flow = hand.Flow.normalized;
            _painting.SetVector(FlowId, new Vector4(flow.x, flow.y, hand.Drag)); _painting.SetVector(TonesId, hand.Tones);
            Graphics.Blit(values, target, _painting, 0);
            RenderTexture.ReleaseTemporary(values);
            Seat(_faction);
        }

        float Mark => _hand.Move == InkMove.Axe ? 13 : _hand.Move == InkMove.Bow ? 14 : _hand.Move == InkMove.Wand ? 10 : _hand.Move == InkMove.Shield ? 8 : 9;
        /// <summary>Seconds of the attack after the blow lands.</summary>
        internal float Follow => ((_hand.Move == InkMove.Axe ? 39 : _hand.Move == InkMove.Bow ? 31 : _hand.Move == InkMove.Wand ? 27 : _hand.Move == InkMove.Shield ? 24 : 28) - Mark) / 30f;

        internal void Wash(RenderTexture target)
        {
            _painting.SetVectorArray(PalId, _hand.Palette); _painting.SetVector(FormId, _hand.Form);
            var before = RenderTexture.active;
            Graphics.Blit(Texture2D.blackTexture, target, _painting, 1);
            RenderTexture.active = before;
        }

        public void Dispose()
        {
            _sitter = null; _cache.Dispose();
            SculptureCache.Free(_root); SculptureCache.Free(_portrait); SculptureCache.Free(_painting);
        }
    }
}
