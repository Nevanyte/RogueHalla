using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Fit the projected union to the posed bones and the equipped tool of this visible rig.</summary>
    internal sealed class ProjectedFigureShadow
    {
        const float Squash = ArenaView.GroundSquash, PitchSin = .6257795f;
        static readonly float[] Weights = new float[RegionField.Regions];
        readonly ProjectedShadowForms.Piece[] _pieces;
        readonly Transform[] _bones;

        internal ProjectedFigureShadow(ProjectedShadowPage page, string key, Transform[] joints, Transform[] equipment)
        {
            var pieces = page.Get(key);
            if (pieces == null || joints == null) return;
            _bones = new Transform[pieces.Length];
            for (int i = 0; i < pieces.Length; i++)
            {
                _bones[i] = pieces[i].Bind(joints, equipment);
                if (!_bones[i] && pieces[i].Bone != ProjectedShadowForms.Held) return;
            }
            _pieces = pieces;
        }

        // Recover the same floor point and height as Figure.shader before its camera depth offset.
        internal static Vector3 Project(Vector3 relative, float length) => Project(relative, new Vector2(.85f, .45f / Squash) * length);

        internal static Vector3 Project(Vector3 relative, Vector2 ray)
        {
            float h = Mathf.Max(0f, PitchSin * relative.y - Squash * relative.z);
            return new Vector3(relative.x + ray.x * h,
                Squash * relative.y + PitchSin * relative.z - ray.y * h, h);
        }

        internal void CastAtLamps(LampInk mask, Vector3 origin, float opacity)
        {
            if (_pieces != null && opacity > .001f)
                mask.Project(origin, _pieces, _bones, Mathf.Clamp01(opacity));
        }

        internal void Write(ProjectedShadowPage page, Vector3 origin, SpriteRenderer contact, float opacity)
        {
            var region = AtmosphereShadows.Field;
            if (_pieces == null || opacity <= .001f || region == null || !region.Ready) return;
            region.Sample(origin.x, -origin.y / Squash, Weights);
            float strength = 0, length = 0, red = 0, green = 0, blue = 0;
            for (int k=0; k<RegionField.Regions; k++)
            {
                var p = RegionAtmosphereTable.Get(k+1).Params; float w = Weights[k];
                strength += p.SunStrength*w; length += p.ShadowLength*w;
                red += p.ShadowTint.r*w; green += p.ShadowTint.g*w; blue += p.ShadowTint.b*w;
            }
            if (strength < .02f || length <= 0) return;
            // The fighter and the scenery stand under the same sun.
            Vector2 ray = WorldSun.Ray;

            Vector2 low = Vector2.positiveInfinity, high = Vector2.negativeInfinity;
            int cursor = 0, groups = 0;
            var dots = page.Dots;
            for (int i = 0; i < _pieces.Length; i++)
            {
                var bone = _bones[i];
                if (!bone || !bone.gameObject.activeInHierarchy) continue;
                var points = _pieces[i].Points;
                var m = bone.localToWorldMatrix;
                m.m03 -= origin.x; m.m13 -= origin.y; m.m23 -= origin.z;
                page.Corners[groups++] = points.Length;
                foreach (var local in points)
                {
                    Vector2 p = Project(m.MultiplyPoint3x4(local), ray);
                    dots[cursor++] = p;
                    low = Vector2.Min(low, p);
                    high = Vector2.Max(high, p);
                }
            }
            float norm = Mathf.Max(.001f, Mathf.Max(red, Mathf.Max(green, blue)));
            float a = (.17f + .25f * Mathf.Clamp01(strength)) * Mathf.Clamp01(strength * 5f);
            var tint = new Color(Mathf.Lerp(.2f, red/norm, .55f) * .14f, Mathf.Lerp(.24f, green/norm, .55f) * .14f,
                Mathf.Lerp(.34f, blue/norm, .55f) * .14f, a * Mathf.Clamp01(opacity));
            page.Paint(contact, origin, low, high, groups, tint);
        }
    }
}
