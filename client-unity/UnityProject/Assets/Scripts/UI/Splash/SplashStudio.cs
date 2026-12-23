using System;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Roguehalla.Client
{
    /// <summary>A small room for one sitter before a camera of its own. It draws the champion and an ink echo of the pose, once
    /// for each choice and size of the window. Its objects are active only during a drawing.</summary>
    internal sealed class SplashStudio : IDisposable
    {
        const int Layer = 30;
        static readonly int InkId = Shader.PropertyToID("_Ink"), EdgeId = Shader.PropertyToID("_Edge"), KeyId = Shader.PropertyToID("_Key"),
            PalId = Shader.PropertyToID("_Pal"), FlowId = Shader.PropertyToID("_Flow"), TonesId = Shader.PropertyToID("_Tones"), FormId = Shader.PropertyToID("_Form");

        readonly GameObject _root;
        readonly Camera _camera;
        readonly Material _portrait, _painting;
        SplashSitter _sitter;
        SplashHand _hand;

        internal string Name => _sitter?.Name ?? "";
        /// <summary>Share of the picture's height, from below, that the pose may fill.</summary>
        internal float Room = 1;

        internal SplashStudio()
        {
            var portrait = Resources.Load<Shader>("Splash/Portrait"); var painting = Resources.Load<Shader>("Splash/Painting");
            if (!portrait || !portrait.isSupported || !painting || !painting.isSupported) throw new InvalidOperationException("Splash shaders unavailable");
            _root = new GameObject("Splash studio") { hideFlags = HideFlags.DontSave, layer = Layer };
            _root.SetActive(false);
            _portrait = new Material(portrait) { name = "Splash portrait" }; _painting = new Material(painting) { name = "Splash painting" };
            var eye = new GameObject("Splash eye"); eye.transform.SetParent(_root.transform, false);
            _camera = eye.AddComponent<Camera>();
            _camera.enabled = false; _camera.clearFlags = CameraClearFlags.SolidColor; _camera.backgroundColor = Color.clear;
            _camera.cullingMask = 1 << Layer; _camera.allowHDR = false; _camera.allowMSAA = true; _camera.useOcclusionCulling = false;
            _camera.nearClipPlane = .2f; _camera.farClipPlane = 40f;
            eye.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = false;
        }

        internal void Seat(int faction)
        {
            _sitter?.Dispose(); _sitter = null;
            _hand = SplashHand.Of(faction);
            _sitter = new SplashSitter(_root.transform, faction, _portrait);
        }

        // The view keeps the hand's height, and steps back where the picture is narrower than the pose needs.
        void Look(RenderTexture target)
        {
            float aspect = target.width / (float)target.height, metres = _hand.Span * Mathf.Max(1, SplashHand.Wide / aspect) / Room;
            _camera.fieldOfView = _hand.Lens; _camera.aspect = aspect;
            var turn = Quaternion.Euler(_hand.Tilt, 0, 0);
            _camera.transform.localRotation = turn * Quaternion.Euler(0, 0, _hand.Lean);
            _camera.transform.localPosition = new Vector3(_hand.Middle.x, _hand.Middle.y, 0) + _camera.transform.localRotation * Vector3.up * (metres * (1 - Room) * .5f) - turn * Vector3.forward * (metres * .5f / Mathf.Tan(_hand.Lens * .5f * Mathf.Deg2Rad));
        }

        void Shoot(RenderTexture target)
        {
            var before = RenderTexture.active;
            try { _root.SetActive(true); _camera.targetTexture = target; _camera.Render(); }
            finally { _camera.targetTexture = null; _root.SetActive(false); RenderTexture.active = before; }
        }

        void Set(float ink, Vector4 key)
        {
            var edge = (Vector4)_hand.Colours[SplashHand.Light].linear; edge.w = .7f;
            _portrait.SetFloat(InkId, ink); _portrait.SetVector(EdgeId, edge); _portrait.SetVector(KeyId, key);
        }

        /// <summary>Draws the champion. Returns where a flame stands in the picture, its foot from the lower left and its height; 0 for none.</summary>
        internal Vector3 Portrait(RenderTexture target, bool plain)
        {
            _sitter.Pose(plain);
            Set(0, new Vector4(-.55f, .62f, -.62f));
            Look(target); Shoot(target);
            var flame = _sitter.Flame;
            if (plain || !flame) return default;
            Bounds box = flame.bounds; Vector2 foot = _camera.WorldToViewportPoint(new Vector3(box.center.x, box.min.y, box.center.z)), top = _camera.WorldToViewportPoint(new Vector3(box.center.x, box.max.y, box.center.z));
            return new Vector3(foot.x, foot.y, top.y - foot.y);
        }

        /// <summary>Paints the held pose in ink.</summary>
        internal void Paint(RenderTexture target)
        {
            _sitter.Pose(false); _sitter.Snuff();
            Set(1, new Vector4(.85f, .55f, -.18f));
            var values = RenderTexture.GetTemporary(target.width, target.height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear, 4);
            values.wrapMode = TextureWrapMode.Clamp;
            var before = RenderTexture.active;
            try
            {
                Look(target); Shoot(values);
                _painting.SetVectorArray(PalId, _hand.Palette);
                Vector2 flow = _hand.Flow.normalized;
                _painting.SetVector(FlowId, new Vector4(flow.x, flow.y, _hand.Drag)); _painting.SetVector(TonesId, _hand.Tones);
                Graphics.Blit(values, target, _painting, 0);
            }
            finally { RenderTexture.active = before; RenderTexture.ReleaseTemporary(values); }
        }

        internal void Wash(RenderTexture target)
        {
            _painting.SetVectorArray(PalId, _hand.Palette); _painting.SetVector(FormId, _hand.Form);
            var before = RenderTexture.active;
            Graphics.Blit(Texture2D.blackTexture, target, _painting, 1);
            RenderTexture.active = before;
        }

        public void Dispose()
        {
            _sitter?.Dispose(); _sitter = null;
            foreach (var thing in new UnityEngine.Object[] { _root, _portrait, _painting }) SculptureCache.Free(thing);
        }
    }
}
