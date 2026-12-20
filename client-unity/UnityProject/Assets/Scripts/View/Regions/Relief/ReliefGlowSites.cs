using System.Collections.Generic;
using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Registers local light sockets for the landmark meshes present in this room.</summary>
    public sealed partial class RegionRelief
    {
        /// <summary>A socket on a renderer actually created by the relief dressing pass.</summary>
        internal readonly struct GlowSite
        {
            internal readonly Vector2 Tile;
            internal readonly float Lift;
            internal readonly bool Temple;
            internal readonly Renderer Owner;
            internal GlowSite(Vector2 tile, float lift, bool temple, Renderer owner)
            { Tile = tile; Lift = lift; Temple = temple; Owner = owner; }
        }

        readonly List<GlowSite> _glowSites = new List<GlowSite>();
        internal IReadOnlyList<GlowSite> GlowSites => _glowSites;

        // Foot and turn use the unpitched tile coordinate system used by Show.
        // The renderer's pitch projects the same socket onto its visible pigment.
        void TrackGlowSite(string key, MeshRenderer owner, Vector3 foot, Quaternion turn, Vector3 scale)
        {
            Vector3 socket;
            bool temple = true;
            switch (key)
            {
                case "Prop/col.torch": socket = new Vector3(.02f, .94f, 0f); break;
                case "Prop/temple.brazier": socket = new Vector3(.02f, 1.11f, 0f); break;
                case "Prop/temple.lamp": socket = new Vector3(0f, 1.20f, 0f); break;
                case "Prop/sent.lantern":
                    socket = new Vector3(-.067f, 1.256f, .034f); temple = false; break;
                // One low garnet spill for the three clustered wicks of this smaller fitting.
                case "Gap/SentencedCandelabrum":
                    socket = new Vector3(0f, .79f, 0f); temple = false; break;
                default:
                    // Reuse the same authored positions as the fitted, moving brazier tongues.
                    // Only the dressing renderer owns these sockets.
                    if (!AmbienceByParent.TryGetValue(key, out var specs)) return;
                    foreach (var spec in specs)
                        if (spec.Kind == "BrazierTongue") AddGlowSite(spec.Origin, true, owner, foot, turn, scale);
                    return;
            }
            AddGlowSite(socket, temple, owner, foot, turn, scale);
        }

        void AddGlowSite(Vector3 socket, bool temple, MeshRenderer owner, Vector3 foot, Quaternion turn, Vector3 scale)
        {
            Vector3 at = turn * Vector3.Scale(socket, scale);
            _glowSites.Add(new GlowSite(new Vector2(foot.x + at.x,
                -foot.y / ArenaView.GroundSquash + at.z), at.y, temple, owner));
        }
    }
}
