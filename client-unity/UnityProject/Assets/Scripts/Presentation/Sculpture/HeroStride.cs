using System;
using UnityEngine;

namespace Roguehalla.Client
{
    /// <summary>Pose on a presented path. This class cannot move the game root.
    /// Travel is expressed in the facing basis, in visual metres per second.</summary>
    public sealed class HeroStride
    {
        readonly Transform actor,hip,spine;
        readonly Leg right,left;
        readonly float height;
        public float MaxReachError{get;private set;}
        public float Drop{get;private set;}
        public Transform Right=>right.foot;
        public Transform Left=>left.foot;
        public bool RightDown=>right.down;
        public bool LeftDown=>left.down;

        public HeroStride(BrushFighter f)
        {
            actor=f.transform;
            hip=Joint(f,"Hips");
            spine=Joint(f,"Spine");
            var bones=f.body.bones;
            var bind=f.body.sharedMesh.bindposes;
            height=Rest(bones,bind,hip).y;
            right=new Leg(f,bones,bind,".R",1);
            left=new Leg(f,bones,bind,".L",-1);
        }
        static Transform Joint(BrushFighter f,string name)
        {
            foreach(var t in f.joints)if(t.name==name)return t;
            throw new ArgumentException(name);
        }
        static Vector3 Rest(Transform[] bones,Matrix4x4[] bind,Transform t)
        {
            for(int i=0;i<bones.Length;i++)
                if(bones[i]==t)return bind[i].inverse.MultiplyPoint3x4(Vector3.zero);
            throw new ArgumentException(t.name);
        }
        // Select a cadence from leg reach, gait and side travel. No gameplay speed is invented.
        public float Cycle(Vector3 travel)
        {
            travel.y=0;
            float speed=travel.magnitude;
            float side=Mathf.Abs(travel.x)/Mathf.Max(speed,.001f);
            float stride=Mathf.Lerp(1.31f,1.93f,Mathf.InverseLerp(1,4.5f,speed))*Mathf.Sqrt(height/.90f);
            return Mathf.Clamp(stride*(1-.135f*side)/Mathf.Max(.01f,speed),.282f,.86f);
        }
        float cursor;
        internal float Phase => cursor;
        bool tracking;
        Vector3 filtered, priorOrigin;
        public void Reset()
        {
            cursor=0;tracking=false;
            filtered=Vector3.zero;
            right.Forget();left.Forget();
        }
        // Use only the rendered displacement on the presentation plane. Feet may
        // give up a plant on a sharp cut. They never drag the actor toward it.
        public void Follow(Vector3 worldVelocity,float elapsed,bool cut=false,float weight=1)
        {
            if(cut||elapsed>.12f||elapsed<0)Reset();
            float dt=Mathf.Max(0,Mathf.Min(.12f,elapsed));
            // A displayed actor travels on the screen plane, while its skeleton stands
            // on a pitched floor. Carry the prior plant through that depth change only.
            var origin=actor.position;
            if(tracking)
            {
                Vector3 shift=origin-priorOrigin-worldVelocity*dt;
                right.Rebase(shift);left.Rebase(shift);
            }
            priorOrigin=origin;
            filtered=tracking?Vector3.Lerp(filtered,worldVelocity,1-Mathf.Exp(-dt*23f)):worldVelocity;
            Vector3 local=actor.InverseTransformDirection(filtered);
            local.y=0;
            local=Vector3.ClampMagnitude(local,1.68f/.282f);
            cursor=Mathf.Repeat(cursor+dt/Cycle(local),1);
            tracking=true;
            Solve(local,cursor,weight,dt);
        }
        public void Apply(Vector3 localVelocity,float phase,float strength=1)
        {
            Reset();
            Solve(localVelocity,phase,strength,-1);
        }
        void Solve(Vector3 localVelocity,float phase,float strength,float dt)
        {
            localVelocity.y=0;
            float speed=localVelocity.magnitude;
            Drop=0;MaxReachError=0;
            if(speed<.01f||strength<=0){right.Forget();left.Forget();return;}
            float mix=Mathf.Clamp01(strength)*Mathf.SmoothStep(0,1,speed/.38f);
            Vector3 dir=localVelocity/speed;
            float turn=dir.x*(66*dir.z+19*dir.x*dir.x);
            float cycle=Cycle(localVelocity),run=Mathf.SmoothStep(0,1,(speed-1.1f)/3.4f);
            float support=Mathf.Lerp(.565f,.302f,run);
            float hop=(.05f+.10f*run)*height;
            float baseY=hip.localPosition.y;
            // Preserve the counterturn of the rib cage while the pelvis leads the feet.
            var spineRotation=spine.rotation;
            var hips=Quaternion.Euler(0,turn+Mathf.Sin(phase*2*Mathf.PI)*4,0);
            hip.localRotation=Quaternion.Slerp(hip.localRotation,hips*hip.localRotation,mix);
            spine.rotation=spineRotation;
            var pos=hip.localPosition;
            pos.x*=1-.67f*mix;
            pos.z*=1-.75f*mix;
            pos.y+=mix*(.006f-.016f*Mathf.Cos((phase-.15f)*Mathf.PI*4));
            hip.localPosition=pos;
            var angle=Quaternion.Euler(0,turn,0);
            Vector3 displacement=localVelocity*cycle;
            right.Place(actor,phase,support,displacement,hop,angle,mix);
            left.Place(actor,phase+.5f,support,displacement,hop,angle,mix);
            if(dt>=0){right.Track(actor,dt);left.Track(actor,dt);}
            float lower=Mathf.Max(0,Mathf.Max(right.Lower(actor),left.Lower(actor)));
            pos.y-=lower;hip.localPosition=pos;
            Drop=baseY-pos.y;
            MaxReachError=Mathf.Max(right.Bend(actor),left.Bend(actor));
        }

