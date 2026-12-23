// Public region lookup for other systems (lighting, particles, music). Reads the public per-tile region plane delivered in the
// map; absent planes mean "unknown" and every query answers RegionId.None. Never feeds gameplay.
//
//   ArenaView.RegionAt(worldPos)        region id at a Unity world position (ArenaView.WorldPoint space)
//   ArenaView.LocalRegion               region under the local player (debounced)
//   ArenaView.LocalRegionChanged        event (previous, current), raised on the main thread from ArenaView.Present
using System;
using UnityEngine;
using Roguehalla.Net.Protocol;

namespace Roguehalla.Client
{
    /// <summary>Region and terrain lookup by tile for the map, with a debounced <c>LocalRegionChanged</c> event for the player's region.</summary>
    public sealed class RegionMap
    {
        /// <summary>A new region must hold under the player for this long before <see cref="LocalRegionChanged"/> fires, so a ragged border never flickers.</summary>
        public const float ConfirmSeconds = .25f;
        byte[] _regions, _terrain; int _w, _h;
        RegionId _local = RegionId.None, _pending = RegionId.None; float _pendingSince;
        public bool HasRegions { get { return _regions != null; } }
        public bool HasTerrain { get { return _terrain != null; } }
        public int Width { get { return _w; } }
        public int Height { get { return _h; } }
        public RegionId LocalRegion { get { return _local; } }
        public event Action<RegionId, RegionId> LocalRegionChanged;

        public void Load(MapBlob map)
        {
            _w = map.W; _h = map.H; _regions = map.Regions; _terrain = EffectiveTerrain(map);
            if (_regions != null && _regions.Length != _w * _h) _regions = null;
            if (_terrain != null && _terrain.Length != _w * _h) _terrain = null;
        }

        /// <summary>
        /// The terrain plane as the room actually uses it. MapBlob.TerrainMode is the room's terrain-effect mode (Rust terrain::Mode): Off = no
        /// terrain surface has any effect, Map = effects on (a faction ignores the surface of its own region), All = effects on for everyone.
        /// Kinds 4 ember, 5 bog, 6 ice and 7 light are pure surface effects, so with the mode Off they are not drawn as the hazard or
        /// surface they would be (the region's plain ground shows instead). Kinds 1 lava, 2 fence and 3 crevasse sit on wall or low tiles and
        /// are collision geometry whatever the mode, so they stay.
        /// </summary>
        public static byte[] EffectiveTerrain(MapBlob map)
        {
            if (map == null || map.Terrain == null || map.TerrainMode != MapBlob.GroundTerrainOff) return map != null ? map.Terrain : null;
            byte[] copy = null; var t = map.Terrain;
            for (int i = 0; i < t.Length; i++)
                if (t[i] >= (byte)TerrainKind.Ember && t[i] <= (byte)TerrainKind.Light) { if (copy == null) copy = (byte[])t.Clone(); copy[i] = 0; }
            return copy ?? t;
        }

        /// <summary>
        /// Region to draw a tile in. The rim of the map belongs to no region, or keeps a stray one, so it is drawn as the land beside it.
        /// </summary>
        public static byte Inland(byte[] regions, int w, int h, int x, int y)
        {
            byte own = regions[y * w + x];
            if (x > 0 && y > 0 && x < w - 1 && y < h - 1) return own;
            for (int step = 1; step < 5 && step * 2 < Mathf.Min(w, h); step++)
            {
                byte next = regions[Mathf.Clamp(y, step, h - 1 - step) * w + Mathf.Clamp(x, step, w - 1 - step)];
                if (next != (byte)RegionId.None && next != (byte)RegionId.Coliseum) return next;
            }
            return own;
        }

        /// <summary>A copy of the region plane with its rim drawn as the land beside it.</summary>
        public static byte[] WithRim(byte[] regions, int w, int h)
        {
            var drawn = (byte[])regions.Clone();
            for (int x = 0; x < w; x++) { drawn[x] = Inland(regions, w, h, x, 0); drawn[(h - 1) * w + x] = Inland(regions, w, h, x, h - 1); }
            for (int y = 0; y < h; y++) { drawn[y * w] = Inland(regions, w, h, 0, y); drawn[y * w + w - 1] = Inland(regions, w, h, w - 1, y); }
            return drawn;
        }

        public RegionId RegionAtTile(int tx, int ty)
        {
            if (_regions == null || (uint)tx >= (uint)_w || (uint)ty >= (uint)_h) return RegionId.None;
            byte v = _regions[ty * _w + tx]; return v <= (byte)RegionId.Coliseum ? (RegionId)v : RegionId.None;
        }
        public TerrainKind TerrainAtTile(int tx, int ty)
        {
            if (_terrain == null || (uint)tx >= (uint)_w || (uint)ty >= (uint)_h) return TerrainKind.None;
            byte v = _terrain[ty * _w + tx]; return v <= (byte)TerrainKind.Light ? (TerrainKind)v : TerrainKind.None;
        }
        /// <summary>Region at a server-space position (32 units per tile, as in snapshots).</summary>
        public RegionId RegionAtServer(float sx, float sy) { return RegionAtTile(Mathf.FloorToInt(sx / 32f), Mathf.FloorToInt(sy / 32f)); }
        public TerrainKind TerrainAtServer(float sx, float sy) { return TerrainAtTile(Mathf.FloorToInt(sx / 32f), Mathf.FloorToInt(sy / 32f)); }
        /// <summary>Region at a Unity world position (the space ArenaView.WorldPoint returns).</summary>
        public RegionId RegionAt(Vector2 world)
        {
            float tx = world.x, ty = -world.y / ArenaView.GroundSquash;
            return RegionAtTile(Mathf.FloorToInt(tx), Mathf.FloorToInt(ty));
        }
        public RegionId RegionAt(Vector3 world) { return RegionAt(new Vector2(world.x, world.y)); }

        /// <summary>Feeds the local player's drawn server position; <paramref name="now"/> is unscaled seconds. Tiles with no region (outer border) are ignored.</summary>
        public void UpdateLocal(float serverX, float serverY, float now)
        {
            if (_regions == null) return;
            var at = RegionAtServer(serverX, serverY);
            if (at == RegionId.None || at == _local) { _pending = _local; return; }
            if (_local == RegionId.None) { Commit(at); return; }          // first fix: no debounce
            if (at != _pending) { _pending = at; _pendingSince = now; return; }
            if (now - _pendingSince >= ConfirmSeconds) Commit(at);
        }

        /// <summary>Immediate change (teleport, respawn, tests).</summary>
        public void SnapLocal(float serverX, float serverY)
        {
            var at = RegionAtServer(serverX, serverY);
            if (at != RegionId.None && at != _local) Commit(at);
        }
        void Commit(RegionId at)
        {
            var previous = _local; _local = at; _pending = at;
            var handler = LocalRegionChanged; if (handler != null) handler(previous, at);
        }
    }
}
