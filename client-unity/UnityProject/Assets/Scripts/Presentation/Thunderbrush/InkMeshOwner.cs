using UnityEngine;
using UnityEngine.Rendering;

namespace Roguehalla.Client
{
    /// <summary>Release native resources even when an arena's parent is destroyed during a scene change.</summary>
    [DisallowMultipleComponent]
    public sealed class InkMeshOwner : MonoBehaviour
    {
        public Mesh Batch { get; private set; }
        Material _ink;
        MeshRenderer _renderer;

        internal void Init(bool spatial, int order)
        {
            Batch = new Mesh { name = "Brush drawing", hideFlags = HideFlags.DontSave };
            Batch.MarkDynamic();
            gameObject.AddComponent<MeshFilter>().sharedMesh = Batch;
            _renderer = gameObject.AddComponent<MeshRenderer>();
            _renderer.shadowCastingMode = ShadowCastingMode.Off;
            _renderer.receiveShadows = false;
            _renderer.lightProbeUsage = LightProbeUsage.Off;
            _renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            _renderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            _renderer.sortingOrder = order;
            _ink = new Material(Resources.Load<Shader>("Shaders/RhThunderbrush")) { hideFlags = HideFlags.DontSave };
            _ink.SetFloat("_ZTest", (float)(spatial ? CompareFunction.LessEqual : CompareFunction.Always));
            // The optional 3D cast writes bit 2. Keep its silhouettes open through tall, airborne strokes.
            _ink.SetFloat("_HeroTest", (float)(spatial ? CompareFunction.NotEqual : CompareFunction.Always));
            _renderer.sharedMaterial = _ink;
        }

        internal Bounds Envelope => _renderer.bounds;
        internal void Sort(int order)
        {
            if (_renderer.sortingOrder != order) _renderer.sortingOrder = order;
        }

        internal void Hide() { _renderer.enabled = false; }
        internal void Show() { _renderer.enabled = true; }

        internal static void Release(Object obj)
        {
            if (!obj) return;
            if (Application.isPlaying) Destroy(obj);
            else DestroyImmediate(obj);
        }

        void OnDestroy()
        {
            Release(Batch);
            Release(_ink);
        }
    }
}
