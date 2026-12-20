using System;
using System.Collections.Generic;
using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>A burial archer for the named Warren hunt. The rig, stance, release, defeat and hit reactions
    /// belong to the confirmed regional bow elite. A single fitted skin changes the appearance only.</summary>
    internal sealed partial class QuestCarving
    {
        const int Bone = 0xffedbd, ShadowBone = 0xc9a579, Mantle = 0x145344,
            Hem = 0x29886a, Slit = 0x20182c, Yew = 0x79372f, Venom = 0xd7ff3a;

        // Each surface is authored in its joint's local space, like FieldRig. Keep
        // the original projectile timing and line of fire, even during a turn.
        internal static Mesh BarrowArcher(FieldRig.Index rig)
        {
            if (rig.id != "RatOgre") return null;
            var c = new Cut();
            var weights = new List<BoneWeight>();
            var glints = new List<Vector4>();
            bool Part(string node, Action<Cut> draw)
            {
                int joint = Array.IndexOf(rig.nodes, node);
                if (joint < 0) return false;
                draw(c);
                c.Bind(joint, node, weights, glints);
                return true;
            }
            if (!Part("Hunched mass", Archer) ||
                !Part("Braced leg", p => Greave(p, -1)) || !Part("Braced leg.001", p => Greave(p, 1)) ||
                !Part("Giant arm", p => Arm(p, -1)) || !Part("Giant arm.001", p => Arm(p, 1)) ||
                !Part("Root launcher grip", Crossbow) ||
                !Part("Launcher cord L", p => StringHalf(p, 1)) || !Part("Launcher cord R", p => StringHalf(p, -1)) ||
                !Part("Launcher bolt", Bolt) || !Part("Tail", Train)) return null;
            return c.Skin(rig.nodes.Length, weights, glints);
        }

        sealed partial class Cut
        {
            public void Bind(int joint, string node, List<BoneWeight> weights, List<Vector4> glints)
            {
                for (int i = weights.Count; i < _points.Count; i++)
                {
                    weights.Add(new BoneWeight { boneIndex0 = joint, weight0 = 1 });
                    var tint = _tints[i];
                    bool lit = (tint.r << 16 | tint.g << 8 | tint.b) == Venom;
                    float mask = PreparationPigment.Weight(node, _points[i]);
                    glints.Add(lit ? new Vector4(.36f, .79f, .012f, mask) : new Vector4(0, 0, 0, mask));
                }
            }

            public Mesh Skin(int joints, List<BoneWeight> weights, List<Vector4> glints)
            {
                var bind = new Matrix4x4[joints];
                for (int i = 0; i < joints; i++) bind[i] = Matrix4x4.identity;
                var mesh = new Mesh { name = "The Barrow Archer" };
                mesh.SetVertices(_points);
                mesh.SetNormals(_normals);
                SrgbMeshColors.Upload(mesh, _tints.ToArray(), new Color[_points.Count]);
                mesh.SetUVs(0, glints);
                mesh.SetTriangles(_triangles, 0);
                mesh.bindposes = bind;
                mesh.boneWeights = weights.ToArray();
                mesh.UploadMeshData(true);
                return mesh;
            }
        }

        static void Archer(Cut c)
        {
            // A broken mantle behind the ribs keeps the chest legible in moss
            // and makes the same spine visible from the overhead camera.
            c.Gem(V(0, .27f, -.04f), V(.42f, .48f, .46f), Slit, 9);
            c.Gem(V(0, .2f, -.31f), V(.455f, .46f, .29f), Mantle, 9);
            c.Gem(V(0, .005f, -.16f), V(.44f, .16f, .36f), Yew);
            c.Shaft(V(0, .05f, -.59f), V(0, .57f, -.46f), .065f, .085f, ShadowBone);
            c.Shaft(V(0, .57f, -.46f), V(0, .78f, .03f), .085f, .072f, Bone);
            for (int j = 0; j < 4; j++)
            {
                float y = .22f + .133f * j;
                float z = -.61f + .034f * j * j;
                float width = .4f - .018f * Mathf.Abs(j - 2);
                c.Box(V(0, y, z), V(.135f, .103f, .15f), Bone);
                for (int i = -1; i <= 1; i += 2)
                {
                    var rib = V(i * width * .79f, y - .075f, z + .11f);
                    c.Rod(V(0, y, z), rib, .047f, Bone);
                    c.Shaft(rib, V(i * width, y - .12f, z + .34f), .047f, .033f, ShadowBone);
                    c.Shaft(V(i * width, y - .12f, z + .34f), V(i * .11f, y - .13f, .36f), .033f, .052f, Bone);
                }
            }
            // Deep sockets, ivory brow, notched jaw and the Warren's green.
            c.Gem(V(0, .61f, .29f), V(.465f, .35f, .47f), Mantle, 9);
            c.Gem(V(0, .57f, .63f), V(.38f, .38f, .344f), Hem, 9);
            c.Gem(V(0, .565f, .74f), V(.326f, .342f, .315f), Bone, 10);
            c.Box(V(0, .374f, .86f), V(.41f, .176f, .32f), ShadowBone);
            c.Gem(V(0, .504f, 1.038f), V(.053f, .066f, .04f), Slit);
            for (int i = -1; i <= 1; i += 2)
            {
                c.Gem(V(i * .15f, .619f, .996f), V(.122f, .127f, .072f), Slit);
                c.Gem(V(i * .134f, .617f, 1.057f), V(.044f, .051f, .026f), Venom);
                c.Box(V(i * .157f, .757f, .974f), V(.268f, .079f, .142f), Pearl, 16 * i);
                c.Gem(V(i * .308f, .664f, .65f), V(.069f, .128f, .114f), Gold);
                c.Shaft(V(i * .047f, .443f, 1.02f), V(i * .047f, .302f, 1.041f), .05f, .04f, Pearl, 4);
                c.Box(V(i * .143f, .409f, 1.018f), V(.078f, .085f, .059f), Bone);
            }
            c.Rod(V(0, .89f, .38f), V(0, .889f, .64f), .052f, Gold);
            c.Gem(V(0, .95f, .548f), V(.079f, .073f, .097f), Venom);
        }

        static void Greave(Cut c, int side)
        {
            c.Gem(V(0, 0, 0), V(.216f, .177f, .242f), Mantle);
            var knee = V(.06f * side, -.22f, .065f);
            c.Rod(V(0, .01f), knee, .098f, ShadowBone);
            c.Gem(knee, V(.132f, .111f, .139f), Gold);
            c.Rod(knee, V(.053f * side, -.442f, -.047f), .072f, Bone);
            c.Gem(V(.05f * side, -.454f, .045f), V(.19f, .102f, .277f), Slit);
            c.Box(V(.05f * side, -.478f, .18f), V(.29f, .122f, .18f), Mantle);
        }

        static void Arm(Cut c, int side)
        {
            var elbow = V(.198f * side, -.311f, .04f);
            var grip = V(.006f * side, -.474f, .38f);
            c.Rod(V(0, .06f), elbow, .091f, ShadowBone);
            c.Gem(V(.07f * side, .06f), V(.262f, .204f, .27f), Brass);
            c.Gem(V(.081f * side, .097f), V(.262f, .196f, .282f), Mantle);
            c.Gem(elbow, V(.115f, .121f, .118f), Bone);
            foreach (float dy in new[] { -.052f, .052f })
                c.Rod(elbow + Vector3.up * dy, grip, .047f, Bone);
            c.Shaft(Vector3.Lerp(elbow, grip, .63f), grip, .124f, .086f, Yew);
            c.Gem(grip, V(.108f, .123f, .124f), Bone);
        }

        static void Crossbow(Cut c)
        {
            c.Box(V(0, -.025f, .035f), V(.167f, .148f, .65f), Yew);
            c.Box(V(0, .019f, .21f), V(.23f, .149f, .146f), Brass);
            for (int i = -1; i <= 1; i += 2)
            {
                var bend = V(i * .5f, .084f, .223f);
                var tip = V(i * .781f, .198f, -.01f);
                c.Shaft(V(0, 0, .278f), bend, .087f, .068f, Yew);
                c.Shaft(bend, tip, .074f, .039f, Bone);
                c.Gem(tip, V(.047f, .063f, .062f), Brass);
            }
        }

        static void StringHalf(Cut c, int side) =>
            c.Rod(Vector3.zero, V(.78f * side, -.18f, -.21f), .014f, Light, 4);

        static void Bolt(Cut c)
        {
            c.Rod(V(0, .032f), V(0, .032f, .79f), .021f, Light);
            c.Shaft(V(0, .032f, .79f), V(0, .032f, .976f), .062f, 0, Venom, 4);
        }

        static void Train(Cut c)
        {
            var fold = V(-.215f, -.244f, -.324f);
            c.Shaft(Vector3.zero, fold, .096f, .127f, Hem, 4);
            c.Shaft(fold, V(-.626f, -.36f, -.402f), .13f, .018f, Mantle, 4);
        }
    }
}
