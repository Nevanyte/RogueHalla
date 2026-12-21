using System;
using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>
    /// Articulate the RH01 puppet at load time. Work on FieldRig's own copy of the
    /// samples so normal, blended and interrupted actions see the same pose.
    /// </summary>
    internal readonly partial struct FieldPerformance
    {
        readonly FieldRig.Index rig;
        readonly float[] keys;
        readonly int start, at;
        readonly float phase;

        FieldPerformance(FieldRig.Index rig, float[] keys, FieldRig.Clip clip, int key)
        {
            this.rig = rig;
            this.keys = keys;
            start = clip.first * rig.nodes.Length * 10;
            at = start + key * rig.nodes.Length * 10;
            phase = key / (clip.frames - 1f);
        }

        internal static void Apply(FieldRig.Index rig, float[] keys)
        {
            foreach (var clip in rig.clips)
            {
                bool idle = clip.key == "Idle" && clip.frames == 49;
                bool flinch = clip.key == "Hit" && clip.frames == 13;
                bool page = clip.key == "Return" && clip.frames == 25 && Archivist(rig.id);
                bool wings = rig.id == "Archon" && rig.releaseFrame == 14 && clip.frames == 25 &&
                    clip.key is "AttackFirst" or "AttackSecond" or "AttackThird";
                if (!(idle || flinch || page || wings)) continue;

                // Both ends are original, including the still pose used by reduced motion.
                for (int i = wings ? rig.releaseFrame + 1 : 1; i < clip.frames - 1; i++)
                {
                    var pose = new FieldPerformance(rig, keys, clip, i);
                    if (idle)
                    {
                        pose.Breathe();
                        pose.SettleAnkles();
                    }
                    else if (flinch) pose.Flinch(i);
                    else if (page) pose.Acknowledge(i);
                    else pose.Unfold(i - rig.releaseFrame);
                }
            }
        }

        // These loops articulate the hip, knee and ankle together without a
        // step. Keep the opening chain down while the spine carries the breath.
        void SettleAnkles()
        {
            if (rig.id is not ("Pardoner" or "RotMonk" or "ChainWarden" or "Inquisitor" or
                "Bailiff" or "MiasmaWitch") || rig.soles == null) return;
            foreach (var leg in rig.soles)
            {
                var chain = leg?.joints;
                if (chain == null || chain.Length != 3) continue;
                foreach (int j in chain)
                    if (j > 1 && j < rig.nodes.Length)
                        Array.Copy(keys, start + j * 10, keys, at + j * 10, 7);
            }
        }

        static float Pulse(float time, float first, float peak, float end)
        {
            float t = time < peak ? (time - first) / (peak - first) : (end - time) / (end - peak);
            return Mathf.SmoothStep(0, 1, t);
        }

        Quaternion Rotation(int i) => new Quaternion(keys[i+3], keys[i+4], keys[i+5], keys[i+6]);
        Vector3 Position(int i) => new Vector3(keys[i], keys[i+1], keys[i+2]);

        void SetRotation(int i, Quaternion value)
        {
            keys[i+3] = value.x; keys[i+4] = value.y; keys[i+5] = value.z; keys[i+6] = value.w;
        }

        void SetPosition(int i, Vector3 value)
        {
            keys[i] = value.x; keys[i+1] = value.y; keys[i+2] = value.z;
        }

        // Degrees about the parent-frame axis, composed around the original hinge.
        void Turn(string hinge, float x, float y = 0, float z = 0)
        {
            int bone = Array.IndexOf(rig.nodes, hinge);
            if (bone < 2) return;
            var vector = new Vector3(x, y, z);
            if (vector.sqrMagnitude < 1e-10f) return;
            int i = at + 10 * bone;
            SetRotation(i, Quaternion.AngleAxis(vector.magnitude, vector) * Rotation(i));
        }

        void Torso(string body, float x, float y, float z, float rise, float shift = 0)
        {
            int bone = Array.IndexOf(rig.nodes, body);
            if (bone < 2 || rig.parents[bone] != 1) return;
            Turn(body, x, y, z);
            int i = at + 10 * bone;
            SetPosition(i, Position(i) + new Vector3(shift, rise, 0));

            // Some small creatures have the legs parented directly to the ribcage.
            // Express their opening stance in the moving ribcage's frame. Independent
            // hips keep their own keys. Neither case adds lift to a planted foot.
            if (rig.soles == null) return;
            int rest = start + 10 * bone;
            var inverse = Quaternion.Inverse(Rotation(i));
            var delta = inverse * Rotation(rest);
            var offset = inverse * (Position(rest) - Position(i));
            foreach (var leg in rig.soles)
            {
                if (leg?.joints == null || leg.joints.Length == 0) continue;
                int hip = leg.joints[0];
                if (hip < 2 || hip >= rig.parents.Length || rig.parents[hip] != bone) continue;
                int source = start + 10 * hip, target = at + 10 * hip;
                SetPosition(target, delta * Position(source) + offset);
                SetRotation(target, delta * Rotation(source));
            }
        }
    }
}
