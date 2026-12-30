using UnityEngine;
using static UnityEngine.Mathf;

namespace Phoebe
{
    internal sealed partial class PhoebeRig
    {
        // Arm coordinates are on the coat. The elbow is shared by both sections.
        sealed class Sleeve
        {
            readonly Bone shoulder,upper,elbow,lower;
            readonly SpriteRenderer shoulderInk,upperInk,elbowInk,lowerInk;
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
                elbow=Segment(outline?"armEnd":"armFold");lower=Segment("armBand");
                shoulderInk=shoulder.t.GetComponentInChildren<SpriteRenderer>();
                upperInk=upper.t.GetComponentInChildren<SpriteRenderer>();
                elbowInk=elbow.t.GetComponentInChildren<SpriteRenderer>();
                lowerInk=lower.t.GetComponentInChildren<SpriteRenderer>();
                layer=outline?12:13;
            }
            internal void Tuck(bool behindFace,bool supporting)
            {
                // Seat the shoulder between the rear sash and the coat. Only the
                // planted arm needs to cross the coat beneath the chin.
                int upperOrder=supporting?layer-4:layer-7;
                int lowerOrder=behindFace?upperOrder:InkOrder(layer);
                if(shoulderInk.sortingOrder!=upperOrder)
                    shoulderInk.sortingOrder=upperInk.sortingOrder=upperOrder;
                if(elbowInk.sortingOrder!=lowerOrder)
                    elbowInk.sortingOrder=lowerInk.sortingOrder=lowerOrder;
            }
            internal void Draw(Vector2 a,Vector2 b,float angle1,float angle2,float length1,float length2)
            {
                shoulder.Pose(0,a.x-440,a.y-700,width,width);
                upper.Pose(angle1,a.x-440,a.y-700,width,length1*.01f);
                elbow.Pose(angle1,b.x-440,b.y-700,width,width);
                lower.Pose(angle2,b.x-440,b.y-700,width,length2*.01f);
            }
#if UNITY_EDITOR
            internal void VerifyVertical(Transform floor,float x)
            {
                var top=floor.InverseTransformPoint(shoulder.t.position);
                var bend=floor.InverseTransformPoint(elbow.t.position);
                var wrist=floor.InverseTransformPoint(lower.t.TransformPoint(0,-100,0));
                if(Abs(top.x-x)>.1f||Abs(bend.x-x)>.1f||Abs(wrist.x-x)>.1f||
                   top.y<=bend.y||bend.y<=wrist.y)
                    throw new System.Exception($"Bent supporting sleeve: {top}, {bend}, {wrist}");
            }
#endif
        }

        sealed class Arm
        {
            readonly Bone root,rest,grasp,palm,bookMitt,bookSleeve;
            readonly PhoebeRig rig;
            readonly Sleeve border,cloth;
            internal readonly Vector2 Shoulder;
            readonly int side;
            internal Arm(PhoebeRig rig,bool right)
            {
                this.rig=rig;
                side=right?1:-1;
                Shoulder=new Vector2(446+side*96,682);
                rest=right?rig.handR:rig.handL;
                root=rig.Part(rig.coat,right?"Right arm":"Left arm",440,700);
                border=new Sleeve(rig,root,true);
                cloth=new Sleeve(rig,root,false);
                grasp=rig.Part(root,"grasp",440,700,16,0,0,right);
                palm=rig.Part(root,"openMitt",440,700,16,0,0,!right);
                bookSleeve=rig.Part(rig.coat,"bookSleeve",338,690,6,right?217:0,0,right);
                bookMitt=rig.Part(rig.coat,"bookMitt",215,790,16,0,0,right);
                Lower();
            }

