using UnityEngine;
using static UnityEngine.Mathf;

namespace Phoebe
{
    internal sealed partial class PhoebeRig
    {
        static bool HeroPose(Act a)=>a==Act.HeroDive||a==Act.HeroLand;
        const float SupportOffset=85f;
        const float FistScale=1.12f;
        // The knuckle outline in piece-grasp ends 46.56 units below the glove pivot.
        const float PlantedY=1080-46.56f*FistScale;

        Bone landing, knee, strideBoot, focus, shock, glint;
        Bone[] streaks;
        void SetupHero()
        {
            landing=Part(front,"Three point landing",440,1080);
            knee=Part(landing,"kneel",325,1080,5);
            strideBoot=Part(landing,"stride",674,1080,9);
            focus=Part(face,"focus",427,450,11);
            shock=Part(landing,"shock",440,520,20);
            glint=Part(face,"star",320,513,18);
            streaks=new Bone[4];
            for(int i=0;i<streaks.Length;i++)streaks[i]=Part(landing,"streak",440,560,1);
        }
        void ResetHero()
        {
            landing.Show(false);focus.Show(false);glint.Show(false);
            brows.Show(true);wink.Pose();l.Show(true);r.Show(true);
        }

        void DrawHero(bool dive,float t,float p,float blink,float drift,float breath)
        {
            if(landing==null)SetupHero();
            landing.Show(true);
            // Reflect only the stance. Her pin and the knot on her uniform stay put.
            float sign=gestureRight?-1:1;
            landing.Pose(0,0,0,sign);
            float ready=dive?EaseBetween(p,0,.58f):1;
            float sweep=dive?EaseBetween(p,0,.84f):1;
            float brace=dive?EaseBetween(p,.59f,1):1-EaseBetween(t,.98f,1.50f);
            float crouch=dive?.47f*brace:(.47f+.53f*EaseBetween(t,0,.10f))*(1-EaseBetween(t,1.04f,1.49f));
            float impact=dive?0:Pulse(t,.107f,.107f);
            float bow=dive?brace:1-EaseBetween(t,.32f,.59f);
            float liftHead=dive?0:Pulse(t,.59f,.17f);
            float stand=dive?0:Pulse(t,1.51f,.165f);
            float proud=dive?0:EaseBetween(t,.88f,1.05f)*(1-EaseBetween(t,1.30f,1.74f));
            float held=dive?1-ready:0;
            float strain=.087f*impact-.024f*stand-(dive?.028f*Sin(PI*p):0);
            body.localScale=new Vector3(K*(1+.4f*strain),K*(1-strain),K);
            float lean=sign*(3*ready*brace+3*crouch);
            coat.Pose(lean+breath*.8f*(1-brace),-sign*22*crouch,
                92*crouch-8*stand+5*breath*(1-brace));
            face.Pose(-.46f*lean+drift*1.2f+sign*(5*bow-7*proud),
                -sign*(38*crouch+15*bow),34*held+44*crouch+76*bow-17*liftHead);
            float fold=.17f*bow+.06f*crouch;
            locks.Pose(drift*1.2f-lean*.37f,0,-203*fold,1,1-fold);
            float hatBob=dive?0:Pulse(t,.18f,.12f)-.57f*Pulse(t,.32f,.105f);
            hat.Pose(drift*1.35f+sign*(4*hatBob-3*liftHead),0,
                62*held+41*bow+27*hatBob-21*liftHead+breath*5-trail*.47f);

            // Keep the three points of support stationary as the head and hat rebound.
            bool folded=dive?p>.72f:t<1.36f;
            l.Show(!folded);r.Show(!folded);
            knee.Show(folded);strideBoot.Show(folded);
            float airborne=dive?1-brace:0;
            float unfold=dive?1-EaseBetween(p,.72f,1):EaseBetween(t,1.04f,1.41f);
            // Roll up around the tip of the back shoe, keeping the toe on the floor.
            float roll=61*unfold;
            knee.Pose(roll,Lerp(-50,64,unfold),-37*airborne-164*Sin(roll*Deg2Rad));
            strideBoot.Pose(0,-115*unfold,-37*airborne);
            float spread=dive?ready:1-EaseBetween(t,1.36f,1.62f);
            // Meet the folded boot at the same ankle on the animation change.
            // The outside edge of a tilted sole reaches the floor first.
            void StandBoot(Bone shoe,float side)
            {
                bool rear=side==-sign;
                float angle=(rear?27:14)*spread;
                float cos=Cos(angle*Deg2Rad),sin=Sin(angle*Deg2Rad);
                float sole=172-Max(174*cos,Max(170*cos+31*sin,162*cos+45*sin));
                shoe.Pose(side*angle,side*(rear?54:34)*spread,sole-(dive?37*spread:0));
            }
            StandBoot(l,-1);
            StandBoot(r,1);

            // Rotate both hands out from the brim. The fist then plants under
            // the chin, while the free arm sweeps back for balance.
            float reach=dive?1:1-EaseBetween(t,1.04f,1.58f);
            void Swing(Arm arm,float side,bool plant)
            {
                float a=Lerp(124,plant?23:88,sweep)*Deg2Rad;
                float b=Lerp(163,plant?4:110,sweep)*Deg2Rad;
                var shoulder=new Vector2(446+side*122,696);
                var elbow=shoulder+new Vector2(side*Sin(a),Cos(a))*Lerp(178,130,sweep);
                var palm=elbow+new Vector2(side*Sin(b),Cos(b))*Lerp(158,135,sweep);
                if(plant)
                {
                    // The coat tips during impact. Build a vertical load line in
                    // floor coordinates and derive the elbow from its endpoints.
                    float x=440+side*SupportOffset;
                    float contact=dive?EaseBetween(p,.59f,.97f):1-EaseBetween(t,1.12f,1.48f);
                    float release=dive?0:EaseBetween(t,.98f,1.28f);
                    var joint=CoatPoint(front,x,748+40*crouch);
                    var fist=CoatPoint(front,x,PlantedY-55*release);
                    var middle=Vector2.Lerp(joint,fist,.48f);
                    // Lift vertically before swinging back to her side.
                    arm.Reach(Vector2.Lerp(palm,fist,contact),Vector2.Lerp(elbow,middle,contact),
                        dive?1:1-EaseBetween(t,1.12f,1.58f),true,
                        size:Lerp(1,FistScale,contact),seam:Vector2.Lerp(shoulder,joint,contact));
                    return;
                }
                var pole=CoatPoint(front,440+side*222,754);
                var goal=CoatPoint(front,440+side*352,679-21*liftHead);
                arm.Reach(Vector2.Lerp(palm,goal,brace),Vector2.Lerp(elbow,pole,brace),reach,true,
                    size:1+.015f*brace);
            }
            Swing(leftArm,-1,sign>0);
            Swing(rightArm,1,sign<0);
            handL.Pose(-3*drift);handR.Pose(3*drift);

            bool shut=bow>.62f;
            bool fierce=!shut&&ready>.48f&&(dive||t<1.0f)&&brace>.01f;
            bool winkNow=!dive&&t>1.09f&&t<1.39f;
            float high=shut?0:fierce?.79f:blink;
            float x=Lerp(lookX,-sign*6,brace),y=Lerp(lookY,-10,brace);
            eyeL.Show(!shut);eyeR.Show(!shut&&!winkNow);
            eyeL.Pose(0,x,y,1,high);eyeR.Pose(0,x,y,1,high);
            closed.Show(shut);happy.Show(false);squint.Show(false);
            wink.Show(winkNow);wink.Pose(0,0,-6);
            starL.Show(false);starR.Show(false);
            brows.Show(!fierce);brows.Pose(0,0,7*bow-9*held);
            focus.Show(fierce);blush.Show(proud>.35f);
            bool smile=!fierce&&proud>.7f;
            open.Show(held>.25f);pout.Show(shut||fierce);
            grin.Show(smile);grin.Pose(0,0,0,1,.87f);
            mouth.Show(!smile&&!shut&&!fierce&&held<=.25f);

            float flash=dive?0:Pulse(t,.64f,.155f);
            glint.Show(flash>.02f);
            glint.Pose(t*180,322,-167,1.22f*flash,1.22f*flash);
            float wave=dive?0:1-Pow(1-Clamp01(t/.42f),3);
            shock.Show(wave>0&&wave<1);
            shock.Pose(0,0,553,.51f+wave*1.69f,.08f+1.44f*(1-wave));
            for(int i=0;i<streaks.Length;i++)
            {
                var line=streaks[i];
                float phase=Repeat(t*3.5f+.32f*i,1);
                float pulse=Sin(PI*phase)*ready;
                line.Show(dive&&pulse>.03f);
                line.Pose(i%2==0?-3:3,(i%2==0?-1:1)*(397+i*19),
                    380-phase*650,.84f*pulse,1.47f*pulse);
            }
        }
    }
}
