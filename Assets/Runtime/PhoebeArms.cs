using UnityEngine;
using static UnityEngine.Mathf;

namespace Phoebe
{
    internal sealed partial class PhoebeRig
    {
        // Arm coordinates are on the coat. The elbow is shared by both sections.
        // Draw the whole silhouette first and the ivory inset second, so the
        // joint is round even at a tight bend and no dark seam cuts it in two.
        sealed class Sleeve
        {
            readonly Bone shoulder,upper,elbow,lower;
            readonly SpriteRenderer shoulderInk,upperInk;
            readonly int layer;
            readonly float width;
            internal Sleeve(PhoebeRig rig,Bone root,bool outline)
            {
                width=outline?.98f:.69f;
                Bone Segment(string piece)
                {
                    var part=rig.Part(root,piece,440,700,outline?12:13);
                    part.t.GetComponentInChildren<SpriteRenderer>().color=outline?
                        new Color32(33,14,17,255):new Color32(255,254,250,255);
                    return part;
                }
                shoulder=Segment("armEnd");upper=Segment("armBand");
                elbow=Segment("armEnd");lower=Segment("armBand");
                shoulderInk=shoulder.t.GetComponentInChildren<SpriteRenderer>();
                upperInk=upper.t.GetComponentInChildren<SpriteRenderer>();
                layer=outline?12:13;
            }
            internal void Tuck(bool behind)
            {
                int z=behind?layer-7:layer;
                if(shoulderInk.sortingOrder!=z)shoulderInk.sortingOrder=upperInk.sortingOrder=z;
            }
            internal void Draw(Vector2 a,Vector2 b,float angle1,float angle2,float length1,float length2)
            {
                shoulder.Pose(0,a.x-440,a.y-700,width,width);
                upper.Pose(angle1,a.x-440,a.y-700,width,length1*.01f);
                elbow.Pose(0,b.x-440,b.y-700,width,width);
                lower.Pose(angle2,b.x-440,b.y-700,width,length2*.01f);
            }
        }

        sealed class Arm
        {
            readonly Bone root,rest,grasp,palm;
            readonly PhoebeRig rig;
            readonly Sleeve border,cloth;
            readonly Vector2 shoulder;
            readonly int side;
            internal Arm(PhoebeRig rig,bool right)
            {
                this.rig=rig;
                side=right?1:-1;
                shoulder=new Vector2(right?568:324,696);
                rest=right?rig.handR:rig.handL;
                root=rig.Part(rig.coat,right?"Right arm":"Left arm",440,700);
                border=new Sleeve(rig,root,true);
                cloth=new Sleeve(rig,root,false);
                grasp=rig.Part(root,"grasp",440,700,16,0,0,right);
                palm=rig.Part(root,"openMitt",440,700,16,0,0,!right);
                Lower();
            }

            internal void Lower(){root.Show(false);rest.Show(true);}
            internal void Reach(Vector2 goal,Vector2 pole,float lift,bool outside=false,bool openHand=false,float size=1)
            {
                if(lift<=.005f){Lower();return;}
                root.Show(true);rest.Show(false);
                // Interpolate joint angles, never the chord from a hanging hand
                // to a raised hand. A straight line would pass through the elbow.
                Vector2 fore=goal-pole;
                float minimum=94*size;
                float target=Clamp(fore.magnitude,minimum,173);
                if(fore.sqrMagnitude<1)fore=new Vector2(-side,0);
                fore=fore.normalized*target;
                pole=goal-fore;
                bool hat=rig.previousAct==Act.GuardHat||rig.previousAct==Act.Lift;
                // As the chin dips, roll the shoulder seam down the side of the coat.
                var anchor=shoulder+(hat?new Vector2(17*side,34)*lift:Vector2.zero);
                var upper=pole-anchor;
                float upperAim=Atan2(upper.x*side,upper.y)*Rad2Deg;
                float lowerAim=Atan2(fore.x*side,fore.y)*Rad2Deg;
                if(outside&&lowerAim< -140)lowerAim+=360;
                if(!outside&&lowerAim>145)lowerAim-=360;
                float a=side*Lerp(22,upperAim,lift);
                float b=side*Lerp(13,lowerAim,lift);
                float len=Lerp(98,upper.magnitude,lift);
                float span=Lerp(119,target,lift);
                var elbow=anchor+new Vector2(Sin(a*Deg2Rad),Cos(a*Deg2Rad))*len;
                var hand=elbow+new Vector2(Sin(b*Deg2Rad),Cos(b*Deg2Rad))*span;
                float cuff=span-48*size;
                // When she falls forward her chin covers her shoulders, never
                // the supporting forearms.
                bool tuck=rig.previousAct==Act.Tumble||rig.previousAct==Act.Pounce;
                border.Tuck(tuck);cloth.Tuck(tuck);
                border.Draw(anchor,elbow,a,b,len,cuff);
                cloth.Draw(anchor,elbow,a,b,len,cuff);
                bool fan=openHand&&lift>.34f;
                grasp.Show(!fan);palm.Show(fan);
                var glove=fan?palm:grasp;
                glove.Pose(b,hand.x-440,hand.y-700,size,size);
#if UNITY_EDITOR
                CheckJoints(anchor,elbow,hand,glove,goal,lift,span);
#endif
            }
#if UNITY_EDITOR
            internal bool Active=>root.t.gameObject.activeSelf;
            internal Vector2 Position {get;private set;}
            void CheckJoints(Vector2 a,Vector2 b,Vector2 c,Bone glove,Vector2 goal,float lift,float span)
            {
                Position=c;
                var upper=(b-a).magnitude;
                if(upper<31||upper>205||span<90||span>175||!float.IsFinite(upper))
                    throw new System.Exception($"{rig.previousAct} arm out of range: {upper} / {span} at {b}, hand {c}, goal {goal}");
                if(lift>=1&&(c-goal).magnitude>1)
                    throw new System.Exception("Palm lost its target");
                if(Abs(Abs(glove.t.localScale.x)-glove.t.localScale.y)>.001f)
                    throw new System.Exception("Stretched glove");
            }
#endif
        }

        readonly Arm leftArm,rightArm;
        Vector2 CoatPoint(Bone surface,float x,float y)
        {
            Vector3 p=surface.t.TransformPoint(x-surface.origin.x,surface.origin.y-y,0);
            Vector3 q=coat.t.InverseTransformPoint(p);
            return coat.origin+new Vector2(q.x,-q.y);
        }

        void CoverMouth(bool right,float lift)
        {
            var lip=CoatPoint(face,422,597);
            (right?rightArm:leftArm).Reach(lip+new Vector2(right?19:-19,14),
                new Vector2(right?551:302,751),lift);
        }
    }
}
