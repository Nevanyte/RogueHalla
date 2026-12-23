using System;
using System.Collections.Generic;
using Roguehalla.Net.Protocol;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Roguehalla.Client
{
    /// <summary>Presentation only. Fits painted 3D architecture, walls and a sparse
    /// understory to the delivered room. This never adds physics or changes tiles.</summary>
    public sealed partial class RegionRelief : IDisposable
    {
        public GameObject Root { get; private set; }
        public int RendererCount { get; private set; }
        public int Anchors { get; private set; }
        public int Structures { get; private set; }
        public int WallCount { get; private set; }
        public int Bushes { get; private set; }
        public int DressCount { get; private set; }
        public int Unresolved { get; private set; }
        public int AuthoredWalls { get; private set; }
        public int ArenaPillars { get; private set; }
        public bool HasArena { get; private set; }
        public bool IsLocked { get; private set; }

        readonly List<Object> _owned = new List<Object>();
        readonly List<Roof> _roofs = new List<Roof>();
        readonly List<Transform> _leaves = new List<Transform>();
        readonly List<Vector3> _opened = new List<Vector3>();
        readonly List<Vector3> _closed = new List<Vector3>();
        readonly List<GameObject> _lockedGates = new List<GameObject>();
        readonly List<GameObject> _openGates = new List<GameObject>();
        readonly HashSet<int> _gateCells = new HashSet<int>();

        MapBlob _map;
        Material _stone, _outlet;
        Texture2D _clear;
        byte[] _people, _shade;
        byte[] _terrain;
        bool[] _fitted, _site;
        int _w, _h;
        bool _changed;
        const int Detail = 3;

        sealed class Roof
        {
            internal Profile Shape;
            internal readonly List<MeshRenderer> Parts = new List<MeshRenderer>();
            internal readonly List<MeshRenderer> Inside = new List<MeshRenderer>();
            internal bool Reveal;
            internal float Opacity = 1;
            internal readonly MaterialPropertyBlock Settings = new MaterialPropertyBlock();
        }

        T Own<T>(T value) where T : Object { _owned.Add(value); return value; }

        public static RegionRelief Create(Transform parent, MapBlob map, RegionGround ground,
            TempleLayout temple = null)
        {
            var world = new RegionRelief();
            try
            {
                world.Assemble(parent, map, ground, temple);
                return world;
            }
            catch
            {
                world.Dispose();
                throw;
            }
        }

        void Assemble(Transform parent, MapBlob map, RegionGround ground, TempleLayout temple)
        {
            _map = map;
            _w = map.W;
            _h = map.H;
            _terrain = RegionMap.EffectiveTerrain(map);
            _fitted = new bool[_w * _h];
            _site = new bool[_fitted.Length];
            Root = new GameObject("Painted structures");
            Root.transform.SetParent(parent, false);
            var shader = Resources.Load<Shader>("Relief/Stone");
            if (!shader || !shader.isSupported) throw new InvalidOperationException("Relief shader unavailable");
            _stone = Own(new Material(shader) { name = "Cut stone, bark and cloth" });
            _stone.SetTexture("_Paint", ground.Material.GetTexture("_Paint"));
            _stone.SetTexture("_RhLiquidFlow", ground.Material.GetTexture("_RhLiquidFlow"));
            _stone.SetVector("_RhLiquidInvSize", ground.Material.GetVector("_RhLiquidInvSize"));
            _stone.SetVector("_MapSize", new Vector4(1f / _w, 1f / _h, _w, _h));
            _clear = Field("Actor clearings");
            _people = new byte[Detail * Detail * _w * _h];
            _shade = new byte[_people.Length];
            UpdateField(_clear, _people);
            _stone.SetTexture("_People", _clear);
            ReadLibrary();
            var sites = Layout(map);
            foreach (var site in sites) FitLandmark(site);
            FitArena();
            ReserveGates();
            Masonry(temple);
            PrepareAmbienceBorders();
            Dress(sites);
            PaintSand(sites);
            DressAmbienceBorders(temple);
            _approaches = null;
            PrepareChanges(ground);
            MarkFooting(map);
            if (_outlet)
            {
                // Bind the same opening, character and floor textures after all have been created.
                _outlet.CopyPropertiesFromMaterial(_stone);
                _outlet.SetFloat("_LipSource", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                _outlet.SetFloat("_LipTarget", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            }
            PrepareShade();
            CloseLibrary();
            var contacts = Field("Contact wash");
            UpdateField(contacts, _shade);
            ground.Material.SetTexture("_Contact", contacts);
            _shade = null;
            _terrain = null;
            _fitted = _site = null;
            _map = null;
        }

        Texture2D Field(string label)
        {
            var tex = Own(new Texture2D(_w * Detail, _h * Detail, TextureFormat.R8, false, true));
            tex.name = label;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            return tex;
        }

        static void UpdateField(Texture2D tex, byte[] pixels)
        {
            tex.SetPixelData(pixels, 0);
            tex.Apply(false, false);
        }

        void Stamp(byte[] pixels, float x, float y, float width, float height, float strength)
        {
            int rw = _w * Detail, rh = _h * Detail;
            int x0 = Mathf.Max(0, Mathf.FloorToInt((x - width) * Detail));
            int y0 = Mathf.Max(0, Mathf.FloorToInt((y - height) * Detail));
            int x1 = Mathf.Min(rw, Mathf.CeilToInt((x + width) * Detail));
            int y1 = Mathf.Min(rh, Mathf.CeilToInt((y + height) * Detail));
            for (int j = y0; j < y1; j++)
            for (int i = x0; i < x1; i++)
            {
                float dx = ((i + .5f) / Detail - x) / width;
                float dy = ((j + .5f) / Detail - y) / height;
                float d = Mathf.Clamp01((1 - dx * dx - dy * dy) * strength);
                int index = j * rw + i;
                byte v = (byte)(d * 255);
                if (v > pixels[index]) pixels[index] = v;
            }
        }

        // Call only for figures actually presented to this viewer. Unlike a fixed-size
        // uniform array, the clearings still work when many fighters overlap on screen.
        public void NoteActor(Vector3 foot)
        {
            NoteAmbienceActor(foot);
            _behind.Add(foot);
            float y = -foot.y / ArenaView.GroundSquash;
            foreach (var roof in _roofs)
                if (roof.Shape.Covers(foot.x, y)) roof.Reveal = true;
            Stamp(_people, foot.x, y - .86f, 1.71f, 2.18f, 1.42f);
            _changed = true;
        }

        bool _previous;
        public void Tick(float dt)
        {
            if (_changed || _previous)
            {
                UpdateField(_clear, _people);
                Array.Clear(_people, 0, _people.Length);
                _previous = _changed;
                _changed = false;
            }
            foreach (var roof in _roofs)
            {
                float opacity = Mathf.MoveTowards(roof.Opacity, roof.Reveal ? 0 : 1,
                    Mathf.Max(0, dt) * (roof.Reveal ? 8 : 3.5f));
                roof.Reveal = false;
                if (Mathf.Approximately(opacity, roof.Opacity)) continue;
                roof.Opacity = opacity;
                foreach (var r in roof.Parts) if (opacity > 0 && opacity < 1) _fading.Add(r); else _fading.Remove(r);
                roof.Settings.SetFloat("_Coverage", opacity);
                foreach (var r in roof.Parts)
                {
                    r.enabled = opacity > 0;
                    if (r.enabled) r.SetPropertyBlock(roof.Settings);
                }
                foreach (var r in roof.Inside) r.enabled = opacity < .98f;
            }
            KeepShade();
            TickAmbience(dt, AtmosphereQuality.ReducedMotion);
            Glaze(); // after the moving parts have their places
        }

        void FitLandmark(Site site)
        {
            if (!_groups.TryGetValue(site.Name, out var pieces)) return;
            ReserveDoors(site);
            if (site.IsAnchor) Anchors++;
            else Structures++;
            int turn = site.Turn;
            float cx = site.X + .5f * site.Width;
            float cy = site.Y + .5f * site.Height;
            Quaternion bearing = Direction(turn);
            var size = new Vector3((turn & 4) == 0 ? 1 : -1, 1, 1);
            Vector3 centre = site.IsAnchor ? Vector3.zero :
                new Vector3(.5f * site.Fit.Model.Width, 0, .5f * site.Fit.Model.Height);
            var offset = bearing * Vector3.Scale(centre, size);
            var foot = Foot(cx - offset.x, cy - offset.z);

            var roof = new Roof();
            foreach (var part in pieces)
            {
                if (_map.TerrainMode == MapBlob.GroundTerrainOff &&
                    (part.Id.StartsWith("Warren/Pool", StringComparison.Ordinal) ||
                    part.Id == "Sanctum/Light")) continue;
                if (part.Id == "Rime/MouthShade")
                {
                    PaintThreshold(part, foot, bearing, size);
                    continue;
                }
                var material = _stone;
                if (part.Id == "Scorch/Caldera" || part.Id == "Scorch/Light")
                {
                    if (!_outlet) _outlet = Own(new Material(_stone) { name = "Molten edge" });
                    material = _outlet;
                }
                var renderer = Show(Template(part), foot, bearing, size, material);
                if (part.Id == "Sanctum/Bases")
                {
                    var settings = new MaterialPropertyBlock();
                    renderer.GetPropertyBlock(settings);
                    settings.SetFloat("_TempleBase", 1f);
                    renderer.SetPropertyBlock(settings);
                }
                if (part.Id.StartsWith("Sanctum/Pier_", StringComparison.Ordinal) ||
                    part.Id.StartsWith("Sanctum/Shrine_WallBase_", StringComparison.Ordinal))
                {
                    var cap = new Roof();
                    Include(cap, site, part, renderer, foot, bearing, size);
                    _roofs.Add(cap);
                }
                if (part.Id.StartsWith("Warren/Interior", StringComparison.Ordinal))
                {
                    renderer.enabled = false;
                    roof.Inside.Add(renderer);
                }
                if (part.Id.IndexOf("/Cover", StringComparison.Ordinal) >= 0 || HidesRoom(part.Id, bearing, size))
                    Include(roof, site, part, renderer, foot, bearing, size);
            }
            if (roof.Parts.Count > 0) _roofs.Add(roof);

            for (int j = 0, n = 0; j < site.Height; j++)
            for (int i = 0; i < site.Width; i++, n++)
            {
                if (site.Fit.Pattern[n] == '_') continue;
                int x = site.X + i, y = site.Y + j;
                _site[x + y * _w] = true;
                ReplaceCell(x, y);
            }
        }

        // The church walls stand six tiles high, so the one between the camera and the room would hide five tiles of its
        // floor. That wall goes with the roof; its foot belongs to Gallows/Vestry and stays.
        static bool HidesRoom(string id, Quaternion bearing, Vector3 size)
        {
            Vector3 outward;
            switch (id)
            {
                case "Gallows/SideFront": outward = Vector3.forward; break;
                case "Gallows/SideRear":
                case "Gallows/LastRecord": outward = Vector3.back; break;
                case "Gallows/SideEast": outward = Vector3.right; break;
                case "Gallows/SideWest": outward = Vector3.left; break;
                default: return false;
            }
            return (bearing * Vector3.Scale(outward, size)).z > .5f;
        }

        void ReplaceCell(int x, int y)
        {
            int i = y * _w + x;
            if (_map.Tiles[i] == MapBlob.Floor || _fitted[i]) return;
            AuthoredWalls++;
            _fitted[i] = true;
            Stamp(_shade, x + .63f, y + .59f, 1.38f, 1.25f, .9f);
        }

        public void Dispose()
        {
            DetachAmbience();
            if (Root) RegionUtil.Kill(Root);
            foreach (var resource in _owned)
                if (resource) RegionUtil.Kill(resource);
            _owned.Clear();
            _groups.Clear();
            _book.Clear();
            _roofs.Clear();
            _casters.Clear();
            foreach (var patch in _rocks) if (patch.Mesh) RegionUtil.Kill(patch.Mesh);
            _rocks.Clear();
            _sweep?.Release(); _sweep = null;
            _sun = _tall = null;
            _reveals.Clear();
            _sides.Clear();
            _naturalStyle = _naturalRank = null;
            _naturalCore = null;
            _original = null;
            _cut = null;
            _leaves.Clear();
            _openGates.Clear();
            _lockedGates.Clear();
            _people = _raw = _shade = _terrain = _surface = null;
            _footing = null;
            Root = null;
        }
    }
}
