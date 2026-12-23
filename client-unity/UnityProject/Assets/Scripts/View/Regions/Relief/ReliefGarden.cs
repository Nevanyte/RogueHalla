using System;
using System.Collections.Generic;
using Roguehalla.Net.Protocol;
using Roguehalla.Net.Ui;
using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Chooses a sparse subset of existing scenery, drawing groups whole and retaining every concealment cue.</summary>
    public sealed partial class RegionRelief
    {
        static string Foliage(RegionProps.Placement pl, int zone)
        {
            string key = pl.Art;
            if (pl.Shipped && (pl.Flags & MapBlob.PropFlagLegacy) == 0 &&
                DecorationKinds.TryGet(pl.Kind, out var kind))
            {
                key = kind.Name;
                if (pl.Art == "frost.rock2" || pl.Art == "frost.drift2" || pl.Art == "frost.pine2" &&
                    kind.Name == "frost.pine") key = pl.Art;
            }
            if (key == "plague.bush")
            {
                if (zone == (int)RegionId.Sentenced) return "sent.blackthorn.bush";
                return zone == (int)RegionId.Plague ? "plague.willow.bush" : "plague.bush";
            }
            if (key == "plague.root")
            {
                if (pl.Variant == 2) return "plague.rubble";
                bool thin = pl.Variant == 1 || pl.Variant == 0 && RegionNoise.Hash01(
                    Mathf.RoundToInt(pl.X * 32f), Mathf.RoundToInt(pl.Y * 32f), 283) < .5f;
                return thin ? "plague.root.ribbon" : "plague.root.fan";
            }
            if (key == "plague.mushroom")
            {
                if (pl.Variant == 1) return "plague.mushroom.pair";
                if (pl.Variant == 3) return "plague.mushroom.umbrella";
            }
            if (key == "fire.rocks" && (pl.Variant & 1) == 1) return "fire.scree.cobbles";
            return ModelKey(key);
        }

        // For client-rolled scenery, which has no group to belong to.
        bool Quiet(RegionProps.Placement pl, int at) => Cue(pl, at) ?? Thinned(pl);

        // True (drop) or false (keep) where a cue or a fixed piece settles it; null for ordinary scenery.
        bool? Cue(RegionProps.Placement pl, int at)
        {
            if (pl.ConcealmentCell) return false;
            if (_site[at] || _gateCells.Contains(at)) return true;
            if (pl.Art.StartsWith("col.", StringComparison.Ordinal))
                return HasArena && pl.Art != "col.rack" && pl.Art != "col.standard";
            if (pl.Art.StartsWith("temple.", StringComparison.Ordinal)) return false;
            if (_map.Bushes != null && _map.Bushes[at] != 0) return true;
            if (_terrain != null && _terrain[at] != 0 || _map.Tiles[at] != MapBlob.Floor) return true;
            // Select a subset of existing placements. No new scattering around camps.
            foreach (var camp in _map.Camps)
            {
                float dx = pl.X - camp.X / 32f, dy = pl.Y - camp.Y / 32f;
                float open = Mathf.Max(2.25f, camp.R / 32f);
                if (dx * dx + dy * dy < open * open) return true;
            }
            return null;
        }

        static float Share(RegionProps.Placement pl) => (pl.Flags & MapBlob.PropFlagTall) != 0 ? .81f : .58f;

        static bool Thinned(RegionProps.Placement pl) => RegionNoise.Hash01(pl.Tx, pl.Ty, 379) > Share(pl);

        static string KindName(RegionProps.Placement pl) =>
            pl.Shipped && DecorationKinds.TryGet(pl.Kind, out var kind) ? kind.Name : pl.Art;

        // Around a landmark the server scatters evenly, so patches are cut there.
        bool Ringed(RegionProps.Placement pl)
        {
            if (!pl.Shipped) return false;
            foreach (var anchor in _map.Anchors)
            {
                var f = anchor.Footprint;
                int dx = Mathf.Max(f.X - pl.Tx, pl.Tx - (f.X + f.W - 1)), dy = Mathf.Max(f.Y - pl.Ty, pl.Ty - (f.Y + f.H - 1));
                if (Mathf.Max(dx, dy) <= SceneryGroups.Near) return true;
            }
            return false;
        }

        void Dress(List<Site> sites)
        {
            var props = RegionProps.Scatter(_map);
            var shown = new bool[props.Count];
            var loose = new bool[props.Count];
            for (int i = 0; i < props.Count; i++)
            {
                var pl = props[i];
                if ((uint)pl.Tx >= (uint)_w || (uint)pl.Ty >= (uint)_h) continue;
                bool? cue = Cue(pl, pl.Ty * _w + pl.Tx);
                if (cue.HasValue) shown[i] = !cue.Value;
                else if (!pl.Shipped) shown[i] = !Thinned(pl);
                else shown[i] = loose[i] = !Ringed(pl) || SceneryGroups.Grave(KindName(pl)) || SceneryGroups.Patch(pl.X, pl.Y, Share(pl));
            }
            var members = SceneryGroups.Read(props, i => loose[i]);
            for (int i = 0; i < props.Count; i++)
            {
                var pl = props[i];
                if (!shown[i] || loose[i] && !members[i].Grouped && !Ringed(pl) && Thinned(pl)) continue;
                int at = pl.Ty * _w + pl.Tx;
                // Drifts and ash heaps are part of the ground (GroundDepth.cs), not things standing on it.
                if (GroundDepth.Lies(pl)) continue;
                int zone = _map.Regions == null ? 0 : _map.Regions[at];
                string key = Foliage(pl, zone);
                string borderKey = AmbienceBorderKey(key, pl);
                if (!_book.TryGetValue(borderKey ?? "Prop/" + key, out var entry))
                {
                    Unresolved++;
                    entry = _book["Prop/dress.unknown"];
                }
                bool marker = key.StartsWith("temple.", StringComparison.Ordinal) ||
                    key.StartsWith("col.", StringComparison.Ordinal);
                if (pl.ConcealmentCell) Bushes++;
                float scale = pl.Scale;
                if (!marker && !pl.ConcealmentCell)
                    scale *= SceneryGroups.Size(KindName(pl), members[i], pl.Tx, pl.Ty);
                float angle = marker || pl.ConcealmentCell ? 0 :
                    SceneryGroups.Turn(KindName(pl), pl.Tx, pl.Ty, WindGround.Way(_map, (RegionId)zone));
                var size = new Vector3(pl.Flip ? -scale : scale, scale, scale);
                var turn = Quaternion.Euler(0, angle, 0);
                if (!pl.ConcealmentCell && !marker && HidesApproach(entry, pl.X, pl.Y, turn, size)) continue;
                if (pl.Shipped && !marker && borderKey == null && entry.Id != "Prop/dress.unknown")
                    entry = FittedDetail(entry, key, pl, zone, turn, size, sites);
                var mesh = Template(entry);
                Show(mesh, Foot(pl.X, pl.Y), turn, size, _stone);
                float radius = Mathf.Clamp(mesh.bounds.extents.x * scale, .28f, 1.8f);
                Stamp(_shade, pl.X + .1f, pl.Y + .08f, radius * 1.19f, radius * .88f, .81f);
                DressCount++;
            }
        }
    }
}
