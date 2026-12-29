using UnityEngine;
using static UnityEngine.Mathf;

namespace Phoebe
{
    internal sealed partial class PhoebeRig
    {
        readonly Props props;
        // The shoulder stays on the coat. When the face moves, solve the elbow
        // from the eye and the cuff so the whole arm follows the palm.
        sealed class BentArm
        {
            readonly Bone upper, forearm, glove;
            readonly bool right;
            internal BentArm(PhoebeRig rig,bool right)
            {
                this.right=right;
                upper=rig.Part(rig.coat,"upperSleeve",338,690,6,right?217:0,0,right);
                forearm=rig.Part(rig.coat,"forearm",280,760,14,0,0,right);
                glove=rig.Part(forearm,"glove",280,850,13);
                Show(false);
            }
            internal void Show(bool visible)
            {
                upper.Show(visible);
                forearm.Show(visible);
            }
            internal void Raise(float lift,Bone coverFace=null)
            {
                Show(true);
                bool covering=coverFace!=null;
                float sign=right?-1:1;
                float shoulder=right?555:338;
                float arc=Sin(PI*lift);
                float x=Lerp(right?598:295,covering?(right?630:227):(right?544:308),lift)-sign*69*arc;
                float y=784-(covering?130:72)*lift-13*arc+(covering?0:6);
                float angle=Lerp(-17,covering?154:137,lift);
                forearm.Pose(sign*angle,x-280,y-760,1,.89f+(covering?.24f:.14f)*lift);
                glove.Pose((covering?-23:8)*lift,0,0,covering?1+.1f*lift:1);
                if(covering)
                {
                    // Closed-eye centers and the padded center of the mitten,
                    // measured on the same 880 x 1090 design sheet.
                    Vector2 eye=new Vector2(right?544:311,526)-coverFace.origin;
                    var target=coverFace.t.TransformPoint(eye.x,-eye.y,0);
                    var palm=glove.t.TransformPoint(4,-36,0);
                    var shift=forearm.t.parent.InverseTransformVector(target-palm)*SmoothStep(0,1,(lift-.52f)/.48f);
                    forearm.t.localPosition+=shift;
                    x+=shift.x;y-=shift.y;
                }
                var delta=new Vector2(x-shoulder,y-690);
                upper.Pose(Atan2(delta.x,delta.y)*Rad2Deg,0,0,1,Clamp(delta.magnitude/99,.6f,1.55f));
            }
        }
        // Let both hands settle before two small shakes, then return to center
        // before lowering the hands. Brim and hair settle slightly later.
        static float ShyShake(float progress)
        {
            float t=Clamp01((progress-.23f)/.54f);
            float envelope=SmoothStep(0,1,Min(t,1-t)/.15f);
            return Sin(t*4*PI)*envelope;
        }
        sealed class Props
        {
            internal readonly Bone heartL,heartR,spiralL,spiralR,tiredL,tiredR,redL,redR;
            internal readonly Bone lips,tongue,yawn,worry,smirk,book,page;
            internal readonly BentArm armL,armR;
            readonly Bone[] extras;
            internal Props(PhoebeRig rig)
            {
                Bone Part(string name,float x,float y,int z,float dx=0,bool mirror=false) =>
                    rig.Part(rig.face,name,x,y,z,dx,0,mirror);
                heartL=Part("heartEye",311,514,9);
                heartR=Part("heartEye",311,514,9,233);
                spiralL=Part("swirl",311,514,9);
                spiralR=Part("swirl",311,514,9,233,true);
                tiredL=Part("drowsy",311,514,9);
                tiredR=Part("drowsy",311,514,9,233,true);
                redL=Part("fluster",305,576,10);
                redR=Part("fluster",305,576,10,242,true);
                lips=Part("kiss",422,590,11);
                tongue=Part("tongue",422,591,11);
                yawn=Part("yawn",422,588,11);
                worry=Part("dizzyLip",422,590,11);
                smirk=Part("mirth",422,590,11);
                armL=new BentArm(rig,false);
                armR=new BentArm(rig,true);
                book=rig.Part(rig.coat,"book",435,780,13);
                page=rig.Part(book,"page",435,701,12);
                rig.Part(book,"mitt",215,807,14);
                rig.Part(book,"mitt",215,807,14,440,0,true);
                extras=new[]{heartL,heartR,spiralL,spiralR,tiredL,tiredR,redL,redR,lips,
                    tongue,yawn,worry,smirk,book};
                foreach(var node in extras)node.Show(false);
            }
            bool active;
            internal bool Prepare(PhoebeRig rig,Act act)
            {
                bool special=act>=Act.Kiss&&act<=Act.Sneeze;
                if(active&&!special)
                {
                    foreach(var node in extras)node.Show(false);
                    armL.Show(false);armR.Show(false);
                    rig.handL.Show(true);rig.handR.Show(true);
                }
                else if(!active&&!special)return false;
                active=special;
                return special;
            }
        }

