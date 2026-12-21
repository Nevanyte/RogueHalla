using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Secondary motion after the release, on independent costume and body joints.</summary>
    internal static class CreatureFollowThrough
    {
        internal static void Apply(FieldRig.Index info, float[] keys)
        {
            string joint, second = null, clipKey;
            float amount;
            int release;
            switch (info.id)
            {
                case "Bailiff": joint = "Neck and mask"; clipKey = "AttackFirst"; amount = 12; release = 11; break;
                case "ChainWarden": joint = "Neck and mask"; clipKey = "AttackFirst"; amount = 14; release = 12; break;
                case "Inquisitor": joint = "Coat tail 1"; second = "Coat tail -1"; clipKey = "AttackFirst"; amount = 18; release = 10; break;
                case "EmberImp": joint = "Imp tail"; clipKey = "AttackThird"; amount = 20; release = 14; break;
                case "Pardoner": joint = "Coat tail 1"; second = "Coat tail -1"; clipKey = "AttackThird"; amount = 16; release = 12; break;
                case "RotMonk": joint = "Neck and mask"; clipKey = "AttackThird"; amount = 13; release = 12; break;
                case "RatOgre": joint = "Tail"; clipKey = "AttackThird"; amount = 23; release = 14; break;
                case "Penitent": joint = "Hanging arm.001"; clipKey = "AttackThird"; amount = 21; release = 14; break;
                default: return;
            }
            if (info.releaseFrame != release || info.nodes == null || info.parents == null ||
                info.parents.Length != info.nodes.Length) return;
            int firstBone = System.Array.IndexOf(info.nodes, joint);
            int secondBone = second == null ? -1 : System.Array.IndexOf(info.nodes, second);
            string parent = info.id == "EmberImp" ? "Squat imp" :
                info.id == "RatOgre" ? "Hunched mass" :
                info.id == "Penitent" ? "Bowed mass" : "Wardrobe";
            if (firstBone < 1 || info.parents[firstBone] < 0 ||
                info.parents[firstBone] >= info.nodes.Length ||
                info.nodes[info.parents[firstBone]] != parent) return;
            if (second != null && (secondBone < 1 || info.parents[secondBone] != info.parents[firstBone])) return;
            foreach (var clip in info.clips)
            {
                if (clip.key != clipKey || clip.frames <= info.releaseFrame + 10) continue;
                Add(keys, info.nodes.Length, clip.first, firstBone, info.releaseFrame, amount, 0);
                if (secondBone >= 0)
                    Add(keys, info.nodes.Length, clip.first, secondBone, info.releaseFrame, -amount * .8f, 1);
            }
        }

        static Quaternion Read(float[] keys, int at) =>
            new Quaternion(keys[at], keys[at + 1], keys[at + 2], keys[at + 3]);

        static void Add(float[] keys, int bones, int first, int bone, int release, float amount, int delay)
        {
            // Continue along the joint's authored turn axis where available.
            // Still tails use the local lateral axis for a modest pitch.
            int start = ((first + release) * bones + bone) * 10 + 3;
            int sample = ((first + release + 3) * bones + bone) * 10 + 3;
            var delta = Read(keys, sample) * Quaternion.Inverse(Read(keys, start));
            if (delta.w < 0) delta = new Quaternion(-delta.x, -delta.y, -delta.z, -delta.w);
            var axis = new Vector3(delta.x, delta.y, delta.z);
            if (axis.sqrMagnitude < .00001f) axis = Vector3.right;
            else axis.Normalize();
            for (int offset = 2; offset < 10; offset++)
            {
                float u = Mathf.Clamp01((offset - 1f - delay) / (9f - delay));
                float wave = Mathf.Sin(Mathf.PI * u);
                float weight = wave * wave;
                int at = ((first + release + offset) * bones + bone) * 10 + 3;
                var original = Read(keys, at);
                var turn = Quaternion.AngleAxis(amount * weight, axis) * original;
                keys[at] = turn.x; keys[at + 1] = turn.y; keys[at + 2] = turn.z; keys[at + 3] = turn.w;
            }
        }
    }
}
