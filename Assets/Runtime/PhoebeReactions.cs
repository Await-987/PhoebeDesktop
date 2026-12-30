using UnityEngine;
using static UnityEngine.Mathf;

namespace Phoebe
{
    internal sealed partial class PhoebeRig
    {
        Bone heldHeart;

        void DrawReaction(Act act,float age,float p,int dir,float blink,float drift)
        {
            bool joy=false, amazed=false, dizzy=false;
            switch(act)
            {
                case Act.HeartHands:
                {
                    // The mitts meet under the point of the heart before it blooms.
                    float lift=SmoothStep(0,1,Min(age/.47f,(1-p)/.2f));
                    float pop=Pulse(age,.68f,.19f)+.62f*Pulse(age,1.41f,.17f);
                    float hug=SmoothStep(0,1,(age-.47f)/.27f);
                    float gap=49+25*hug+5*pop;
                    float y=775-10*pop;
                    coat.Pose(drift,0,-12*pop);
                    face.Pose(drift+dir*(5*lift+2*pop),0,-12*lift);
                    leftArm.Reach(new Vector2(440-gap,y),new Vector2(268,816),lift,false,true,.94f);
                    rightArm.Reach(new Vector2(440+gap,y),new Vector2(612,816),lift,false,true,.94f);
                    if(heldHeart==null)heldHeart=Part(coat,"heartEye",311,514,17);
                    float size=SmoothStep(0,1,Min((age-.44f)/.25f,(.84f-p)/.12f))*(1.07f+.21f*pop);
                    heldHeart.Show(size>.01f);
                    heldHeart.Pose(0,129,228-11*pop,size,size);
                    joy=lift>.85f;
                    break;
                }
                case Act.Ride:
                {
                    float lift=SmoothStep(0,1,Min(age/.36f,(1-p)/.21f));
                    float swing=dir*lift*Sin(12*age);
                    coat.Pose(7*swing,10*swing,12*Abs(swing));
                    face.Pose(-3*swing,0,8*lift);
                    hat.Pose(3*swing,11*swing,-21*Abs(swing));
                    locks.Pose(-3*swing);
                    leftArm.Reach(new Vector2(138,493+15*swing),new Vector2(202,639),lift,true,true,.95f,behindFace:true);
                    rightArm.Reach(new Vector2(754,493-15*swing),new Vector2(690,639),lift,true,true,.95f,behindFace:true);
                    joy=p>.37f&&lift>.3f;
                    amazed=!joy;
                    break;
                }
                case Act.ReachUp:case Act.Snag:
                {
                    // Hold the same extension across takeoff. At the apex the
                    // fingertips sit about (dir * 60, -145) above the feet.
                    bool flying=act==Act.Snag;
                    float reach=flying?SmoothStep(0,1,(1-p)/.38f):SmoothStep(0,1,p/.74f);
                    float rise=flying?Sin(PI*p):0;
                    coat.Pose(0,dir*43*reach,-29*reach-9*rise);
                    face.Pose(dir*4*reach,-dir*34*reach,9*reach);
                    hat.Pose(-dir*2*reach,0,-9*rise);
                    // Lift from the toe, keeping the boot tops inside the coat.
                    float tuck=-14*reach-27*rise;
                    l.Pose(-12*reach-14*rise,dir*39*reach,tuck);
                    r.Pose(12*reach+14*rise,dir*39*reach,tuck);
                    var free=dir>0?leftArm:rightArm;
                    free.Reach(new Vector2(446-dir*(228+91*rise),884-115*rise),
                        new Vector2(446-dir*(169+30*rise),781-31*rise),reach,true,false,.97f,behindFace:true);
                    bool close=flying&&p>.5f;
                    var tip=new Vector2(446+dir*270,403);
                    var elbow=new Vector2(446+dir*246,563);
                    var arm=dir>0?rightArm:leftArm;
                    arm.Reach(tip,elbow,reach,true,!close,.96f,behindFace:true);
                    amazed=!close;
                    joy=close&&reach>.55f;
                    break;
                }
                case Act.SwirlSit:
                {
                    float sit=SmoothStep(0,1,Min((age-.36f)/.37f,(1-p)/.17f));
                    float land=Pulse(age,.78f,.2f);
                    float sway=Sin(age*8)*(1-.65f*sit)*(1-p);
                    coat.Pose(6*sway,0,85*sit+19*land);
                    face.Pose(11*sway,0,22*land);
                    hat.Pose(-5*sway,0,-37*land);
                    float spread=55*sit;
                    float sole=176*(1-Cos(spread*Deg2Rad))-70*Sin(spread*Deg2Rad)-3;
                    l.Pose(-spread,-45*sit,sole);
                    r.Pose(spread,45*sit,sole);
                    handL.Pose(-41+7*sit-16*sway);
                    handR.Pose(41-7*sit-16*sway);
                    dizzy=p<.87f;
                    props.spiralL.Show(dizzy);props.spiralR.Show(dizzy);
                    props.spiralL.Pose(age*360);props.spiralR.Pose(-age*360);
                    props.worry.Show(dizzy);
                    break;
                }
                case Act.WatchCircle:
                    face.Pose(-lookX*.97f,lookX*2.2f,lookY*3.7f);
                    hat.Pose(lookX*.37f,0,-lookY*1.8f);
                    handL.Pose(-17+lookX);handR.Pose(17+lookX);
                    amazed=true;
                    break;
            }
            bool normal=!joy&&!dizzy;
            eyeL.Show(normal);eyeR.Show(normal);
            happy.Show(joy);
            starL.Show(amazed&&blink>.6f);starR.Show(amazed&&blink>.6f);
            blush.Show(joy||dizzy);
            grin.Show(joy);open.Show(amazed);
            mouth.Show(normal&&!amazed);
        }
    }
}
