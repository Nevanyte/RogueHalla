using System;
using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Select a presentation clip without changing the committed aim or observed root.</summary>
    public sealed class WeaponPose
    {
        readonly BrushFighter hero;
        public readonly HeroStride feet;
        public readonly Transform pelvis,head,chest;
        public readonly Transform root;
        public BrushFighter.Exposure Clip{get;private set;}
        public int Stroke{get;private set;}
        public Vector3 LocalTravel{get;private set;}
        public float Cycle{get;private set;}
        public WeaponPose(BrushFighter fig)
        {
            hero=fig;root=fig.transform;feet=new HeroStride(fig);
            foreach(var t in fig.joints)
            {
                switch(t.name)
                {
                    case "Chest":chest=t;break;
                    case "Head":head=t;break;
                    case "Hips":pelvis=t;break;
                }
            }
        }
        public static string Pick(int role,string gear,int ordinal,Vector3 move)
        {
            string variation=ordinal==2?"Third":ordinal==1?"Second":"";
            string key=gear+variation;
            if(role!=0||gear!="Sword"||move.sqrMagnitude<.025f)return key;
            if(move.z<-.555f*Mathf.Abs(move.x))return key+"Back";
            if(Mathf.Abs(move.x)>.52f*Mathf.Abs(move.z))return key+(move.x>0?"Right":"Left");
            return key;
        }
        public void Select(string gear,int ordinal,Vector3 travel)
        {
            Stroke=ordinal;Clip=hero.Find(Pick(hero.identity,gear,ordinal,travel));
            LocalTravel=travel;
            Cycle=feet.Cycle(travel);
        }
        public Vector3 Tip
        {
            get
            {
                switch(Clip.arm)
                {
                    case "Sword":return hero.right.TransformPoint(new Vector3(-.055f,1.114f,0));
                    case "Axe":return hero.right.TransformPoint(new Vector3(-.29f,.83f,0));
                    case "Shield":return hero.left.TransformPoint(Vector3.forward*.18f);
                    case "Bow":return hero.nock.TransformPoint(Vector3.forward*.837f);
                    case "Wand":return hero.right.TransformPoint(Vector3.up*.84f);
                    default:return hero.right.position;
                }
            }
        }
        // Caller supplies the already presented position, orientation and normalized
        // stride clock. No movement or attack decisions are made by the rig.
        public void Draw(float time,float stride)
        {
            hero.Show(Clip,time);
            feet.Apply(LocalTravel,stride);
        }
    }
}
