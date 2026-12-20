using System;
using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>A contact drawing follows the recipient. It has no authority over hit detection.</summary>
    internal readonly struct ResponseAnchor
    {
        public readonly int Index;
        public readonly Vector3 Local;
        public readonly bool Found;

        ResponseAnchor(int index, Vector3 local)
        {
            Index = index;
            Local = local;
            Found = true;
        }

        // Select the authored torso surface. A raised axe, wing or banner can be
        // larger than the entire body. The aggregate renderer bounds would drift.
        static string Torso(string id) => id switch
        {
            "Acolyte" => "Linen body",
            "Archon" => "Swordsman mass",
            "AshDrake" => "Body",
            "AvalancheTroll" => "Hunched troll mass",
            "Bailiff" or "ChainWarden" or "Inquisitor" or
                "MiasmaWitch" or "Pardoner" or "RotMonk" => "Wardrobe",
            "Bloatfly" => "Fly surfaces",
            "BloodSaint" => "Slender saint",
            "CinderHound" => "Lean running body",
            "EmberImp" => "Squat imp",
            "Executioner" => "Torso pivot",
            "FlameCaller" => "Ritual body",
            "FrostWisp" => "Dark blue flame",
            "FrostbowSentry" => "Sentry stance",
            "Gaoler" => "Iron torso",
            "GlacialWarden" => "Armoured core",
            "IceGolem" => "Glacier torso",
            "MagmaBrute" => "Basalt mass",
            "Penitent" => "Bowed mass",
            "PlagueRat" => "Fur surfaces",
            "PoxBehemoth" => "Low marsh mass",
            "RatOgre" => "Hunched mass",
            "RimeStalker" => "Long feline body",
            "SeraphShard" => "Floating eye",
            "Wyrmling" => "Mass pivot",
            "Zealot" => "Massive zealot",
            "Zombie" => "Clothing",
            "TrainingDummy" or "TrainingDummy_Shield" => "Target pivot",
            _ => null
        };

        // Field surfaces have one rigid influence per vertex, expressed in the
        // joint's own coordinates. Compute once per shared bank before upload.
        internal static ResponseAnchor FromField(FieldRig.Index info, Vector3[] vertices, BoneWeight[] weights)
        {
            var name = Torso(info.id);
            if (name == null) return default;
            int index = Array.IndexOf(info.nodes, name);
            if (index < 0) return default;
            // The witch's reeds and bottles share her robe joint and far outnumber
            // the bodice vertices. Use the centre of the fitted tunic bounds.
            if (info.id == "MiasmaWitch")
                return new ResponseAnchor(index, new Vector3(0f, 1.017f, -.015f));
            int count = 0;
            double x = 0, y = 0, z = 0;
            for (int i = 0; i < vertices.Length; i++)
            {
                if (weights[i].boneIndex0 != index) continue;
                var p = vertices[i];
                x += p.x;
                y += p.y;
                z += p.z;
                count++;
            }
            if (count < 3) return default;
            return new ResponseAnchor(index, new Vector3((float)(x / count), (float)(y / count), (float)(z / count)));
        }
    }

    internal sealed partial class SculptedActor
    {
        readonly Transform _torso;
        readonly Vector3 _torsoPoint;

        static Transform Chest(Transform[] joints)
        {
            foreach (var joint in joints)
                if (joint.name == "Chest") return joint;
            return null;
        }

        internal bool ResponsePoint(out Vector3 centre)
        {
            centre = default;
            if (!_ready || _hidden <= 0 || _opacity <= 0 || _deathAt >= 0 || !Root.gameObject.activeInHierarchy)
                return false;
            var origin = Root.position;
            if (_torso)
            {
                // The rig already contains the same ground pitch as the camera.
                // Keep contact ink on the projected plane with the actor's depth.
                var at = _torso.TransformPoint(_torsoPoint);
                at.z = origin.z;
                if ((at - origin).sqrMagnitude < 9f)
                {
                    centre = at;
                    return true;
                }
            }
            // Unknown or temporarily unreadable fittings keep the delivered chest.
            // A zero height is a valid origin for the flat combat model.
            if (!(BrushChest >= 0f && BrushChest < 3f)) return false;
            centre = origin + Vector3.up * BrushChest;
            return true;
        }
    }
}
