using System;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Roguehalla.Client
{
    /// <summary>A small room for one sitter before a camera of its own. It draws the live champion and, once per pick, an ink echo of
    /// the held pose. Its objects are active only during a drawing.</summary>
    internal sealed class SplashStudio : IDisposable
    {
        const int Layer = 30;
        static readonly int InkId = Shader.PropertyToID("_Ink"), EdgeId = Shader.PropertyToID("_Edge"), KeyId = Shader.PropertyToID("_Key"), LooseId = Shader.PropertyToID("_Loose"),
            WindId = Shader.PropertyToID("_Wind"), GlowId = Shader.PropertyToID("_Glow"), BodyId = Shader.PropertyToID("_Body"),
            PalId = Shader.PropertyToID("_Pal"), FlowId = Shader.PropertyToID("_Flow"), TonesId = Shader.PropertyToID("_Tones"), FormId = Shader.PropertyToID("_Form");

        readonly GameObject _root;
        readonly Camera _camera;
        readonly Material _body, _tools, _painting;
        SplashSitter _sitter;
        SplashHand _hand;

        internal string Name => _sitter?.Name ?? "";
        internal float ActTime => _sitter.ActTime;
        internal float Lands => _sitter.Lands;
        /// <summary>Seconds of gathering at the start of the move, in which the weapon paints nothing.</summary>
        internal float Gathers => _hand.Gather;
        /// <summary>Share of the picture's height, from below, that the pose may fill.</summary>
        internal float Room = 1;

        internal SplashStudio()
        {
            var portrait = Resources.Load<Shader>("Splash/Portrait"); var painting = Resources.Load<Shader>("Splash/Painting");
            if (!portrait || !portrait.isSupported || !painting || !painting.isSupported) throw new InvalidOperationException("Splash shaders unavailable");
            _root = new GameObject("Splash studio") { hideFlags = HideFlags.DontSave, layer = Layer };
            _root.SetActive(false);
            _body = new Material(portrait) { name = "Splash body" }; _tools = new Material(portrait) { name = "Splash weapon" }; _painting = new Material(painting) { name = "Splash painting" };
            _body.SetFloat(BodyId, 1);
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
            _sitter = new SplashSitter(_root.transform, faction, _body, _tools);
            _body.SetTexture(LooseId, _sitter.Loose);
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

        void Set(float ink, Vector4 key, float now, bool still)
        {
            var edge = (Vector4)_hand.Colours[SplashHand.Light].linear; edge.w = .7f;
            foreach (var material in new[] { _body, _tools })
            {
                material.SetFloat(InkId, ink); material.SetVector(EdgeId, edge); material.SetVector(KeyId, key);
                material.SetVector(WindId, new Vector4(_hand.Wind.x, _hand.Wind.y, now, still ? 0 : _hand.Gale));
                material.SetFloat(GlowId, still ? 1 : 1.12f + .22f * Mathf.Sin(now * 1.35f) + .07f * Mathf.Sin(now * 5.3f));
            }
        }

        /// <summary>Draws the live champion. Returns where the weapon's point lies in the picture, 0 to 1 from its lower left.</summary>
        internal Vector2 Portrait(RenderTexture target, float now, float act, bool still, bool plain = false)
        {
            _sitter.Pose(now, act, still, plain);
            Set(0, new Vector4(-.55f, .62f, -.62f), now, still);
            Look(target); Shoot(target);
            return _camera.WorldToViewportPoint(_sitter.Tip);
        }

        /// <summary>Paints the held pose in ink.</summary>
        internal void Paint(RenderTexture target)
        {
            _sitter.Pose(0, -1, true); _sitter.Snuff();
            Set(1, new Vector4(.85f, .55f, -.18f), 0, true);
            var values = RenderTexture.GetTemporary(target.width, target.height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear, 4);
            values.wrapMode = TextureWrapMode.Clamp;
            Look(target); Shoot(values);
            _painting.SetVectorArray(PalId, _hand.Palette);
            Vector2 flow = _hand.Flow.normalized;
            _painting.SetVector(FlowId, new Vector4(flow.x, flow.y, _hand.Drag)); _painting.SetVector(TonesId, _hand.Tones);
            var before = RenderTexture.active;
            Graphics.Blit(values, target, _painting, 0);
            RenderTexture.active = before; RenderTexture.ReleaseTemporary(values);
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
            foreach (var thing in new UnityEngine.Object[] { _root, _body, _tools, _painting }) SculptureCache.Free(thing);
        }
    }
}