            internal void Lower()
            {
                root.Show(false);bookMitt.Show(false);bookSleeve.Show(false);rest.Show(true);
            }
            internal void SupportBook(Vector2 edge,float lift,float tilt)
            {
                if(lift<=.005f){Lower();return;}
                root.Show(false);rest.Show(false);
                // Fold the sleeves into the coat before the cover appears. The
                // mitts follow its edges without inheriting its foreshortening.
                bookSleeve.Show(lift<1);
                if(lift<1)bookSleeve.Pose(-side*14*lift,-side*88*lift*lift,0,1,1-.28f*lift);
                var hand=Vector2.Lerp(new Vector2(side<0?263:630,893),edge,lift);
                bookMitt.Show(true);
                bookMitt.Pose(tilt+side*Lerp(163,73,lift),hand.x-bookMitt.origin.x,hand.y-bookMitt.origin.y,.89f,.89f);
#if UNITY_EDITOR
                Position=hand;
#endif
            }

            internal void Reach(Vector2 goal,Vector2 pole,float lift,bool outside=false,bool openHand=false,float size=1,
                                Vector2? seam=null,bool behindFace=false)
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
                var anchor=seam??Shoulder;
                var upper=pole-anchor;
                float upperAim=Atan2(upper.x*side,upper.y)*Rad2Deg;
                float lowerAim=Atan2(fore.x*side,fore.y)*Rad2Deg;
                if(outside&&lowerAim< -140)lowerAim+=360;
                if(!outside&&lowerAim>145)lowerAim-=360;
                // Match the hanging glove when the inset shoulder starts to lift.
                float a=side*Lerp(30,upperAim,lift);
                float b=side*Lerp(18,lowerAim,lift);
                float len=Lerp(108,upper.magnitude,lift);
                float span=Lerp(119,target,lift);
                var elbow=anchor+new Vector2(Sin(a*Deg2Rad),Cos(a*Deg2Rad))*len;
                var hand=elbow+new Vector2(Sin(b*Deg2Rad),Cos(b*Deg2Rad))*span;
                float cuff=span-48*size;
                border.Tuck(behindFace,seam.HasValue);cloth.Tuck(behindFace,seam.HasValue);
                border.Draw(anchor,elbow,a,b,len,cuff);
                cloth.Draw(anchor,elbow,a,b,len,cuff);
                bool fan=openHand&&lift>.34f;
                grasp.Show(!fan);palm.Show(fan);
                var glove=fan?palm:grasp;
                glove.Pose(b,hand.x-glove.origin.x,hand.y-glove.origin.y,size,size);
#if UNITY_EDITOR
                CheckJoints(anchor,elbow,hand,glove,goal,lift,span);
#endif
            }
#if UNITY_EDITOR
            internal bool Active=>root.t.gameObject.activeSelf||bookMitt.t.gameObject.activeSelf;
            internal Vector2 Position {get;private set;}
            internal void VerifySupport(float x,bool grounded)
            {
                var floor=rig.front.t;
                var center=floor.InverseTransformPoint(grasp.t.position);
                var bottom=floor.InverseTransformPoint(grasp.t.TransformPoint(0,-46.56f,0));
                border.VerifyVertical(floor,x);
                if(!Active||!grasp.t.gameObject.activeInHierarchy||Abs(center.x-x)>.1f||Abs(bottom.x-x)>.1f||
                   bottom.y<-.1f||grounded&&Abs(bottom.y)>.1f)
                    throw new System.Exception($"Support fist at {center}, knuckles at {bottom}");
            }
            internal void VerifyBookGrip(Bone book)
            {
                if(!bookMitt.t.gameObject.activeInHierarchy||rest.t.gameObject.activeSelf||
                   root.t.gameObject.activeSelf||bookSleeve.t.gameObject.activeSelf)
                    throw new System.Exception("Only the mitts should be visible at the book edges.");
                var center=book.t.InverseTransformPoint(bookMitt.t.position);
                var fingers=book.t.InverseTransformPoint(bookMitt.t.TransformPoint(0,36,0));
                var scale=bookMitt.t.localScale;
                if(Abs(center.x*side-205)>1||center.y< -35||center.y> -13||
                   (fingers.x-center.x)*side>=0||Abs(Abs(scale.x)-scale.y)>.001f)
                    throw new System.Exception($"Book grip stretched or misplaced at {center}");
            }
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
