using System;
using System.Collections.Generic;
using Roguehalla.Net;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace Roguehalla.Client
{
    /// <summary>Local, still fitting study. Only the caller's validated equipped look is painted.</summary>
    internal sealed class WardrobeFittingView : IDisposable
    {
        const int Layer = 30; // Same isolated manual-camera layer as HallStage.
        static readonly string[] Houses = { "Eldra", "Varr", "Moss", "Torven", "Solvi" };
        static readonly WeaponId[] Tools = { WeaponId.Sword, WeaponId.Bow, WeaponId.Wand,
            WeaponId.Shield, WeaponId.Axe, WeaponId.Fists };
        readonly RectTransform _panel;
        readonly RawImage _image;
        readonly TMP_Text _caption;
        GameObject _stage;
        Camera _camera;
        RenderTexture _target;
        SculptureCache _cache;
        SculptedActor _actor;
        WardrobeLook _look;
        readonly FittingPaper _paper;
        readonly RectTransform[] _actions = new RectTransform[3];
        readonly Image _rule;
        int _house, _tool, _turn;
        bool _disposed;

        internal WardrobeFittingView(RectTransform parent)
        {
            _panel = MythicUi.Panel(parent, "Equipped fitting", new Vector2(.025f, .09f),
                new Vector2(.975f, .675f), ShowcasePalette.Panel, true);
            _panel.gameObject.SetActive(false);
            var frame = MythicUi.Rect(_panel, "Fitting frame", new Vector2(.012f, .022f), new Vector2(.666f, .978f));
            _paper = frame.gameObject.AddComponent<FittingPaper>();
            _paper.raycastTarget = false;
            var picture = MythicUi.Rect(frame, "Fitting figure", Vector2.zero, Vector2.one);
            var fit = picture.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fit.aspectRatio = 4f / 3f;
            _image = picture.gameObject.AddComponent<RawImage>();
            _image.raycastTarget = false;
            HubPaint.Edge(frame, .54f);
            _caption = MythicUi.Text(_panel, "Fitting caption", "", new Vector2(.674f, .688f),
                new Vector2(.996f, .964f), 20, ShowcasePalette.Gold, TextAlignmentOptions.Center);
            _caption.fontStyle = FontStyles.Bold;
            _rule = MythicUi.Rule(_panel, "Fitting rule", new Vector2(.754f, .68f), new Vector2(.913f, .685f));
            void Option(int index, string id, string label, UnityEngine.Events.UnityAction action)
            {
                float y = .47f - .2f * index;
                var button = MythicUi.Button(_panel, id, label, new Vector2(.69f, y),
                    new Vector2(.976f, y + .165f), action, MythicUi.ButtonStyle.Secondary, 14);
                HubPaint.Control(button);
                _actions[index] = (RectTransform)button.transform;
            }
            Option(0, "Fitting house", "NEXT HERO", () => { _house = (_house + 1) % Houses.Length; Draw(); });
            Option(1, "Fitting tool", "NEXT WEAPON", () => { _tool = (_tool + 1) % Tools.Length; Draw(); });
            Option(2, "Fitting turn", "TURN", () => { _turn = (_turn + 1) % 4; Draw(); });
        }

        internal bool Visible => !_disposed && _panel && _panel.gameObject.activeSelf;

        internal void Open(WardrobeLook look)
        {
            if (_disposed || look == null) return;
            _look = look;
            _panel.gameObject.SetActive(true);
            Draw();
        }

        internal void Refresh(WardrobeLook look)
        {
            if (!Visible) return;
            if (look == null) { Close(); return; }
            if (ReferenceEquals(_look, look)) return;
            _look = look;
            Draw();
        }

        internal void Close()
        {
            if (_disposed) return;
            _look = null;
            if (_panel) _panel.gameObject.SetActive(false);
            ReleaseStage();
        }

        void StartStage()
        {
            if (_stage) return;
            _stage = new GameObject("Wardrobe fitting studio") { hideFlags = HideFlags.DontSave, layer = Layer };
            _stage.SetActive(false);
            _cache = new SculptureCache(_stage.transform);
            var eye = new GameObject("Fitting lens");
            eye.transform.SetParent(_stage.transform, false);
            eye.transform.localPosition = new Vector3(0, 0, -15);
            _camera = eye.AddComponent<Camera>();
            _camera.enabled = false;
            _camera.orthographic = true;
            _camera.orthographicSize = 1.65f;
            _camera.aspect = 4f / 3f;
            _camera.nearClipPlane = .5f;
            _camera.farClipPlane = 64f;
            _camera.cullingMask = 1 << Layer;
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = Color.clear;
            _camera.allowHDR = false;
            _camera.allowMSAA = false;
            _camera.useOcclusionCulling = false;
            _target = new RenderTexture(768, 576, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB)
                { name = "Equipped fitting", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            _camera.targetTexture = _target;
            _image.texture = _target;
        }

        static void SetLayer(Transform root)
        {
            root.gameObject.layer = Layer;
            for (int i = 0; i < root.childCount; i++) SetLayer(root.GetChild(i));
        }

        readonly List<Renderer> _surfaces = new List<Renderer>();
        readonly List<Vector3> _points = new List<Vector3>();
        Mesh _pose;

        // Reframe only on a manual change. A bind-pose box would lose the axe tip or the halo.
        void FramePose()
        {
            if (!_pose) _pose = new Mesh { name = "Dressing room silhouette", hideFlags = HideFlags.DontSave };
            var lo = new Vector2(100, 100);
            var hi = -lo;
            _actor.Root.GetComponentsInChildren(false, _surfaces);
            foreach (var surface in _surfaces)
            {
                if (!surface.enabled) continue;
                Mesh mesh = null;
                if (surface is SkinnedMeshRenderer skin)
                {
                    skin.BakeMesh(_pose, false);
                    mesh = _pose;
                }
                else if (surface is MeshRenderer && surface.TryGetComponent<MeshFilter>(out var filter))
                    mesh = filter.sharedMesh;
                if (!mesh) continue;
                var matrix = _stage.transform.worldToLocalMatrix * surface.transform.localToWorldMatrix;
                if (mesh.isReadable) mesh.GetVertices(_points);
                else
                {
                    // The held tool has already released its CPU buffer. Enclose its oriented bounds.
                    var bounds = mesh.bounds;
                    _points.Clear();
                    for (int i = 0; i < 8; i++)
                    {
                        var extent = bounds.extents;
                        _points.Add(bounds.center + new Vector3((i & 1) == 0 ? extent.x : -extent.x,
                            (i & 2) == 0 ? extent.y : -extent.y, (i & 4) == 0 ? extent.z : -extent.z));
                    }
                }
                foreach (var p in _points)
                {
                    Vector2 v = matrix.MultiplyPoint3x4(p);
                    lo = Vector2.Min(lo, v);
                    hi = Vector2.Max(hi, v);
                }
            }
            _surfaces.Clear();
            var size = hi - lo;
            if (size.y <= .01f || size.x <= .01f) throw new InvalidOperationException("Empty fitting silhouette.");
            var half = Mathf.Max(size.y, size.x / _camera.aspect) * .60f;
            var centre = (lo + hi) * .5f;
            _camera.orthographicSize = half;
            _camera.transform.localPosition = new Vector3(centre.x, centre.y - .025f * half, -15);
            _paper.Plant(_camera.WorldToViewportPoint(_actor.Root.position).x);
        }

        internal void Reflow()
        {
            if (!Visible) return;
            var r = _panel.rect;
            bool tall = r.width < r.height * 1.23f;
            var frame = _paper.rectTransform;
            frame.anchorMin = tall ? new Vector2(.018f, .296f) : new Vector2(.012f, .022f);
            frame.anchorMax = tall ? new Vector2(.982f, .982f) : new Vector2(.666f, .978f);
            _caption.rectTransform.anchorMin = tall ? new Vector2(.026f, .173f) : new Vector2(.674f, .688f);
            _caption.rectTransform.anchorMax = tall ? new Vector2(.974f, .282f) : new Vector2(.996f, .964f);
            _rule.gameObject.SetActive(!tall);
            for (int i = 0; i < _actions.Length; i++)
            {
                float x = .02f + .325f * i;
                float y = .47f - .20f * i;
                _actions[i].anchorMin = tall ? new Vector2(x, .028f) : new Vector2(.69f, y);
                _actions[i].anchorMax = tall ? new Vector2(x + .31f, .164f) : new Vector2(.976f, y + .165f);
            }
            _caption.text = Houses[_house] + (tall ? "   ·   " : "\n") + Tools[_tool];
        }

        void Draw()
        {
            if (!Visible || _look == null) return;
            _paper.House(_house);
            Reflow();
            try
            {
                StartStage();
                string key = SculptureCache.Key(ActorKind.Player, (FactionId)_house, null, null);
                if (_actor == null || _actor.Key != key)
                {
                    if (_actor != null) _cache.Rest(_actor);
                    _actor = _cache.Take(_stage.transform, key, true);
                    if (_actor == null) throw new InvalidOperationException("Fitting figure unavailable.");
                    SetLayer(_actor.Root);
                }
                _actor.Root.localRotation = Quaternion.Euler(21f, 0, 0);
                _actor.Equip(Tools[_tool]);
                _actor.Dress(_look);
                // The frozen guard uses the same registered grip and shader as the live actor.
                _actor.Present(0, Mathf.PI * (.455f + _turn * .5f), Tools[_tool], false, false, true,
                    4, 1, 1, Color.white, 0, -1);
                if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return;
                var previous = RenderTexture.active;
                try
                {
                    if (!_target.IsCreated() && !_target.Create()) throw new InvalidOperationException("Fitting target unavailable.");
                    _stage.SetActive(true);
                    FramePose();
                    _camera.Render();
                }
                finally
                {
                    _stage.SetActive(false);
                    RenderTexture.active = previous;
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("Wardrobe fitting unavailable: " + ex.Message);
                ReleaseStage();
                _caption.text = "Preview\nunavailable";
            }
        }

        void ReleaseStage()
        {
            _actor = null;
            _surfaces.Clear();
            _points.Clear();
            if (_pose) SculptureCache.Free(_pose);
            _pose = null;
            _cache?.Dispose();
            _cache = null;
            if (_camera) _camera.targetTexture = null;
            if (_image) _image.texture = null;
            if (_target) { _target.Release(); SculptureCache.Free(_target); }
            _target = null;
            if (_stage) SculptureCache.Free(_stage);
            _stage = null;
            _camera = null;
        }

        public void Dispose()
        {
            if (_disposed) return;
            Close();
            _disposed = true;
            if (_panel) SculptureCache.Free(_panel.gameObject);
        }
    }
}