        // Facial layers are mutually exclusive. Reveal/retire the prop with the
        // same timing as the wrists, so no extra hands remain after interruption.
        void DrawGesture(Act act,float age,float progress,float hold,float blink,float drift,float breath)
        {
            bool kiss=act==Act.Kiss, shy=act==Act.Shy, dizzy=act==Act.Dizzy,
                 stretch=act==Act.Stretch, tease=act==Act.Tease, read=act==Act.Read,
                 dance=act==Act.Dance, sneeze=act==Act.Sneeze;
            float beat=age*7.4f;
            float rock=Sin(beat)*hold;
            float hop=dance?Abs(rock):0;
            float turn=dizzy?Sin(age*6.5f)*hold:0;
            float lift=stretch?SmoothStep(0,1,Min(age/.76f,(1-progress)/.25f)):0;
            float wind=sneeze?Pulse(age,.60f,.52f):0;
            float snap=sneeze?Pulse(age,1.04f,.21f):0;
            float recoil=sneeze?Pulse(age,1.33f,.32f):0;
            float kissOut=kiss?Pulse(age,.97f,.55f):0;
            float cover=shy?SmoothStep(0,1,Min(age/.58f,(1-progress)/.20f)):0;
            float shake=shy?ShyShake(progress):0;
            float lag=shy?ShyShake(progress-.026f)-shake:0;
            float shimmy=tease?Sin(age*12)*hold:0;
            float bounce=hop*14+recoil*6;
            float squeeze=.14f*snap-.07f*wind-.06f*lift+.04f*cover+hop*.03f;
            body.localPosition=new Vector3(0,-114+bounce,0);
            body.localScale=new Vector3(K*(1+squeeze*.45f),K*(1-squeeze),K);
            body.localRotation=Quaternion.Euler(0,0,turn*5+(dance?rock*3:0));
            float kick=tease?18*hold:shy?-5*cover:0;
            float stepL=dance?Max(0,rock):0,stepR=dance?Max(0,-rock):0;
            l.Pose(-kick-stepL*43,0,-stepL*55);
            r.Pose(kick+stepR*43,0,-stepR*55);
            float sway=dance?rock*6:dizzy?turn*5:tease?shimmy*2:0;
            coat.Pose(sway+breath,0,breath*5+snap*22);
            float headAngle=kiss?-9*kissOut:shy?5.8f*shake-1.5f*cover:tease?-9*hold+shimmy*2:
                stretch?-6*lift:dizzy?turn*7:read?Sin(age*2.5f)*2:dance?-rock*9:wind*9-snap*17;
            float bow=cover*14+snap*36-wind*28+(read?13*hold:0)-lift*13;
            face.Pose(headAngle+drift,sway*1.7f-shake*24,bow,1-.018f*Abs(shake));
            hat.Pose(-headAngle*.27f+drift*2+lag*3,-lag*10,-44*recoil-hop*18-7*breath);
            locks.Pose(-sway*.43f+drift*1.2f+lag*2,-lag*16);
            float left=6,right=6;
            if(dance){left=48+46*rock;right=48-46*rock;}
            if(stretch){left=lift*112;right=lift*118;}
            if(dizzy){left=43+turn*23;right=43-turn*23;}
            if(tease){left=75*hold+shimmy*14;right=22*hold;}
            if(sneeze){left=24*wind+50*snap;right=left;}
            if(kiss){left=16*hold;right=69*Pulse(age,1.22f,.68f);}
            bool hiding=cover>.055f, kissing=kiss&&age>.18f&&age<.94f;
            bool reading=read&&hold>.04f;
            handL.Show(!hiding&&!reading);handR.Show(!hiding&&!reading&&!kissing);
            handL.Pose(-left);handR.Pose(right);
            if(hiding)
            {
                props.armL.Raise(cover,face);
                props.armR.Raise(cover,face);
            }
            else
            {
                props.armL.Show(false);
                if(kissing)props.armR.Raise(SmoothStep(0,1,(age-.18f)/.32f));
                else props.armR.Show(false);
            }
            props.book.Show(reading);
            if(reading)
            {
                float pageT=SmoothStep(0,1,Clamp01((Repeat(age,2.65f)-1.34f)/.89f));
                float arc=Sin(PI*pageT);
                props.book.Pose(-breath*1.7f,0,(1-hold)*69+breath*6,1,.58f+.42f*hold);
                props.page.Pose(0,0,-14*arc,Cos(PI*pageT),1+.52f*arc);
            }

            bool love=kiss&&age>1.14f&&progress<.89f;
            bool squintNow=sneeze&&age>.85f&&age<1.38f;
            bool shut=shy&&cover>.25f||kiss&&age>.29f&&age<1.11f||stretch&&lift>.77f;
            bool half=stretch&&!shut||sneeze&&wind>.21f&&!squintNow;
            bool laugh=dance&&Sin(beat*1.5f)>.04f;
            bool oneEye=tease&&age>.16f&&progress<.9f;
            bool regular=!love&&!squintNow&&!shut&&!half&&!dizzy&&!laugh;
            float scan=read?Repeat(age*.7f,1)*26-13:shy?-6:lookX;
            float down=read?14:shy?10:lookY;
            eyeL.Show(regular);eyeR.Show(regular&&!oneEye);
            eyeL.Pose(0,scan,down,1,blink);eyeR.Pose(0,scan,down,1,blink);
            brows.Pose(tease?5*hold:0,0,dizzy?-14:shy?8:wind*-16);
            happy.Show(laugh);closed.Show(shut);wink.Show(oneEye);squint.Show(squintNow);
            starL.Show(dance&&regular&&blink>.6f);starR.Show(dance&&regular&&blink>.6f);
            starL.Pose(0,scan,down);starR.Pose(0,scan,down);
            blush.Show(tease||kiss||sneeze);
            props.redL.Show(shy&&shut);props.redR.Show(shy&&shut);
            float blushScale=.48f+.52f*hold;
            props.redL.Pose(0,29,11,blushScale,blushScale);
            props.redR.Pose(0,-29,11,blushScale,blushScale);
            float pulse=.95f+.07f*Sin(13*age);
            props.heartL.Show(love);props.heartR.Show(love);
            props.heartL.Pose(0,0,0,pulse,pulse);props.heartR.Pose(0,0,0,pulse,pulse);
            props.spiralL.Show(dizzy);props.spiralR.Show(dizzy);
            props.spiralL.Pose(age*350);props.spiralR.Pose(-age*350);
            props.tiredL.Show(half);props.tiredR.Show(half);

            bool o=stretch&&lift>.25f||sneeze&&(wind>.2f||snap>.12f);
            bool smile=dance||kiss&&age>=1.1f;
            props.tongue.Show(oneEye);props.lips.Show(kiss&&age<1.1f);
            props.tongue.Pose(0,0,0,1,.90f+.12f*Sin(age*14));
            props.yawn.Show(o);props.yawn.Pose(0,0,0,.8f+.15f*lift,.64f+.36f*lift);
            props.worry.Show(dizzy);props.smirk.Show(tease&&!oneEye);
            grin.Show(smile);grin.Pose(0,0,0,1,.94f+.06f*Sin(age*10));
            open.Show(false);pout.Show(false);
            mouth.Show(!smile&&!dizzy&&!o&&!tease&&!kiss);
        }
    }
}
