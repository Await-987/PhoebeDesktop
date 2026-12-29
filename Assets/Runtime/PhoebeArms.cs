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
                elbow=Segment("armEnd");lower=Segment("armBand");
                shoulderInk=shoulder.t.GetComponentInChildren<SpriteRenderer>();
                upperInk=upper.t.GetComponentInChildren<SpriteRenderer>();
                elbowInk=elbow.t.GetComponentInChildren<SpriteRenderer>();
                lowerInk=lower.t.GetComponentInChildren<SpriteRenderer>();
                layer=outline?12:13;
            }
            internal void Tuck(bool behind,bool landing,bool supporting)
            {
                // A single continuous ink pass from shoulder to cuff avoids
                // drawing a second dark outline through the elbow.
                int upperOrder=landing?(supporting?layer-4:layer-7):behind?layer-7:InkOrder(layer);
                int lowerOrder=landing?upperOrder:InkOrder(layer);
                if(shoulderInk.sortingOrder!=upperOrder)
                    shoulderInk.sortingOrder=upperInk.sortingOrder=upperOrder;
                if(elbowInk.sortingOrder!=lowerOrder)
                    elbowInk.sortingOrder=lowerInk.sortingOrder=lowerOrder;
            }
            internal void Draw(Vector2 a,Vector2 b,float angle1,float angle2,float length1,float length2)
            {
                shoulder.Pose(0,a.x-440,a.y-700,width,width);
                upper.Pose(angle1,a.x-440,a.y-700,width,length1*.01f);
                elbow.Pose(0,b.x-440,b.y-700,width,width);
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
            readonly Bone root,rest,grasp,palm,bookMitt;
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
                bookMitt=rig.Part(root,"mitt",215,790,16,0,0,right);
                Lower();
            }

            internal void Lower(){root.Show(false);rest.Show(true);}
            internal void SupportBook(Vector2 edge,float lift,float opened)
            {
                // Both cuffs stay below the fingers. Swing the elbows out first,
                // then tuck them below the book as the cover tilts up.
                var elbow=edge+new Vector2(side*Lerp(83,89,opened),Lerp(38,25,opened));
                Reach(edge,elbow,lift,size:.96f,seam:shoulder+new Vector2(side*32,5)*lift);
            }

            internal void Reach(Vector2 goal,Vector2 pole,float lift,bool outside=false,bool openHand=false,float size=1,
                                Vector2? seam=null)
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
                bool reading=rig.previousAct==Act.Read;
                var anchor=seam??shoulder+(hat?new Vector2(17*side,34):Vector2.zero)*lift;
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
                bool landing=HeroPose(rig.previousAct);
                border.Tuck(tuck,landing,seam.HasValue);cloth.Tuck(tuck,landing,seam.HasValue);
                border.Draw(anchor,elbow,a,b,len,cuff);
                cloth.Draw(anchor,elbow,a,b,len,cuff);
                bool fan=openHand&&lift>.34f;
                grasp.Show(!fan&&!reading);palm.Show(fan);bookMitt.Show(reading);
                var glove=reading?bookMitt:fan?palm:grasp;
                // The book mitten points up in the drawing and the normal fist
                // points down. The mirrored thumbs face the spine on both sides.
                glove.Pose(reading?b+180*side:b,hand.x-glove.origin.x,hand.y-glove.origin.y,size,size);
#if UNITY_EDITOR
                CheckJoints(anchor,elbow,hand,glove,goal,lift,span);
#endif
            }
#if UNITY_EDITOR
            internal bool Active=>root.t.gameObject.activeSelf;
            internal Vector2 Position {get;private set;}
            float elbowAngle;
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
                if(!Active||!bookMitt.t.gameObject.activeInHierarchy||rest.t.gameObject.activeSelf||
                   grasp.t.gameObject.activeSelf||palm.t.gameObject.activeSelf)
                    throw new System.Exception("The book needs exactly one grip per arm.");
                // Check the rendered cuff, not just the requested palm target.
                var center=book.t.InverseTransformPoint(bookMitt.t.position);
                var cuff=book.t.InverseTransformPoint(bookMitt.t.TransformPoint(0,-48,0));
                if(Abs(center.x*side-205)>1||center.y< -35||center.y> -13||cuff.y>=center.y)
                    throw new System.Exception($"Book grip or wrist inverted at {center}, cuff {cuff}");
                if(elbowAngle<20)
                    throw new System.Exception($"Forearm folded into the reading sleeve: {elbowAngle} degrees");
            }
            void CheckJoints(Vector2 a,Vector2 b,Vector2 c,Bone glove,Vector2 goal,float lift,float span)
            {
                Position=c;
                elbowAngle=Vector2.Angle(a-b,c-b);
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
