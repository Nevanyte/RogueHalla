using System.Collections.Generic;
using UnityEngine;

namespace Roguehalla.Client
{
    public sealed partial class RegionRelief
    {
        readonly List<MeshRenderer> _stones = new List<MeshRenderer>();
        readonly List<Vector2> _behind = new List<Vector2>();
        readonly HashSet<MeshRenderer> _glazed = new HashSet<MeshRenderer>(), _fading = new HashSet<MeshRenderer>();
        Material[] _sheets, _plain;

        // Only stone at a fighter, or in a fading roof, carries the two extra sheets.
        void Glaze()
        {
            if (_behind.Count == 0 && _glazed.Count == 0 && _fading.Count == 0) return;
            if (_sheets == null)
            {
                _sheets = SeeThrough.Sheets(_stone); _plain = new[] { _stone };
                Own(_sheets[1]); Own(_sheets[2]);
            }
            SeeThrough.Match(_sheets);
            for (int i = _stones.Count - 1; i >= 0; i--)
            {
                var stone = _stones[i];
                if (!stone) { _glazed.Remove(stone); _stones.RemoveAt(i); continue; }
                bool wanted = _fading.Contains(stone) || Near(stone.bounds);
                if (wanted == _glazed.Contains(stone)) continue;
                stone.sharedMaterials = wanted ? _sheets : _plain;
                if (wanted) _glazed.Add(stone); else _glazed.Remove(stone);
            }
            _behind.Clear();
        }

        // The reach of the clearing NoteActor stamps, with the .86 tiles ShowFooting looks back.
        bool Near(Bounds b)
        {
            foreach (var foot in _behind)
                if (b.min.x < foot.x + 1.9f && b.max.x > foot.x - 1.9f && b.min.y < foot.y + 2.6f && b.max.y > foot.y - 2.2f) return true;
            return false;
        }
    }
}
