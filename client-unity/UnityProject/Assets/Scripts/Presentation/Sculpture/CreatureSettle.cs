using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Redistribute the two heavy arms' return across the existing pose keys.</summary>
    internal static class CreatureSettle
    {
        internal static void Apply(FieldRig.Index info, float[] keys)
        {
            int arm, parent;
            if (info.id == "MagmaBrute") { arm = 3; parent = 2; }
            else if (info.id == "IceGolem") { arm = 5; parent = 3; }
            else return;

            if (info.releaseFrame != 14 || info.nodes == null || info.parents == null) return;
            int bones = info.nodes.Length;
            string name = arm == 3 ? "Basalt arm" : "Glacier arm";
            if (bones <= arm + 1 || info.parents.Length != bones ||
                info.nodes[arm] != name || info.nodes[arm + 1] != name + ".001" ||
                info.parents[arm] != parent || info.parents[arm + 1] != parent) return;
            foreach (var clip in info.clips)
            {
                if (clip.key != "AttackFirst" && clip.key != "AttackSecond" && clip.key != "AttackThird") continue;
                int startFrame = info.releaseFrame + 1, endFrame = info.releaseFrame + 9;
                if (clip.frames <= endFrame) continue;
                for (int side = 0; side < 2; side++)
                {
                    int bone = arm + side;
                    int start = ((clip.first + startFrame) * bones + bone) * 10 + 3;
                    int end = ((clip.first + endFrame) * bones + bone) * 10 + 3;
                    var from = Read(keys, start);
                    var to = Read(keys, end);
                    for (int frame = startFrame + 1; frame < endFrame; frame++)
                    {
                        // The far arm follows a fraction later. Both endpoints remain authored.
                        float u = Mathf.Clamp01((frame - startFrame - side * .3f) / (endFrame - startFrame - side * .3f));
                        float ease = u * u * (3f - 2f * u);
                        var q = Quaternion.Slerp(from, to, ease);
                        float crest = Mathf.Sin(Mathf.PI * u);
                        q = Quaternion.AngleAxis((side == 0 ? 8f : 6f) * crest, Vector3.right) * q;
                        int at = ((clip.first + frame) * bones + bone) * 10 + 3;
                        keys[at] = q.x; keys[at + 1] = q.y; keys[at + 2] = q.z; keys[at + 3] = q.w;
                    }
                }
            }
        }

        static Quaternion Read(float[] keys, int at) =>
            new Quaternion(keys[at], keys[at + 1], keys[at + 2], keys[at + 3]);
    }
}
