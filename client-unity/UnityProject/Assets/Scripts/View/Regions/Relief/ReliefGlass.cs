using System.Collections.Generic;
using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Hands the glass sheets to the stone at a fighter or in a fading roof, and takes them back.</summary>
    public sealed partial class RegionRelief
    {
        readonly List<MeshRenderer> _stones = new List<MeshRenderer>();
        readonly List<Vector2> _behind = new List<Vector2>();
        readonly HashSet<MeshRenderer> _glazed = new HashSet<MeshRenderer>(), _fading = new HashSet<MeshRenderer>();
        Material[] _sheets, _plain, _outletSheets, _outletPlain;
        // What the last look at all the stone saw.
        readonly List<Vector2> _scanned = new List<Vector2>();
        int _counted;
        uint _broken;
        bool _wasFading;

        // Only stone at a fighter, or in a fading roof, carries the two extra sheets.
        void Glaze()
        {
            if (_behind.Count == 0 && _glazed.Count == 0 && _fading.Count == 0) return;
            if (_sheets == null)
            {
                _sheets = SeeThrough.Sheets(_stone); _plain = new[] { _stone };
                Own(_sheets[1]); Own(_sheets[2]);
                if (_outlet)
                {
                    _outletSheets = SeeThrough.Sheets(_outlet); _outletPlain = new[] { _outlet };
                    Own(_outletSheets[1]); Own(_outletSheets[2]);
                }
            }
            SeeThrough.Match(_sheets);
            if (_outletSheets != null) SeeThrough.Match(_outletSheets);
            if (!Still())
                for (int i = _stones.Count - 1; i >= 0; i--)
                {
                    var stone = _stones[i];
                    if (!stone) { _glazed.Remove(stone); _stones.RemoveAt(i); continue; }
                    Sheet(stone, _fading.Contains(stone) || Near(stone.bounds));
                }
            // The moving brush parts are the shared stone too, and stand in for a masked piece of their parent.
            foreach (var form in _ambForms) Sheet(form.Skin, form.Skin.enabled && Near(form.Skin.bounds));
            _behind.Clear();
        }

        // Nothing to look for while everybody stands, no roof fades and no wall breaks (the openings are written again).
        bool Still()
        {
            uint broken = _holes ? _holes.updateCount : 0;
            bool still = _fading.Count == 0 && !_wasFading && broken == _broken && _stones.Count == _counted && _behind.Count == _scanned.Count;
            for (int i = 0; still && i < _behind.Count; i++) still = _behind[i] == _scanned[i];
            _wasFading = _fading.Count > 0; _broken = broken; _counted = _stones.Count;
            _scanned.Clear(); _scanned.AddRange(_behind);
            return still;
        }

        void Sheet(MeshRenderer stone, bool wanted)
        {
            if (wanted == _glazed.Contains(stone)) return;
            bool outlet = stone.sharedMaterial == _outlet;
            stone.sharedMaterials = wanted ? outlet ? _outletSheets : _sheets : outlet ? _outletPlain : _plain;
            if (wanted) _glazed.Add(stone); else _glazed.Remove(stone);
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
