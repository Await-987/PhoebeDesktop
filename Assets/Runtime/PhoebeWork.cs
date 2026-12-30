using UnityEngine;
using static UnityEngine.Mathf;

namespace Phoebe
{
    internal sealed partial class PhoebeRig
    {
        WorkKit work;

        // WorkProps.svg is a separate, 1:1 design sheet. Register its parts with
        // the rig so the same sprite cleanup serves the player and the reel.
        sealed class WorkKit
        {
            internal readonly Bone root, prayer, beads, fishing, scoop, basket, fish, surf;
            internal readonly Bone[] lights=new Bone[4], drops=new Bone[3];
            internal WorkKit(PhoebeRig rig)
            {
                var atlas=Resources.Load<Texture2D>("WorkProps");
                void Register(string key,int x,int y,int width,int height,int pivotX,int pivotY)
                {
                    var rect=new Rect(x,atlas.height-y-height,width,height);
                    var sprite=Sprite.Create(atlas,rect,Vector2.one*.5f,1,0,SpriteMeshType.FullRect);
                    sprite.name=key;
                    rig.sheet.Add(key,(sprite,new Vector2(width*.5f-pivotX,height*.5f-pivotY)));
                }
                Register("scoop",0,0,512,256,102,73);
                Register("basket",512,0,320,256,160,73);
                Register("beads",832,0,192,240,96,40);
                Register("surf",0,256,768,160,384,146);
                Register("goldfish",768,256,256,160,128,80);
                Register("glint",0,416,96,96,48,48);
                root=rig.Part(rig.front,"Work props",0,0);
                prayer=rig.Part(root,"Prayer",0,0);
                beads=rig.Part(prayer,"beads",0,0,15);
                for(int i=0;i<lights.Length;i++)lights[i]=rig.Part(prayer,"glint",0,0,18);
                fishing=rig.Part(root,"Fishing",0,0);
                scoop=rig.Part(fishing,"scoop",0,0,14);
                fish=rig.Part(fishing,"goldfish",0,0,15);
                basket=rig.Part(fishing,"basket",0,0,17);
                surf=rig.Part(fishing,"surf",0,0,18);
                for(int i=0;i<drops.Length;i++)drops[i]=rig.Part(fishing,"teardrop",300,580,19);
            }
        }

        void DrawWork(Act act,float age,float progress,float blink)
        {
            if(work==null)work=new WorkKit(this);
            work.root.Show(true);
            work.prayer.Show(act==Act.Pray);
            work.fishing.Show(act==Act.Fish);
            // Finish lifting the wrists before a prop appears. Keep the same
            // release time even when resuming with only part of a shift left.
            float left=progress>0?age*(1-progress)/progress:float.PositiveInfinity;
            float t=Min(age,left)/.46f;
            float reach=SmoothStep(0,1,t);
            float appear=SmoothStep(0,1,(t-1)*1.9f);
            if(act==Act.Pray)DrawPrayer(age,reach,appear);
            else DrawFishing(age,reach,appear,blink);
        }

        void DrawPrayer(float age,float reach,float appear)
        {
            float t=Repeat(age,6);
            float bow=reach*Pulse(t,2.38f,2.35f);
            float sway=Sin(age*PI/3)*reach;
            coat.Pose(1.4f*sway,0,11*bow);
            face.Pose(-2.7f*sway,0,26*bow);
            hat.Pose(1.7f*sway,0,9*Sin(age*PI/3-.45f));
            locks.Pose(-sway,0,6*bow);
            float y=728+22*bow;
            leftArm.Reach(CoatPoint(front,404,y),new Vector2(287,817),reach);
            rightArm.Reach(CoatPoint(front,476,y),new Vector2(593,817),reach);
            work.beads.Pose(-7*Sin(age*PI/3-.39f),440,y,1.16f*appear,1.16f*appear);
            bool shut=reach>.56f&&t<5.32f;
            eyeL.Show(!shut);eyeR.Show(!shut);closed.Show(shut);
            brows.Pose(0,0,9*bow);
            blush.Show(reach>.62f);
            for(int i=0;i<work.lights.Length;i++)
            {
                float u=Repeat(age*.42f+i*.25f,1);
                float x=440+(i%2==0?1:-1)*(362+57*Sin(PI*u)+20*i);
                float size=appear*Sin(PI*u)*(i<2?1.18f:.74f);
                work.lights[i].Pose(33*(u-.5f),x,810-576*u,size,size);
            }
        }

