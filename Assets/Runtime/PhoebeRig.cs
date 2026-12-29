using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Phoebe
{
    internal enum Act { Idle, Walk, WindUp, Jump, Drop, Landing, Climb, Vault, Wave, Love, Pout, Doze, Sit, Look, Lift, Spin,
                        Invite, Nuzzle, Sulk, Peek }

    // Art coordinates on the 880 x 1090 design sheet, feet at y=1080.
    internal sealed class PhoebeRig : IDisposable
    {
        const float K = 204f / 1090f;
        readonly Dictionary<string, (Sprite sprite, Vector2 center)> sheet = new Dictionary<string, (Sprite, Vector2)>();
        readonly Transform body;
        readonly Bone front, profile, back;
        readonly Bone coat, face, locks, hat, l, r, handL, handR, eyeL, eyeR, brows, blush, happy, closed, wink, squint;
        readonly Bone starL, starR, mouth, grin, open, pout;
        readonly Bone sl, sr, top, sideHat, sideEye, sash, arm, farArm, eyeLid;
        readonly Bone backHat, hair, bl, br, gripL, gripR;
        float blinkTimer = 1.3f, wobble, lookX, lookY, swing, phase, trail, time;
        Act previousAct;
        bool gestureRight;

        sealed class Bone
        {
            internal Transform t;
            internal Vector2 origin;
            internal Vector3 rest;
            internal bool mirror;
            internal void Pose(float angle=0,float x=0,float y=0,float sx=1,float sy=1)
            {
                t.localPosition=rest+new Vector3(x,-y,0);
                t.localRotation=Quaternion.Euler(0,0,angle);
                t.localScale=new Vector3(mirror?-sx:sx,sy,1);
            }
            internal void Show(bool yes)
            {
                if(t.gameObject.activeSelf!=yes)t.gameObject.SetActive(yes);
            }
        }

        Bone Part(Bone parent,string key,float px,float py,int z=0,float dx=0,float dy=0,bool mirror=false)
        {
            var b=new Bone { origin = new Vector2(px,py), mirror=mirror };
            b.t=new GameObject(key).transform;
            b.t.SetParent(parent==null?body:parent.t,false);
            Vector2 delta=b.origin-(parent==null ? new Vector2(440,1080) : parent.origin);
            b.rest=new Vector3(delta.x+dx,-delta.y-dy,0);
            b.Pose();
            if(z>0)
            {
                var a=sheet[key];
                var sr=new GameObject("Ink").AddComponent<SpriteRenderer>();
                sr.transform.SetParent(b.t,false);
                sr.sprite=a.sprite;sr.sortingOrder=z;
                sr.transform.localPosition=new Vector3(a.center.x-px,py-a.center.y,0);
            }
            return b;
        }

        internal PhoebeRig(Transform root)
        {
            var atlas=Resources.Load<Texture2D>("Phoebe");
            var layout=Resources.Load<TextAsset>("Layout");
            foreach(string row in layout.text.Split(new[]{'\n'},StringSplitOptions.RemoveEmptyEntries))
            {
                var p=row.Split(',');
                int n(int i)=>int.Parse(p[i]);
                var rect=new Rect(n(1),n(2),n(3),n(4));
                var sprite=Sprite.Create(atlas,rect,Vector2.one*.5f,.8f,0,SpriteMeshType.FullRect);
                sprite.name=p[0];
                sheet.Add(p[0],(sprite,new Vector2(n(5)+rect.width*.5f,n(6)+rect.height*.5f)/.8f));
            }
            body=new GameObject("Phoebe • pose").transform;
            body.SetParent(root,false);
            front=Part(null,"Face forward",440,1080);
            l=Part(front,"boot",378,900,2);
            r=Part(front,"boot",378,900,2,134);
            coat=Part(front,"Torso",435,850);
            handL=Part(coat,"sleeve",338,690,6);
            handR=Part(coat,"sleeve",338,690,6,217,0,true);
            Part(coat,"coat",441,740,7);
            face=Part(coat,"Head",426,642);
            hat=Part(face,"hat",440,188,3);
            locks=Part(face,"locks",430,399,4);
            Part(face,"face",430,430,8);
            eyeL=Part(face,"eyes",311,514,9);
            eyeR=Part(face,"eyes",311,514,9,233,6,true);
            brows=Part(face,"brow",427,450,11);
            starL=Part(face,"star",320,513,10);
            starR=Part(face,"star",320,513,10,226,4);
            closed=Part(face,"closed",427,522,9);
            happy=Part(face,"happy",427,522,9);
            wink=Part(face,"wink",543,520,9);
            squint=Part(face,"squint",427,520,9);
            blush=Part(face,"blush",426,592,10);
            mouth=Part(face,"smile",420,592,10);
            open=Part(face,"smallO",420,592,10);
            grin=Part(face,"grin",420,592,10);
            pout=Part(face,"pout",420,592,10);

            profile=Part(null,"Profile",440,1080);
            sl=Part(profile,"boot",378,900,1,49);
            sr=Part(profile,"boot",378,900,3,36);
            top=Part(profile,"Profile torso",414,885);
            Part(top,"sideSkirt",400,758,4);
            farArm=Part(top,"grip",350,699,2,-21);
            Part(top,"sideFace",420,435,6);
            sideEye=Part(top,"sideEye",203,514,7);
            eyeLid=Part(top,"wink",545,518,7,-342);
            sideHat=Part(top,"sideHat",410,172,9);
            sash=Part(top,"sash",282,682,8);
            arm=Part(top,"sideArm",367,705,10);

            back=Part(null,"Back",440,1080);
            bl=Part(back,"boot",378,900,1);
            br=Part(back,"boot",378,900,1,134);
            Part(back,"backCoat",445,700,2);
            hair=Part(back,"backHair",435,400,5);
            backHat=Part(back,"backHat",435,230,6);
            gripL=Part(back,"sleeve",339,679,3);
            gripR=Part(back,"sleeve",339,679,3,206,0,true);
        }

        // One accent with a soft attack and release, measured in seconds.
        static float Pulse(float t,float center,float radius) => SmoothStep(1f,0f,Abs(t-center)/radius);

        internal void Draw(Act act,float age,float progress,int dir,float vy,Vector2 gaze,float dt,Mood mood=Mood.Calm)
        {
            time+=dt;
            blinkTimer-=dt;
            if(blinkTimer<-.14f) blinkTimer=UnityEngine.Random.Range(1.65f,4.8f);
            float blink=1f-Sin(PI*Clamp01(-blinkTimer/.14f))*.97f;
            bool walk=act==Act.Walk, climb=act==Act.Climb, flying=act==Act.Drop||act==Act.Jump||act==Act.Vault;
            bool side=walk||climb||act==Act.Vault, rear=act==Act.Look;
            bool wave=act==Act.Wave, pet=act==Act.Love, lifted=act==Act.Lift, sleepy=act==Act.Doze;
            bool sitting=act==Act.Sit, sulk=act==Act.Sulk;
            bool flip=dir>0;
            // Keep the same reaching hand and turn direction if the cursor crosses her mid-action.
            if(act!=previousAct) gestureRight=flip;
            previousAct=act;
            if(act==Act.Invite||act==Act.Peek||sulk) flip=gestureRight;
            float toward=flip?1f:-1f;
            float arrive=SmoothStep(0,1,age/.25f);
            float hold=arrive*SmoothStep(0,1,(1-progress)/.12f);

            // Two short waves in eight seconds, with quiet eye contact between them.
            float invite=act==Act.Invite?hold:0;
            float ask=invite*Pulse(Repeat(age,4f),.96f,.91f);
            float nuzzle=act==Act.Nuzzle?hold:0;
            float rub=nuzzle*Sin(age*7.1f);
            float peek=act==Act.Peek?hold:0;
            float stampL=0,stampR=0,impact=0,huff=0;
            if(sulk)
            {
                // Pass through the side drawing on both turns. The two stamps land before she relaxes.
                float turn=Min(age,4f*(1-Clamp01(progress)));
                rear=turn>=.23f;side=turn>=.085f&&!rear;flip=!flip;
                stampL=Pulse(age,.46f,.16f);stampR=Pulse(age,.82f,.15f);
                impact=Pulse(age,.64f,.09f)+Pulse(age,1f,.09f);
                huff=hold*(1-SmoothStep(0,1,(age-1.2f)/1.7f));
            }

            // Idle accents leave the action poses and their expressions untouched.
            float rest=act==Act.Idle||sitting?arrive:0;
            float curious=mood==Mood.Curious?rest*(.34f+.66f*Pulse(Repeat(age,4.5f),1.5f,1.25f)):0;
            float playful=mood==Mood.Playful?rest*Pulse(Repeat(age,4.3f),1.15f,.95f):0;
            float fond=mood==Mood.Affectionate?rest:0;
            float cross=mood==Mood.Grumpy?rest:0;
            float nod=mood==Mood.Sleepy?rest*(.44f+.56f*Pulse(Repeat(age,4.8f),2.3f,1.55f)):0;
            bool grumpy=act==Act.Pout||sulk||cross>.45f;
            if(act==Act.Spin)
            {
                int view=FloorToInt(progress*8)%4;
                side=view==1||view==3;rear=view==2;flip=view==3;
            }
            front.Show(!side&&!rear);profile.Show(side);back.Show(rear);
            float motion=walk||climb?1:0;
            swing=MoveTowards(swing,motion,dt*6);
            phase+=dt*(climb?12f:10.8f);
            float stride=Sin(phase)*swing,breath=Sin(time*2.7f);
            float drift=Sin(time*1.86f);
            wobble=Lerp(wobble,stride,1-Exp(-dt*10));
            trail=Lerp(trail,Clamp(vy*.075f,-55f,55f),1-Exp(-dt*8));
            lookX=Lerp(lookX,gaze.x*12,1-Exp(-dt*10));lookY=Lerp(lookY,gaze.y*8,1-Exp(-dt*10));
            float beat=Sin(PI*Clamp01(progress));
            float press=act==Act.WindUp?.12f*progress:act==Act.Landing?.145f*Sin(PI*Min(1,progress*1.6f))-.032f*beat:0;
            if(pet)press+=Sin(age*13)*.024f*beat;
            if(sleepy||sitting)press+=.05f;
            press+=.065f*impact+.025f*Abs(rub)+.02f*ask+.032f*nod+.021f*playful*Abs(Sin(age*9));
            float stretch=flying?.045f*beat:lifted?.032f:0;
            float lean=lifted?-gaze.x*12+Sin(age*6)*3:act==Act.Pout?Sin(age*19)*1.8f:
                       act==Act.Spin?Sin(progress*4*PI)*5:0;
            lean+=1.3f*(stampR-stampL)+rub*.85f;
            body.localPosition=new Vector3(0,-114+(pet||act==Act.Spin?Abs(Sin(PI*progress*2))*beat*10:0),0);
            body.localScale=new Vector3(K*(1+press*.65f-stretch*.45f),K*(1-press+stretch),K);
            body.localRotation=Quaternion.Euler(0,0,lean);

            if(side)
            {
                profile.mirror=flip;profile.Pose();
                float a=climb?stride*45:stride*27;
                if(flying){a=27f;stride=.7f;}
                float stepA=Max(0,-Cos(phase))*swing,stepB=Max(0,Cos(phase))*swing;
                sl.Pose(a,climb?-80:0,-stepA*(climb?115:44));
                sr.Pose(-a,climb?-80:0,-stepB*(climb?115:44));
                top.Pose((climb?4:1)+stride*1.4f,0,4*breath-Abs(stride)*(climb?27:20));
                sideHat.Pose(1.5f*drift+2*wobble,0,-10*Abs(wobble)-trail*.39f);
                sash.Pose(-10*Abs(wobble)-trail*.28f);
                arm.Pose(climb?-86+stride*28:flying?-56:stride*28,climb?-70:0,climb?-45:0);
                farArm.Pose(climb?-88-stride*28:-stride*28,climb?-51:0,climb?-30:0);
                sideEye.Pose(0,-6,-4,1,blink);
                eyeLid.Show(false);
                return;
            }
            if(rear)
            {
                float toss=stampL-stampR;
                hair.Pose(drift*2.3f+2*toss,0,breath*10+8*impact);
                backHat.Pose(drift*3.4f+3*toss,0,breath*11-17*impact);
                bl.Pose(4-12*stampL,0,-61*stampL);br.Pose(-4+12*stampR,0,-61*stampR);
                gripL.Pose(7+breath*6-28*huff-18*stampR);
                gripR.Pose(-7-breath*6+28*huff+18*stampL);
                return;
            }
            bool amazed=lifted||flying||act==Act.WindUp;
            bool winkNow=(wave&&age>.32f&&age<1.07f)||playful>.89f;
            bool joy=pet||act==Act.Spin||nuzzle>.1f||(fond>.8f&&drift>.93f);
            bool shut=sleepy||nod>.83f;
            float kick=sitting?Sin(time*6)*22:lifted?Sin(age*16)*25:flying?22:0;
            float tap=playful*Sin(age*10);
            l.Pose(-kick-10*tap,0,(sitting?-23+kick:0)-Max(0,tap)*32);
            r.Pose(kick+10*tap,0,(sitting?-23-kick:0)-Max(0,-tap)*32);
            float sway=rub*1.2f-peek*toward*1.6f+tap*1.3f+fond*drift;
            coat.Pose((sleepy?-3:breath*.9f)+sway,0,(sitting?-10:5)*breath+(sitting?36:0)-ask*8);
            float tilt=sleepy?-7+drift*2:wave?5*beat:pet?Sin(age*8)*4:lifted?4:-lookX*.18f+drift*1.5f;
            tilt+=toward*(ask*5.5f-peek*5.2f+cross*3-curious*3.8f)+rub*5+fond*drift*2.5f-nod*4;
            face.Pose(tilt,-rub*10+peek*toward*8,sleepy?25+breath*10:nod*18+Abs(rub)*7-peek*6);
            float follow=nuzzle*Sin(age*7.1f-.8f);
            hat.Pose(1.35f*drift+(pet?Sin(age*13)*3:0)+follow*2,0,-trail*.57f-press*120+breath*6);
            locks.Pose(drift*1.4f+trail*.035f+follow*1.8f);
            float wing=lifted?45+Sin(age*17)*12:flying?46:pet?44+15*Sin(age*12):grumpy?18:3*drift;
            wing+=invite*(24+4*breath)+nuzzle*42+playful*22;
            float beckon=invite*12+ask*(51+19*Sin(age*15));
            handL.Pose(-wing-(flip?0:beckon)+rub*12);
            handR.Pose(wave?(89+Sin(age*15)*22)*Min(1,beat*4):wing+(flip?beckon:0)+rub*12);

            bool eyes=!shut&&!joy&&!grumpy;
            float x=Lerp(lookX,toward*11,peek*.65f);
            float y=Lerp(lookY,-6,invite*.46f+peek*.35f);
            float eyeHeight=blink*(1+.065f*invite+.04f*curious-.43f*nod);
            eyeL.Show(eyes);eyeR.Show(eyes&&!winkNow);
            eyeL.Pose(0,x,y,1,eyeHeight);eyeR.Pose(0,x,y,1,eyeHeight);
            brows.Pose(0,0,amazed?-18:sleepy?18:12*nod+7*cross-10*invite-9*curious-6*peek);
            bool sparkle=eyes&&blink>.6f&&(amazed||invite>.45f||curious>.85f);
            starL.Show(sparkle);starR.Show(sparkle&&!winkNow);
            float glint=1+invite*.13f*Sin(age*7);
            starL.Pose(0,x,y,glint,glint);starR.Pose(0,x,y,glint,glint);
            happy.Show(joy);closed.Show(shut);wink.Show(winkNow);squint.Show(grumpy);
            blush.Show(pet||grumpy||wave||invite>.32f||nuzzle>.1f||fond>.35f);
            bool smallO=amazed||ask>.64f||peek>.68f||nod>.91f;
            bool smiling=joy||wave||winkNow;
            mouth.Show(!smallO&&!smiling&&!grumpy);
            grin.Show(smiling);grin.Pose(0,0,0,1,.78f+.22f*Sin(age*14));
            open.Show(smallO);pout.Show(grumpy);
        }
        public void Dispose()
        {
            foreach(var entry in sheet.Values) UnityEngine.Object.Destroy(entry.sprite);
            if(body) UnityEngine.Object.Destroy(body.gameObject);
        }
    }
}
