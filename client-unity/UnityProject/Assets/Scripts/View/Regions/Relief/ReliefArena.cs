using System;
using Roguehalla.Net.Protocol;
using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Fits arena geometry to gate coordinates and switches the leaves on the delivered lock state.</summary>
    public sealed partial class RegionRelief
    {
        static readonly int[] PillarCuts =
        {
            0, 1, 18, 19, 2, 3, 16, 17, 4, 6, 13, 15, 5, 8, 11, 14, 7, 9, 10, 12
        };

        bool ArenaMatches(MapColiseum arena, string[] pattern)
        {
            if (arena.Gates == null || arena.Gates.Length != 4 || arena.W != pattern.Length ||
                arena.H != pattern.Length || arena.X + arena.W > _w || arena.Y + arena.H > _h) return false;
            int sides = 0;
            foreach (var gate in arena.Gates)
            {
                if (gate.Side >= 4 || gate.Tiles.Length != 4) return false;
                sides |= 1 << gate.Side;
                foreach (var tile in gate.Tiles)
                {
                    int x = tile.X - arena.X, y = tile.Y - arena.Y;
                    if (x < 0 || x >= arena.W || y < 0 || y >= arena.H || pattern[y][x] != '+') return false;
                    if (!_gateCells.Add(tile.Y * _w + tile.X)) return false;
                }
            }
            if (sides != 15) return false;
            for (int y = 0; y < arena.H; y++)
            for (int x = 0; x < arena.W; x++)
            {
                int i = (arena.Y + y) * _w + arena.X + x;
                char cell = pattern[y][x];
                if (cell == '#' && _map.Tiles[i] != MapBlob.Wall) return false;
                if (cell == '+' && !_gateCells.Contains(i)) return false;
            }
            return true;
        }

        void FitArena()
        {
            var a = _map.Coliseum;
            if (a == null) return;
            bool large = a.W == GrandArena.Length;
            string key = large ? "Grand" : "Coliseum";
            var pattern = large ? GrandArena : SmallArena;
            if (!_groups.TryGetValue(key, out var library) || !ArenaMatches(a, pattern))
            {
                _gateCells.Clear();
                return;
            }
            var centre = Foot(a.X + a.W * .5f, a.Y + a.H * .5f);
            Roof north = null, south = null;
            foreach (var part in library)
            {
                bool span = large && part.Id.StartsWith("Grand/Gate_", StringComparison.Ordinal) &&
                    (part.Id.EndsWith("_Arch", StringComparison.Ordinal) || part.Id.EndsWith("_Roof", StringComparison.Ordinal));
                char side = span ? part.Id["Grand/Gate_".Length] : ' ';
                // The fixed pitch puts an edge-on cap over the entire side passage.
                // Keep piers, bowls, gate leaves and the real lock, with a cut through the crown.
                if (side == 'E' || side == 'W') continue;
                var renderer = Show(Template(part), centre, Quaternion.identity, Vector3.one, _stone);
                if (side == 'N' || side == 'S')
                {
                    var cover = side == 'N' ? north : south;
                    if (cover == null)
                    {
                        cover = new Roof { Shape = new Profile(a.X, a.W) };
                        _roofs.Add(cover);
                        if (side == 'N') north = cover;
                        else south = cover;
                    }
                    cover.Shape.Project(this, part, centre, Quaternion.identity, Vector3.one, true);
                    cover.Parts.Add(renderer);
                }
                if (part.Id.StartsWith("Coliseum/Door", StringComparison.Ordinal))
                {
                    // The reference leaves are open at rest. In their closed pose their
                    // centres move from +/-3.104 to +/-1 along the gate threshold.
                    Vector3 mid = part.Low + 32767.5f * part.Step;
                    Vector3 delta = Mathf.Abs(mid.z) > Mathf.Abs(mid.x) ?
                        Foot(-2.104f * Mathf.Sign(mid.x), 0) : Foot(0, -2.104f * Mathf.Sign(mid.z));
                    _leaves.Add(renderer.transform);
                    _opened.Add(centre);
                    _closed.Add(centre + delta);
                }
                if (part.Id.IndexOf("_Shut", StringComparison.Ordinal) >= 0)
                {
                    _lockedGates.Add(renderer.gameObject);
                    renderer.gameObject.SetActive(false);
                }
                if (part.Id.IndexOf("_Leaves", StringComparison.Ordinal) >= 0)
                    _openGates.Add(renderer.gameObject);
            }
            for (int y = 0; y < a.H; y++)
            for (int x = 0; x < a.W; x++)
            {
                int tx = x + a.X, ty = y + a.Y;
                int i = ty * _w + tx;
                char cell = pattern[y][x];
                if (cell == '#' || cell == '+')
                {
                    ReplaceCell(tx, ty);
                    continue;
                }
                // The classic pillar orbit changes between rooms. Never place the
                // reference pattern by assumption. Use each real interior wall tile.
                if (large || cell == ' ' || _map.Tiles[i] != MapBlob.Wall) continue;
                float dx = x - 8.5f, dy = y - 8.5f;
                float radius = Mathf.Sqrt(dx * dx + dy * dy);
                int variant = (int)(RegionNoise.Hash(tx, ty, 2) % 4);
                int cut = radius > 5.6f ? 0 : radius > 4.2f ? 1 : radius > 3.1f ? 2 : radius > 2.1f ? 3 : 4;
                int pillar = PillarCuts[4 * cut + variant];
                Show(Template(_book["Pillar/" + pillar]), Foot(tx + .5f, ty + .5f),
                    Quaternion.identity, Vector3.one, _stone);
                ReplaceCell(tx, ty);
                ArenaPillars++;
            }
            if (large) ShowSills(a);
            HasArena = true;
        }

        public void SetLocked(bool locked)
        {
            if (!HasArena || IsLocked == locked) return;
            IsLocked = locked;
            for (int i = 0; i < _leaves.Count; i++)
                _leaves[i].localPosition = locked ? _closed[i] : _opened[i];
            foreach (var closed in _lockedGates) closed.SetActive(locked);
            foreach (var opened in _openGates) opened.SetActive(!locked);
            _shadeStale = true;
        }
    }
}