        sealed class Leg
        {
            public readonly Transform thigh,shin,foot;
            public bool down;
            readonly Vector3 home,upper,lower;
            readonly float u,l,sign;
            Vector3 target,pole;
            Quaternion sole;
            public Leg(BrushFighter f,Transform[] bones,Matrix4x4[] bind,string suffix,float side)
            {
                thigh=Joint(f,"Thigh"+suffix);shin=Joint(f,"Shin"+suffix);foot=Joint(f,"Foot"+suffix);
                sign=side;
                home=Rest(bones,bind,foot);
                upper=Rest(bones,bind,shin)-Rest(bones,bind,thigh);lower=home-Rest(bones,bind,shin);
                u=upper.magnitude;l=lower.magnitude;
            }
            public void Place(Transform root,float clock,float support,Vector3 distance,float hop,Quaternion bearing,float mix)
            {
                float t=Mathf.Repeat(clock,1);
                down=t<=support && mix>.999f;
                float rise=Mathf.Clamp01((t-support)/(1-support));
                float step=Mathf.SmoothStep(0,1,rise);
                float curve=Mathf.Sin(Mathf.PI*rise);
                // At constant speed the derivative of the stance term cancels root travel exactly.
                Vector3 offset=distance*(support*.5f-t+step);
                var footRest=home;footRest.z*=.38f;
                var goal=bearing*footRest+offset;
                goal.y=home.y+hop*curve*curve;
                pole=bearing*new Vector3(.27f*sign,.01f,1f);
                var facing=bearing*Quaternion.Euler(14*curve*curve*Mathf.Sin(2*Mathf.PI*rise),sign*3.2f,0);
                target=Vector3.Lerp(root.InverseTransformPoint(foot.position),goal,mix);
                sole=Quaternion.Slerp(foot.rotation,root.rotation*facing,mix);
            }
            Vector3 anchor;
            Quaternion footprint;
            bool locked,hasGoal,skipped;
            public void Rebase(Vector3 shift){if(hasGoal)anchor+=shift;}
            public void Forget(){locked=hasGoal=skipped=down=false;}
            public void Track(Transform root,float dt)
            {
                Vector3 requested=root.TransformPoint(target);
                if(!down)skipped=false;
                if(down&&locked)
                {
                    Vector3 initial=target;
                    target=root.InverseTransformPoint(anchor);
                    // A reversal or pivot can pull the planted leg past its reach.
                    // Take a short adjustment step before it could collapse.
                    if(Lower(root)<.135f&&Vector3.Distance(requested,anchor)<.38f)
                    {sole=footprint;return;}
                    target=initial;skipped=true;
                }
                if(skipped)down=false;
                if(hasGoal)
                {
                    float cap=(down?7.1f:9.1f)*dt;
                    var next=Vector3.MoveTowards(anchor,requested,cap);
                    var prev=target;
                    target=root.InverseTransformPoint(next);
                    if(Lower(root)>.135f)target=prev;
                    sole=Quaternion.RotateTowards(footprint,sole,980f*dt);
                }
                anchor=root.TransformPoint(target);footprint=sole;
                hasGoal=true;locked=down;
            }
            public float Lower(Transform root)
            {
                var d=target-root.InverseTransformPoint(thigh.position);
                float reach=u+l-(hasGoal ? .026f : .00012f);
                return -d.y-Mathf.Sqrt(Mathf.Max(.000001f,reach*reach-d.x*d.x-d.z*d.z));
            }
            public float Bend(Transform root)
            {
                Vector3 start=root.InverseTransformPoint(thigh.position);
                Vector3 delta=target-start;
                Vector3 axis=delta.normalized;
                float d=Mathf.Clamp(delta.magnitude,Mathf.Abs(u-l)+.0001f,u+l-.0001f);
                Vector3 forward=Vector3.ProjectOnPlane(pole,axis).normalized;
                float along=(u*u-l*l+d*d)/(2*d);
                float outwards=Mathf.Sqrt(Mathf.Max(0,u*u-along*along));
                Vector3 knee=start+axis*along+forward*outwards;
                // Preserve the hip basis through the same two shortest arcs as the baked rig.
                Quaternion parent=thigh.parent.localRotation;
                Quaternion thighTurn=Quaternion.FromToRotation(parent*upper,knee-start)*parent;
                thigh.rotation=root.rotation*thighTurn;
                Vector3 calf=thighTurn*lower;
                shin.rotation=root.rotation*Quaternion.FromToRotation(calf,target-knee)*thighTurn;
                foot.rotation=sole;
                return (root.InverseTransformPoint(foot.position)-target).magnitude;
            }
        }
    }
}
