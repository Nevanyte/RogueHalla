using Roguehalla.Net.Protocol;
using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Uses the existing transition placements for dry tufts and sedge.</summary>
    public sealed partial class RegionRelief
    {
        RegionField _ambField;
        RegionTransitionArt _ambTransitions;
        float[] _ambWeights;

        void PrepareAmbienceBorders()
        {
            if (_map.Regions == null || _map.Regions.Length != _w * _h) return;
            _ambTransitions = RegionTransitionArt.Load();
            if (_ambTransitions == null) return;
            _ambField = new RegionField();
            _ambField.Build(_map.Regions, _w, _h);
            _ambWeights = new float[RegionField.Regions];
        }

        // Called in Dress after Foliage resolves the existing placement. Null preserves its original mesh.
        string AmbienceBorderKey(string key, RegionProps.Placement pl)
        {
            if (_ambField == null || !_ambField.Ready || pl.ConcealmentCell || pl.TransitionDetail) return null;
            if (key != RegionTransitionArt.SedgeKey)
            {
                if (_ambTransitions.GrassWeathering <= 0 ||
                    (key != "holy.grass" && key != "plague.fern" && key != "sent.deadgrass")) return null;
                _ambField.Sample(pl.X, pl.Y, _ambWeights);
                if (_ambWeights[5] > .1f || _ambWeights[3] < .035f ||
                    _ambWeights[1] + _ambWeights[2] + _ambWeights[4] < .025f) return null;
                float cold = Mathf.InverseLerp(.035f, .36f, _ambWeights[3]) *
                    Mathf.Clamp01(_ambTransitions.GrassWeathering);
                if (RegionNoise.Hash01(pl.Tx, pl.Ty, 139) >= cold) return null;
            }
            int variant = (int)(RegionNoise.Hash(pl.Tx, pl.Ty, 431) % 3);
            return "AmbRoad/EdgeSedge_" + variant;
        }

        // Only the original transition generator can nominate an extra dry tuft.
        // Existing placement exclusions, approach checks and density thinning remain in force.
        void DressAmbienceBorders(TempleLayout temple)
        {
            if (_ambField != null && _ambField.Ready)
            {
                var existing = RegionProps.Scatter(_map);
                var details = RegionEdgeProps.Generate(_map, _ambField, _ambTransitions, existing, temple);
                foreach (var pl in details)
                {
                    if (pl.Art != "sent.deadgrass" || !pl.TransitionDetail ||
                        (uint)pl.Tx >= (uint)_w || (uint)pl.Ty >= (uint)_h) continue;
                    int at = pl.Ty * _w + pl.Tx;
                    if (Quiet(pl, at)) continue;
                    int variant = (int)(RegionNoise.Hash(pl.Tx, pl.Ty, 437) % 3);
                    if (!_book.TryGetValue("AmbRoad/FrostDryTuft_" + variant, out var entry)) continue;
                    float scale = pl.Scale;
                    var turn = Quaternion.Euler(0, Mathf.Lerp(-21, 21, RegionNoise.Hash01(pl.Tx, pl.Ty, 249)), 0);
                    var size = new Vector3(pl.Flip ? -scale : scale, scale, scale);
                    if (HidesApproach(entry, pl.X, pl.Y, turn, size)) continue;
                    var mesh = Template(entry);
                    Show(mesh, Foot(pl.X, pl.Y), turn, size, _stone);
                    float radius = Mathf.Clamp(mesh.bounds.extents.x * scale, .28f, 1.8f);
                    Stamp(_shade, pl.X + .1f, pl.Y + .08f, radius * 1.19f, radius * .88f, .81f);
                    DressCount++;
                }
            }
            _ambField = null; _ambTransitions = null; _ambWeights = null;
        }
    }
}
