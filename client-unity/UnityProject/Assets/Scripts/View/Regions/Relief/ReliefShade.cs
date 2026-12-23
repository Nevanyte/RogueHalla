using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Roguehalla.Client
{
    /// <summary>The sun shadow of the assembled scenery. The graphics card draws every piece from above into a height
    /// picture, then sweeps it along the one sun ray. Runs when the map is built, a wall opens,
    /// a gate moves, or the sun turns because the player entered another region.</summary>
    public sealed partial class RegionRelief
    {
        /// <summary>Greatest height the picture can hold, in tiles.</summary>
        public const float ShadeTop = 8f;
        const int ShadeDetail = 8, ShadeLimit = 2048, TurnsPerSecond = 24;
        static readonly int IdModel = Shader.PropertyToID("_RhShadeModel"), IdView = Shader.PropertyToID("_RhShadeView"),
            IdMap = Shader.PropertyToID("_RhShadeMap"), IdStep = Shader.PropertyToID("_RhShadeStep"),
            IdHeights = Shader.PropertyToID("_RhShadeHeights"), IdHoles = Shader.PropertyToID("_RhShadeOpenings"),
            IdFrom = Shader.PropertyToID("_RhShadeFrom"), IdTexel = Shader.PropertyToID("_RhShadeTexel"), IdRect = Shader.PropertyToID("_RhShadeRect");

        struct Caster { internal MeshRenderer Renderer; internal MeshFilter Filter; internal bool Base; }
        readonly List<Caster> _casters = new List<Caster>();
        Material _shader;
        Mesh _sheet;
        RenderTexture _tall, _sun;
        RenderTextureFormat _heightFormat;
        Vector2 _ray = WorldSun.RayOf(WorldSun.HomeBearing, 1);
        bool _shadeStale, _partial;
        float _sinceTurn;

        /// <summary>Tiles the drawn shadow moves east and south for each tile of height.</summary>
        public Vector2 ShadeRay => _ray;

        /// <summary>Red is sun shadow on the ground, green the height the shadow reaches divided by <see cref="ShadeTop"/>,
        /// blue sky blocked near a foot, alpha the height of the scenery. Null when the card cannot draw it.</summary>
        public Texture SunShade => _sun;

        void Cast(string id, MeshRenderer renderer, MeshFilter filter)
        {
            // Flat washes, glows and light shafts are paint, not solid shapes.
            if (id.EndsWith("/Light", System.StringComparison.Ordinal) ||
                id.EndsWith("/Caldera", System.StringComparison.Ordinal) ||
                id.EndsWith("/MouthShade", System.StringComparison.Ordinal) ||
                id.IndexOf("/Pool", System.StringComparison.Ordinal) >= 0 ||
                id.IndexOf("/Interior", System.StringComparison.Ordinal) >= 0) return;
            _casters.Add(new Caster { Renderer = renderer, Filter = filter, Base = id == "Sanctum/Bases" });
        }

        void PrepareShade()
        {
            var shader = Resources.Load<Shader>("Relief/WorldShade");
            if (!shader || !shader.isSupported) return;
            _shader = Own(new Material(shader) { name = "Sun and scenery" });
            _sheet = Own(new Mesh { name = "Shade sheet" });
            _sheet.vertices = new[] { new Vector3(0, 0), new Vector3(1, 0), new Vector3(0, 1), new Vector3(1, 1) };
            _sheet.triangles = new[] { 0, 1, 2, 1, 3, 2 };
            int detail = Mathf.Max(1, Mathf.Min(ShadeDetail, ShadeLimit / Mathf.Max(_w, _h)));
            // Half floats keep the sweep exact. Eight bits still resolve a thirtieth of a tile.
            _heightFormat = SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.RHalf) &&
                SystemInfo.SupportsBlendingOnRenderTextureFormat(RenderTextureFormat.RHalf) ?
                RenderTextureFormat.RHalf : RenderTextureFormat.ARGB32;
            RenderTexture Picture(string label, RenderTextureFormat format) => Own(
                new RenderTexture(_w * detail, _h * detail, 0, format, RenderTextureReadWrite.Linear)
                { name = label, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, useMipMap = false });
            _tall = Picture("Scenery heights", _heightFormat);
            _sun = Picture("Sun shadow", RenderTextureFormat.ARGB32);
            DrawShade();
        }

        static Matrix4x4 FromAbove => GL.GetGPUProjectionMatrix(Matrix4x4.Ortho(0, 1, 0, 1, -1, 1), true);

        // The scenery changed: draw every piece again, then its shadow.
        void DrawShade()
        {
            _shadeStale = false;
            if (!_sun) return;
            var cb = new CommandBuffer { name = "Scenery from above" };
            var map = new Vector4(1f / _w, 1f / _h, 1f / ShadeTop, 0);
            cb.SetRenderTarget(_tall);
            cb.ClearRenderTarget(false, true, Color.clear);
            cb.SetGlobalMatrix(IdView, FromAbove);
            cb.SetGlobalTexture(IdHoles, _holes ? (Texture)_holes : Texture2D.blackTexture);
            var toMap = Root.transform.parent ? Root.transform.parent.worldToLocalMatrix : Matrix4x4.identity;
            foreach (var caster in _casters)
            {
                // A roof lifted to show a fighter still stands, so test the object and not the renderer.
                if (!caster.Renderer || !caster.Renderer.gameObject.activeInHierarchy && Root.activeInHierarchy) continue;
                // Pooled wall ends wait switched off until a breach needs them.
                if (!caster.Renderer.enabled && _sides.Contains(caster.Renderer)) continue;
                if (!caster.Filter.sharedMesh) continue;
                map.w = caster.Base ? 1 : 0;
                cb.SetGlobalVector(IdMap, map);
                cb.SetGlobalMatrix(IdModel, toMap * caster.Filter.transform.localToWorldMatrix);
                cb.DrawMesh(caster.Filter.sharedMesh, Matrix4x4.identity, _shader, 0, 0);
            }
            Graphics.ExecuteCommandBuffer(cb);
            cb.Release();
            SweepShade(new Rect(0, 0, _w, _h));
        }

        CommandBuffer _sweep;

        // Follow the sun ray through the heights inside this part of the map (in tiles).
        void SweepShade(Rect view)
        {
            var whole = new Rect(0, 0, _w, _h);
            // What throws a shadow into the view may stand outside it, towards the sun.
            var reach = Rect.MinMaxRect(Mathf.Max(0, view.xMin - ShadeTop * Mathf.Max(0, _ray.x) - 1), Mathf.Max(0, view.yMin - ShadeTop * Mathf.Max(0, _ray.y) - 1),
                Mathf.Min(_w, view.xMax + 1), Mathf.Min(_h, view.yMax + 1));
            view = Rect.MinMaxRect(Mathf.Max(0, view.xMin), Mathf.Max(0, view.yMin), Mathf.Min(_w, view.xMax), Mathf.Min(_h, view.yMax));
            if (view.width <= 0 || view.height <= 0) return;
            var size = new RenderTextureDescriptor(_sun.width, _sun.height, _heightFormat, 0) { sRGB = false };
            var from = RenderTexture.GetTemporary(size);
            var to = RenderTexture.GetTemporary(size);
            from.filterMode = to.filterMode = FilterMode.Bilinear;
            from.wrapMode = to.wrapMode = TextureWrapMode.Clamp;
            var cb = _sweep ??= new CommandBuffer { name = "Sun shadow of the scenery" }; cb.Clear();
            cb.SetGlobalMatrix(IdView, FromAbove);
            cb.SetGlobalVector(IdMap, new Vector4(1f / _w, 1f / _h, 1f / ShadeTop, 0));
            cb.SetGlobalVector(IdTexel, new Vector4(1f / _sun.width, 1f / _sun.height, 0, 0));
            void Window(Rect part) => cb.SetGlobalVector(IdRect, new Vector4(part.x / _w, part.y / _h, part.width / _w, part.height / _h));
            void Draw(Texture source, RenderTexture target, int pass, float height, bool clear)
            {
                cb.SetGlobalTexture(IdFrom, source);
                cb.SetGlobalVector(IdStep, new Vector4(_ray.x * height / _w, _ray.y * height / _h, height / ShadeTop, 0));
                cb.SetRenderTarget(target);
                if (clear) cb.ClearRenderTarget(false, true, Color.clear);
                cb.DrawMesh(_sheet, Matrix4x4.identity, _shader, 0, pass);
            }
            // One step moves a texel along the longer axis of the ray.
            float drop = (float)_w / _sun.width / Mathf.Max(.2f, Mathf.Max(Mathf.Abs(_ray.x), Mathf.Abs(_ray.y)));
            bool part = view != whole;
            Window(reach);
            Draw(_tall, from, 1, drop, part);
            for (float height = drop; height < ShadeTop; height *= 2)
            {
                Draw(from, to, 2, height, part);
                var swap = from; from = to; to = swap;
            }
            Window(view);
            cb.SetGlobalTexture(IdHeights, _tall);
            Draw(from, _sun, 3, 0, false);
            Graphics.ExecuteCommandBuffer(cb);
            RenderTexture.ReleaseTemporary(from);
            RenderTexture.ReleaseTemporary(to);
        }

        /// <summary>Turns the shadows to the sun. While the sun moves only the part in view follows, at most
        /// <see cref="TurnsPerSecond"/> times a second; the rest of the map catches up when the sun rests.</summary>
        public void AimSun(Vector2 ray, float x, float y, float halfWidth, float halfHeight, float dt)
        {
            if (!_sun) return;
            _sinceTurn += Mathf.Max(0, dt);
            float moved = (ray - _ray).magnitude;
            if (moved < .004f)
            {
                if (!_partial || _sinceTurn < .25f) return;
                _partial = false;
                SweepShade(new Rect(0, 0, _w, _h));
                return;
            }
            if (_sinceTurn * TurnsPerSecond < 1) return;
            _sinceTurn = 0;
            _ray = ray;
            _partial = true;
            const float margin = 3;
            SweepShade(new Rect(x - halfWidth - margin, y - halfHeight - margin, 2 * (halfWidth + margin), 2 * (halfHeight + margin)));
        }

        // A lost graphics context empties render textures without telling anyone.
        void KeepShade()
        {
            if (_sun && (_shadeStale || !_sun.IsCreated() || !_tall.IsCreated())) DrawShade();
        }
    }
}
