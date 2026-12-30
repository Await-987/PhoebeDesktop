using UnityEngine;
using static UnityEngine.Mathf;

namespace Phoebe
{
    internal sealed partial class PhoebeRig
    {
        PastimeKit pastime;
        int snackPose=-1;
        internal int SnackPose
        {
            get=>snackPose;
            set
            {
                if(snackPose==value)return;
                snackPose=value;
                pastime?.DressSnack(this);
            }
        }

        internal Sprite SnackIcon(int type)
        {
            EnsureSnacks();
            return sheet[type==0?"berryCake":"honeyMilk"].sprite;
        }

        void EnsureSnacks()
        {
            if(sheet.ContainsKey("berryCake"))return;
            var atlas=Resources.Load<Texture2D>("MarketFood");
            void Add(string key,Rect rect,int dx=0)
            {
                var sprite=Sprite.Create(atlas,rect,Vector2.one*.5f,1,0,SpriteMeshType.FullRect);
                sprite.name=key;
                sheet.Add(key,(sprite,new Vector2(435+dx,750)));
            }
            Add("berryCake",new Rect(8,10,204,204));
            Add("berryBite",new Rect(228,10,204,204));
            // Centre the drink, excluding the handle, between the palms.
            Add("honeyMilk",new Rect(440,18,296,188),28);
        }

        sealed class PastimeKit
        {
            internal readonly Bone root, item, cup, steamL, steamR, cookie, bitten,
                butterfly, wingL, wingR, toy, flowers, shineL, shineR;
            internal readonly Bone[] crumbs=new Bone[3];
            internal PastimeKit(PhoebeRig rig)
            {
                root=rig.Part(rig.coat,"Pastimes",435,850);
                item=rig.Part(root,"Offering",435,750);
                cup=rig.Part(item,"teaCup",435,750,14);
                steamL=rig.Part(cup,"wisp",435,660,13,-48);
                steamR=rig.Part(cup,"wisp",435,660,13,46,0,true);
                cookie=rig.Part(item,"cookie",435,750,14);
                bitten=rig.Part(item,"bitten",435,750,14);
                for(int i=0;i<crumbs.Length;i++)crumbs[i]=rig.Part(root,"crumb",435,750,18);
                butterfly=rig.Part(root,"butterflyBody",435,750,19);
                wingL=rig.Part(butterfly,"butterflyWing",435,750,18);
                wingR=rig.Part(butterfly,"butterflyWing",435,750,18,0,0,true);
                toy=rig.Part(item,"toy",435,750,14);
                flowers=rig.Part(item,"blossom",435,750,14);
                shineL=rig.Part(root,"star",320,513,20);
                shineR=rig.Part(root,"star",320,513,20);
                if(rig.SnackPose>=0)DressSnack(rig);
            }

            internal void DressSnack(PhoebeRig rig)
            {
                if(rig.SnackPose>=0)rig.EnsureSnacks();
                void Replace(Bone part,string key)
                {
                    var art=rig.sheet[key];
                    var ink=part.t.Find("Ink").GetComponent<SpriteRenderer>();
                    var offset=art.center-part.origin;
                    ink.sprite=art.sprite;
                    ink.transform.localPosition=new Vector3(offset.x,-offset.y,0);
                }
                Replace(cup,rig.SnackPose==1?"honeyMilk":"teaCup");
                Replace(cookie,rig.SnackPose==0?"berryCake":"cookie");
                Replace(bitten,rig.SnackPose==0?"berryBite":"bitten");
            }

            internal Vector2 Grip(float x,float y)
            {
                Vector3 point=root.t.InverseTransformPoint(item.t.TransformPoint(x,-y,0));
                return root.origin+new Vector2(point.x,-point.y);
            }
        }

        void ResetPastime()
        {
            if(pastime==null||!pastime.root.t.gameObject.activeSelf)return;
            pastime.root.Show(false);
            handL.Show(true);
            handR.Show(true);
        }

        static float PastimeEase(float t,float start,float end) => SmoothStep(0,1,(t-start)/(end-start));

