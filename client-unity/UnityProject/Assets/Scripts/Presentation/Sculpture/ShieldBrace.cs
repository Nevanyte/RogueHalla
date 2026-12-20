using System;
using System.IO;
using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Give the north-facing shield a visible left edge at the existing strike clock.</summary>
    internal sealed class ShieldBrace
    {
        // Actor facing zero is east, north is -PI/2. Only committed attack events choose a
        // track. The walk, the block indicator and subsequent cursor motion have no influence.
        const int Tracks = 14, Frames = 25, Mark = 8, Bones = 3;
        const int Header = 12, Stride = Frames * Bones;
        static Quaternion[] samples;
        readonly Transform[] arm = new Transform[Bones];
        readonly int first;
        readonly BrushFighter actor;
        readonly int[] chain;
        readonly Vector3[] prefix = new Vector3[Mark + 11];
        BrushFighter.Exposure motion;
        bool dirty;
        int offset;
        float weight;

        internal ShieldBrace(BrushFighter hero)
        {
            samples ??= Load();
            actor = hero;
            first = hero.identity * 3;
            int count = 0;
            for (var t = hero.left; t && t != hero.transform; t = t.parent) ++count;
            chain = new int[count];
            var link = hero.left;
            for (int i = 0; i < count; i++, link = link.parent)
                chain[i] = Array.IndexOf(hero.joints, link);
            foreach (var joint in hero.joints)
            {
                switch (joint.name)
                {
                    case "Arm.L": arm[0] = joint; break;
                    case "Forearm.L": arm[1] = joint; break;
                    case "Hand.L": arm[2] = joint; break;
                }
            }
        }

        static Quaternion[] Load()
        {
            var bank = Resources.Load<TextAsset>("Sculpture/ShieldBrace");
            if (!bank) return Array.Empty<Quaternion>();
            var bytes = bank.bytes;
            if (bytes.Length != Header + Tracks * Stride * 16) return Array.Empty<Quaternion>();
            using var input = new BinaryReader(new MemoryStream(bytes, false));
            if (input.ReadUInt32() != 0x31424852u || input.ReadUInt16() != Tracks ||
                input.ReadUInt16() != Frames || input.ReadUInt16() != Bones || input.ReadUInt16() != Mark)
                return Array.Empty<Quaternion>();
            var result = new Quaternion[Tracks * Stride];
            for (int i = 0; i < result.Length; ++i)
            {
                var q = new Quaternion(input.ReadSingle(), input.ReadSingle(), input.ReadSingle(), input.ReadSingle());
                if (!(Mathf.Abs(1 - Quaternion.Dot(q, q)) < .001f)) return Array.Empty<Quaternion>();
                result[i] = q;
            }
            return result;
        }

        internal void Select(BrushFighter.Exposure clip, int ordinal, float aim)
        {
            weight = 0;
            motion = clip;
            dirty = true;
            // Solvi's third stroke uses the existing crescent. Its higher elbow protects her face.
            int track = first + ordinal;
            if ((uint)track >= Tracks || (uint)ordinal >= 3 || samples.Length == 0 ||
                clip.arm != "Shield" || clip.n + 1 != Frames || clip.mark != Mark ||
                !arm[0] || !arm[1] || !arm[2]) return;
            float degrees = Mathf.Abs(Mathf.DeltaAngle(0, 90 + aim * Mathf.Rad2Deg));
            weight = 1 - Mathf.SmoothStep(0, 1, degrees / 30);
            offset = track * Stride;
        }

        // The trail can begin several keys before the release, including late receipts.
        // Rebuild all 19 trace keys once per selection, including the original strokes.
        // Equal history lengths keep the trail continuous over the cone boundary.
        // Walk travel is never part of the cached path. The displayed socket supplies it.
        internal Vector3[] History(InkTrace trace)
        {
            if (chain.Length == 0 || chain[0] != trace.Joint || trace.Action != motion.name ||
                trace.Samples < prefix.Length || motion.n + 1 < prefix.Length) return null;
            if (!dirty) return prefix;
            for (int key = 0; key < prefix.Length; ++key)
            {
                Vector3 v = trace.Pivot;
                foreach (int bone in chain)
                {
                    if (bone < 0) return null;
                    actor.BoneKey(motion, key, bone, out var shift, out var turn);
                    int index = Array.IndexOf(arm, actor.joints[bone]);
                    if (index >= 0 && weight > 0 && key > 0 && key < 2 * Mark)
                        turn = Quaternion.Slerp(turn, samples[offset + key * Bones + index], weight);
                    v = shift + turn * v;
                }
                prefix[key] = new Vector3(v.z, -v.x, v.y);
            }
            dirty = false;
            return prefix;
        }

        internal void Apply(float frame)
        {
            // Show has already set every local transform. Leave all other rotations,
            // socket offsets, weapon geometry and the ends of the motion untouched.
            if (weight <= 0 || !(frame > 0 && frame < 2 * Mark)) return;
            int key = (int)frame, start = offset + Bones * key;
            for (int j = 0; j < Bones; j++)
            {
                int k = start + j;
                Quaternion next = Quaternion.Slerp(samples[k], samples[k + Bones], frame - key);
                arm[j].localRotation = weight >= 1 ? next : Quaternion.Slerp(arm[j].localRotation, next, weight);
            }
        }
    }
}
