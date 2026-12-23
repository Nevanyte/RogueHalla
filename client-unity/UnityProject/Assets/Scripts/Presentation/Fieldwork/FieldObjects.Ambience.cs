using System.Collections.Generic;
using Roguehalla.Net;
using Roguehalla.Net.Protocol;
using Roguehalla.Net.Ui;
using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Draws one short camp accent for a visible state change or a local warning.</summary>
    internal sealed partial class FieldObjects
    {
        AmbienceMotion _ambMotion;
        AmbienceMotion SharedAmbienceMotion => _ambMotion ??= AmbienceMotion.Load();

        struct SeenCamp
        {
            public bool Watching;
            public byte State;
            public float Started;
        }

        MapBlob _ambMap;
        object _ambWelcome;
        uint _ambViewer;
        SeenCamp[] _seenCamps;

        // Ambience samples use the same south-pointing Z axis as RegionRelief.
        // Existing layout and pennant meshes already use the mirrored FieldObjects basis.
        static readonly Quaternion South = Quaternion.AngleAxis(
            Mathf.Asin(ArenaView.GroundSquash) * Mathf.Rad2Deg, Vector3.right);
        static readonly string[,] Accents =
        {
            // Local warning, cleared, newly counting down.
            { "Amb_3",  "Amb_5",  "Amb_9"  },
            { "Amb_47", "Amb_49", "Amb_53" },
            { "Amb_36", "Amb_38", "Amb_42" },
            { "Amb_14", "Amb_16", "Amb_20" },
            { "Amb_25", "Amb_27", "Amb_31" },
        };

        // Each native part is pivot-relative. Keep its ground anchor common to the assembly.
        void AmbiencePart(string key, Vector3 foot, Quaternion root, float elapsed, int order, float glow)
        {
            var model = _book.Get(key);
            var pose = SharedAmbienceMotion.Sample(key, elapsed, _calm);
            Vector3 offset = root * (model.Pivot + pose.Delta);
            if (_used == _pool.Count) _pool.Add(new Form(_root.transform, _book.Ink));
            var slot = _pool[_used++];
            // A reused slot may last have held a spell body, with its paint and pose.
            if (slot.Material != _book.Ink) slot.Skin.sharedMaterial = slot.Material = _book.Ink;
            if (slot.Surface != model.Mesh) slot.Filter.sharedMesh = slot.Surface = model.Mesh;
            slot.Pivot.SetPositionAndRotation(foot + offset, root * pose.Turn);
            slot.Pivot.localScale = pose.Scale;
            var colour = new Vector4(1, glow, 1, 0);
            var placement = new Vector4(foot.y, Ground, 0, 0);
            if (slot.Color != colour || slot.Placement != placement || slot.Pose != default || slot.Opening != default)
            {
                slot.Color = colour; slot.Placement = placement; slot.Pose = default; slot.Opening = default;
                _values.SetVector(PoseId, default(Vector4)); _values.SetVector(Hatch, default(Vector4));
                _values.SetVector(Paint, colour); _values.SetVector(Placement, placement);
                slot.Skin.SetPropertyBlock(_values);
            }
            if (slot.Order != order) slot.Skin.sortingOrder = slot.Order = order;
            if (_used > _shown) slot.Skin.enabled = true;
        }

        // Keep the same five painted layouts and exactly one pennant. The patience
        // contour and countdown remain the source of range and timing information.
        public void AmbienceCamps(IReadOnlyList<CampView> rows, MatchPhase? phase,
            bool training, ICampAttacked attacked)
        {
            CampsInView(rows);
            if (_map == null || rows == null || rows.Count != _map.Camps.Length ||
                phase != MatchPhase.Active || training)
            {
                _seenCamps = null;
                _ambWelcome = null;
                _ambMap = null;
                return;
            }
            if (!ReferenceEquals(_ambMap, _map) || _seenCamps == null || _seenCamps.Length != rows.Count ||
                !ReferenceEquals(_ambWelcome, Welcome) || _ambViewer != Viewer)
            {
                _ambMap = _map;
                _ambWelcome = Welcome;
                _ambViewer = Viewer;
                _seenCamps = new SeenCamp[rows.Count];
            }

            for (int i = 0; i < rows.Count; i++)
            {
                var camp = _map.Camps[i];
                int zone = camp.Zone - 1;
                var foot = ArenaView.WorldPoint(camp.X, camp.Y);
                ref var before = ref _seenCamps[i];
                if (zone < 0 || zone >= 5 || Outside(foot) || _visible != null && !_visible(camp.X, camp.Y))
                {
                    before = default;
                    continue;
                }
                var row = rows[i];
                bool cleared = row.State == 2 && row.Alive == 0;
                if (!before.Watching || !cleared || _calm || before.Started > _clock) before.Started = -1;
                else if (before.State != 2) before.Started = _clock;
                before.Watching = true;
                before.State = row.State;
                if (row.Alive > 0 && attacked != null && attacked.IsAttacked(i))
                    AmbiencePart(Accents[zone, 0], foot, South, _clock + i * .173f, 1242, .10f);
                if (before.Started < 0 || !cleared) continue;
                float elapsed = _clock - before.Started;
                string clear = Accents[zone, 1], respawn = Accents[zone, 2];
                float length = SharedAmbienceMotion.Duration(clear);
                if (elapsed < length)
                    AmbiencePart(clear, foot, South, elapsed, 1242, .15f);
                else if (row.RespawnAt > _serverMs && elapsed - length < SharedAmbienceMotion.Duration(respawn))
                    AmbiencePart(respawn, foot, South, elapsed - length, 1242, .10f);
                else before.Started = -1;
            }
        }

        internal void ConnectAmbience(RegionRelief relief, bool viewReady, Vector3 centre, Vector2 half,
            System.Func<string, Vector3, float, bool> permit = null)
        {
            if (relief != null) relief.AttachAmbience(_book, SharedAmbienceMotion, viewReady, centre, half, permit);
        }
    }
}