        // The butterfly loops above the brim, settles on the raised palm,
        // then lifts off before the hand returns to the side.
        static Vector2 PastimeFlight(float t,Vector2 perch)
        {
            float fly=PastimeEase(t,0,2.68f);
            float leave=PastimeEase(t,3.94f,5);
            float land=PastimeEase(t,2.05f,2.86f);
            float x=Lerp(-154,856,fly)+Sin(t*5)*54;
            float y=510-590*Sin(fly*PI)+48*Sin(t*7);
            Vector2 pos=Vector2.Lerp(new Vector2(x,y),perch,land);
            return Vector2.Lerp(pos,new Vector2(1130,-40),leave)+
                new Vector2(-95*Sin(leave*PI),-39*Sin(leave*PI));
        }

        void DrawPastime(Act act,float age,float progress,float hold,float blink,float drift,float breath)
        {
            if(pastime==null)pastime=new PastimeKit(this);
            var p=pastime;
            p.root.Show(true);
            bool tea=act==Act.Tea, snack=act==Act.Cookie, chase=act==Act.Butterfly;
            bool hug=act==Act.Hug, gift=act==Act.Gift;
            float reach=PastimeEase(age,.03f,.52f)*SmoothStep(0,1,(1-progress)/.15f);
            float sip=tea ? PastimeEase(age,.78f,1.54f)*(1-PastimeEase(age,2.54f,3.29f)) : 0;
            float swallow=tea ? Pulse(age,1.82f,.23f)+Pulse(age,2.31f,.21f) : 0;
            float bite=snack ? PastimeEase(age,.69f,1.27f)*(1-PastimeEase(age,1.48f,2.02f)) : 0;
            float chew=snack ? Pulse(age,2.25f,.82f)*(.5f+.5f*Cos(age*19)) : 0;
            float squeeze=hug ? Pulse(age,1.02f,.52f)+Pulse(age,2.65f,.55f) : 0;
            float rock=hug ? Sin(age*3.2f)*reach : 0;
            float offer=gift ? PastimeEase(age,.79f,1.61f)*(1-PastimeEase(age,3.65f,4.3f)) : 0;
            float lift=chase ? PastimeEase(age,1.58f,2.62f)*(1-PastimeEase(age,4.33f,4.96f)) : 0;
            Vector2 perchHand=new Vector2(746+6*drift,594+breath*8+Pulse(age,2.91f,.19f)*14);
            Vector2 moth=PastimeFlight(age,perchHand+new Vector2(10,-63));
            float follow=chase ? Clamp((moth.x-434)/311,-1,1)*hold : 0;
            float gazeUp=chase ? Clamp((moth.y-514)/295,-1,1)*hold : 0;

            // All positions below are in the original 880 x 1090 artwork space.
            float dx=0, dy=0, angle=0, wide=1, tall=1, gripX=0, gripY=0;
            if(tea)
            {
                dx=-8*sip; dy=14-110*sip+swallow*5;
                angle=breath*1.3f+6*sip+swallow*4;
                gripX=102; gripY=14;
                float mist=1-PastimeEase(sip,.36f,.96f);
                p.steamL.Pose(6*drift,-10*Sin(age*4.5f),0,mist,mist*(.9f+.18f*Sin(age*4)));
                p.steamR.Pose(-7*breath,9*Sin(age*4.5f-1),0,.78f*mist,mist*(.69f+.21f*Cos(age*4)));
            }
            else if(snack)
            {
                dx=4+3*bite; dy=6-98*bite+4*chew;
                angle=-5+5*Sin(age*4)+6*bite;
                gripX=57; gripY=43;
            }
            else if(hug)
            {
                dx=19*rock; dy=55-33*squeeze;
                angle=rock*7; wide=1-.105f*squeeze; tall=1+.036f*squeeze;
                gripX=95-13*squeeze; gripY=42;
            }
            else if(gift)
            {
                dx=drift*11; dy=23+19*offer+breath*7;
                angle=-10+13*offer+drift*4; wide=tall=.83f+.35f*offer;
                gripX=69; gripY=65;
            }
            float appear=PastimeEase(reach,.15f,.93f);
            p.item.Show(!chase&&reach>.045f);
            p.item.Pose(angle,dx,dy+(1-reach)*95,wide*appear,tall*appear);
            p.cup.Show(tea);
            p.cookie.Show(snack&&age<1.36f);
            p.bitten.Show(snack&&age>=1.36f);
            p.toy.Show(hug);
            p.flowers.Show(gift);
            if(chase)
            {
                // The forearm swings out in an arc before turning toward the butterfly.
                rightArm.Reach(perchHand,new Vector2(672,704),lift,true,true);
                handL.Pose(-14*lift+breath*4);
            }
            else
            {
                // Follow both sockets as the object tilts. As the drink rises,
                // draw the elbows out, and keep the palms clear of both cuffs.
                float elbowX=tea?219+7*sip:hug?235:snack?264:255;
                float elbowY=tea?776+10*sip:hug?761:snack?791-4*bite:781;
                var socketL=p.Grip(-gripX,gripY);
                var socketR=p.Grip(gripX,gripY);
                float grip=SmoothStep(0,1,reach);
                leftArm.Reach(socketL,new Vector2(elbowX,elbowY),grip);
                rightArm.Reach(socketR,new Vector2(880-elbowX,elbowY),grip);
            }

            p.butterfly.Show(chase);
            if(chase)
            {
                float settled=PastimeEase(age,2.6f,2.91f)*(1-PastimeEase(age,3.7f,4.05f));
                float flap=Lerp(Sin(32*age),Sin(8*age),settled);
                float scale=hold*(.92f+.09f*settled);
                p.butterfly.Pose(-14+20*Sin(4*age)*(1-settled),moth.x-435,moth.y-750,scale,scale);
                p.wingL.Pose(flap*6,0,0,.66f+.35f*flap,1);
                p.wingR.Pose(-flap*6,0,0,.66f+.35f*flap,1);
            }
            for(int i=0;i<p.crumbs.Length;i++)
            {
                float t=(age-1.37f-i*.065f)/.43f;
                bool visible=snack&&t>0&&t<1;
                p.crumbs[i].Show(visible);
                if(!visible)continue;
                float s=(1-.4f*t)*(1-.2f*i);
                p.crumbs[i].Pose(250*t,-28+(i==1?120:-145)*t,-149+226*t*t-54*t,s,s);
            }
            float spark=gift?Pulse(age,1.74f,.45f)+Pulse(age,3.09f,.44f):0;
            float echo=gift?Pulse(age,2.09f,.44f)+Pulse(age,3.39f,.39f):0;
            p.shineL.Show(spark>.01f);
            p.shineR.Show(echo>.01f);
            p.shineL.Pose(12*drift,-79,107-18*spark,spark,spark);
            p.shineR.Pose(-13*drift,325,148-22*echo,echo*.79f,echo*.79f);

            float tilt=rock*7-5*sip+5*bite-7*offer-7*follow;
            float bow=11*sip-7*swallow+15*bite+6*chew+18*squeeze+8*offer+gazeUp*13;
            face.Pose(drift+tilt,17*follow-9*rock,bow,1+.016f*chew,1-.02f*chew);
            hat.Pose(1.35f*drift-tilt*.27f,0,breath*6-bow*.22f);
            locks.Pose(drift*1.4f-tilt*.21f);
            l.Pose(-12*Max(rock,0),0,-23*Max(rock,0));
            r.Pose(12*Max(-rock,0)+13*offer,0,-23*Max(-rock,0)-21*offer);
            bool shut=sip>.66f||hug&&squeeze>.39f;
            bool joy=!shut&&(hug&&reach>.4f||snack&&age>1.39f&&age<2.78f||
                tea&&age>3.02f&&age<3.86f||chase&&age>3.27f&&age<3.76f);
            bool eyes=!shut&&!joy;
            float gx=Lerp(lookX,18*follow+4*rock,hold);
            float gy=Lerp(lookY,chase?16*gazeUp:13-11*offer,hold);
            float gazeSize=blink*(1+.055f*Abs(follow));
            eyeL.Show(eyes); eyeR.Show(eyes);
            eyeL.Pose(0,gx,gy,1,gazeSize); eyeR.Pose(0,gx,gy,1,gazeSize);
            brows.Pose(0,0,6*squeeze-10*offer-12*Abs(follow));
            bool twinkle=eyes&&blink>.6f&&(chase&&lift>.75f||gift&&offer>.61f);
            starL.Show(twinkle); starR.Show(twinkle);
            starL.Pose(0,gx,gy); starR.Pose(0,gx,gy);
            closed.Show(shut); happy.Show(joy);
            blush.Show(reach>.38f&&(!chase||lift>.74f));
            bool little=sip>.39f||bite>.52f||chase&&!joy&&hold>.35f&&lift<.84f;
            bool smile=!little&&(joy||offer>.43f||chase&&lift>.85f);
            grin.Show(smile); grin.Pose(0,0,0,1,.87f+.09f*breath-.58f*chew);
            open.Show(little); mouth.Show(!little&&!smile);
        }
    }
}