        void DrawFishing(float age,float reach,float appear,float blink)
        {
            // Keep the hoop clear of the face. Only mirror the props and pick
            // the matching arm, so the hair clip and sash stay on their side.
            int side=gestureRight?1:-1;
            float t=Repeat(age,6),swell=Sin(t*PI/3);
            float dip=Pulse(t,2,.65f);
            float haul=SmoothStep(0,1,(t-2.12f)/.78f)*SmoothStep(0,1,(5.58f-t)/.85f);
            float land=Pulse(t,3.48f,.22f);
            float bob=Sin(t*PI);
            coat.Pose(side*(-3*dip+3*haul+swell),side*13*dip,23*dip+5*bob+10*land);
            face.Pose(side*(-4-3*dip+7*haul),0,10-19*haul);
            hat.Pose(side*(3*dip-2*haul),0,5*bob-12*land);
            locks.Pose(-side*2*swell);
            (gestureRight?handL:handR).Pose(-side*reach*(18+29*dip+14*haul+4*swell));

            // The rim centre lies 239 design units along the handle. Convert
            // the grip to coat space after the torso has rocked into the lift.
            float handX=440+side*(295+14*swell-16*haul);
            float handY=825+11*bob+8*dip-128*haul+21*land;
            float tilt=-16-3*dip+36*haul+3*bob-6*land;
            var elbow=new Vector2(440+side*202,758+26*haul);
            (gestureRight?rightArm:leftArm).Reach(CoatPoint(front,handX,handY),elbow,reach,true);
            float rimX=handX+side*239*Cos(tilt*Deg2Rad)*appear;
            float rimY=handY-239*Sin(tilt*Deg2Rad)*appear;
            work.scoop.Pose(side*tilt,handX,handY,side*appear,appear);
            work.basket.Pose(side*tilt,rimX,rimY,side*appear,appear);
            work.surf.Pose(0,440+side*(320+13*bob),1074,side*reach,(1+.11f*swell+.23f*dip)*reach);

            // A short leap above the rim, then a wiggle in the net. The front
            // mesh and wave overlap the catch as the basket dips again.
            float jump=Clamp01((t-2.12f)/1.36f);
            float settled=SmoothStep(0,1,(t-3.38f)/.24f);
            float arc=4*jump*(1-jump);
            float fishX=Lerp(440+side*627,rimX,jump);
            float fishY=Lerp(1010,rimY+9,jump)-361*arc;
            float angle=Lerp(-53+106*jump,tilt-9+Sin(18*t)*9,settled);
            float size=appear*SmoothStep(0,1,Min((t-2.09f)/.17f,(5.43f-t)/.3f));
            work.fish.Pose(side*angle,fishX,fishY,side*size,size);
            for(int i=0;i<work.drops.Length;i++)
            {
                float u=Clamp01((t-2.13f-.055f*i)/.73f);
                float s=appear*Sin(PI*u)*(1-.12f*i);
                float x=440+side*(540+104*i+(i-1)*97*u);
                float y=977-(236+42*i)*4*u*(1-u);
                work.drops[i].Pose(-side*(i-1)*26,x-300,y-580,s,s);
            }

            bool joy=t>3.5f&&t<4.73f;
            bool amazed=arc>.35f;
            float gx=side*17*reach,gy=reach*(13-24*arc);
            eyeL.Pose(0,gx,gy,1,blink);eyeR.Pose(0,gx,gy,1,blink);
            eyeL.Show(!joy);eyeR.Show(!joy);happy.Show(joy);
            brows.Pose(0,0,7*dip-16*arc);
            starL.Show(amazed&&blink>.6f);starR.Show(amazed&&blink>.6f);
            starL.Pose(0,gx,gy);starR.Pose(0,gx,gy);
            blush.Show(joy||amazed);
            open.Show(amazed);mouth.Show(!joy&&!amazed);grin.Show(joy);
        }
    }
}
