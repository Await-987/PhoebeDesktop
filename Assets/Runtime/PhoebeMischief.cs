using UnityEngine;
using static UnityEngine.Mathf;

namespace Phoebe
{
    internal sealed partial class PhoebeRig
    {
        // Each arm has an independent elbow. Flipping the whole character would
        // swap her hairpin and ribbon, so reflect only the sleeve and mitten.
        sealed class PlayArm
        {
            readonly Bone upper, cuff, palm;
            readonly bool right;

            internal PlayArm(PhoebeRig rig, bool right)
            {
                this.right=right;
                upper=rig.Part(rig.coat,"upperSleeve",338,690,6,right?217:0,0,right);
                cuff=rig.Part(rig.coat,"forearm",280,760,14,0,0,right);
                palm=rig.Part(rig.coat,"glove",284,886,13,0,0,right);
            }

            internal void Show(bool visible)
            {
                upper.Show(visible); cuff.Show(visible); palm.Show(visible);
            }

            internal void Draw(float reach,float brace,float hug,float squeeze,float cover,Vector3 lip)
            {
                Show(true);
                float sign=right?-1:1;
                float shoulder=right?555:338;
                float elbow=45+57*reach;
                float y=783-89*reach;
                float angle=-21-75*reach;
                // Sweep the palms down in an arc. The mittens land on either side
                // of the chin, then the elbows tuck in as she pushes herself up.
                elbow=Lerp(elbow,114,brace);
                y=Lerp(y,835,brace);
                angle=Lerp(angle,52,brace);
                elbow=Lerp(elbow,55-8*squeeze,hug);
                y=Lerp(y,775+5*squeeze,hug);
                angle=Lerp(angle,116+3*squeeze,hug);
                float x=shoulder-sign*elbow;
                if(cover>0)
                {
                    // The mouth follows the head. Solve backward from the palm,
                    // offset slightly to keep the top half of the yawn visible.
                    angle=Lerp(angle,137,cover);
                    x=Lerp(x,435+lip.x-sign*106,cover)-sign*54*Sin(PI*cover);
                    y=Lerp(y,850-lip.y+116,cover);
                }
                angle*=sign;
                // Passing through vertical on the way down is the longest reach.
                y=Min(y,905-126*Cos(angle*Deg2Rad));
                var delta=new Vector2(x-shoulder,y-690);
                upper.Pose(Atan2(delta.x,delta.y)*Rad2Deg,0,0,1,Clamp(delta.magnitude/99,.52f,1.66f));
                cuff.Pose(angle,x-280,y-760);
                palm.Pose(angle,x+126*Sin(angle*Deg2Rad)-284,y+126*Cos(angle*Deg2Rad)-886);
            }
        }

        PlayArm playLeft,playRight;

        void ResetMischief()
        {
            playLeft?.Show(false); playRight?.Show(false);
            handL.Show(true); handR.Show(true);
            props.tiredL.Show(false); props.tiredR.Show(false);
            props.worry.Show(false); props.yawn.Show(false);
            props.redL.Show(false); props.redR.Show(false);
        }

        static float EaseBetween(float t,float start,float end) =>
            SmoothStep(0,1,(t-start)/(end-start));

        void DrawMischief(Act act,float age,float progress,float hold,float blink,float drift,float breath)
        {
            bool tumble=act==Act.Tumble, miss=act==Act.Pounce, caught=act==Act.Catch, sleepy=act==Act.Yawn;
            if(!tumble&&!miss&&!caught&&!sleepy)return;
            float sign=gestureRight?1:-1;
            float t=age;
            float Between(float a,float b,float c,float d) =>
                EaseBetween(t,a,b)*(1-EaseBetween(t,c,d));

            // A stumble has two unsteady steps. A pounce has a short wind-up
            // instead. The head comes up before the hips on either recovery.
            float trip=tumble?Pulse(t,.16f,.16f)-.82f*Pulse(t,.36f,.15f):0;
            float crouch=miss||caught?Pulse(t,.12f,.12f):0;
            float leap=miss||caught?Pulse(t,.285f,.145f):0;
            float dive=tumble?Between(.39f,.66f,.74f,1.15f):miss?Between(.16f,.40f,.48f,.83f):0;
            float hit=tumble?Pulse(t,.69f,.112f):miss?Pulse(t,.44f,.10f):caught?Pulse(t,.46f,.13f):0;
            float down=tumble?Between(.46f,.685f,1.52f,2.03f):miss?Between(.29f,.44f,.92f,1.42f):0;
            float chin=tumble?Between(.475f,.69f,1.04f,1.51f):miss?Between(.30f,.43f,.59f,.93f):0;
            float seat=tumble?Between(1.53f,2.01f,2.52f,3.04f):0;
            float laugh=tumble?Between(1.78f,1.99f,2.50f,2.81f):0;
            float stand=tumble?Pulse(t,2.99f,.19f):miss?Pulse(t,1.45f,.17f):0;
            float reach=tumble?Between(.06f,.42f,.49f,.69f):miss||caught?Between(.11f,.27f,.32f,.52f):0;
            float brace=tumble?Between(.51f,.68f,1.64f,2.1f):miss?Between(.32f,.45f,.99f,1.47f):0;
            float hug=caught?Between(.32f,.59f,1.42f,1.82f):0;
            float squeeze=hug*Sin((t-.54f)*10);
            float cover=sleepy?Between(.33f,.93f,1.47f,2.11f):0;
            float gape=sleepy?Between(.24f,.83f,1.30f,1.94f):0;
            float droop=sleepy?EaseBetween(t,0,.37f)*(1-.91f*gape):0;

            // Bend at the waist and neck, leaving the shoes tied to the floor.
            // Compensate the large head for torso foreshortening and tuck the
            // long hair under the brim before its tips touch the ground.
            float press=.09f*crouch+.074f*hit+.028f*Abs(squeeze)+.045f*droop
                +.02f*laugh*Abs(Sin(t*16))-.025f*stand;
            body.localPosition=new Vector3(sign*(5*leap+6*down+3*trip),-114+9*leap,0);
            body.localScale=new Vector3(K*(1+.3f*press),K*(1-press),K);
            float lean=sign*(trip*4+leap*3+dive*2+down*1.1f)+squeeze*1.6f;
            float drop=128*down+97*seat-11*stand+5*breath*(1-down);
            coat.Pose(-lean+.8f*breath*(1-down),sign*(trip*17+down*25+leap*15),drop,
                1,1-.23f*down-.105f*seat);
            float tilt=sign*(trip*4-2*leap-2*dive+5*(down-chin)+laugh*4)
                +drift*1.3f+5*squeeze-6*droop+4*gape;
            float bow=61*down+127*chin+15*hit+10*seat+21*droop-19*gape+12*hug;
            face.Pose(tilt,sign*13*down-11*squeeze,bow,1,1+.16f*down+.06f*seat);
            float fold=.255f*chin+.105f*down+.087f*seat;
            locks.Pose((1-down)*drift*1.3f,0,-268*fold,1,1-fold);
            hat.Pose(drift*1.5f-.27f*tilt+sign*hit*4,0,12*hit-14*stand-6*breath-8*leap);

            float feet=sign*trip;
            float spread=50*seat+13*down;
            float tuck=52*leap+34*down;
            void Shoe(Bone shoe,float angle,float x,float lift)
            {
                float rad=angle*Deg2Rad;
                float sole=176*(1-Cos(rad))-70*Abs(Sin(rad))-2.7f;
                shoe.Pose(angle,x,sole-tuck-lift,1,1-.32f*down);
            }
            Shoe(l,-spread-22*feet-24*leap,-17*seat,49*Max(0,feet));
            Shoe(r,spread-22*feet+24*leap,17*seat,49*Max(0,-feet));

            handL.Show(false); handR.Show(false);
            if(playLeft==null)
            {
                playLeft=new PlayArm(this,false);
                playRight=new PlayArm(this,true);
            }
            var lip=cover>0?coat.t.InverseTransformPoint(face.t.TransformPoint(-4,54,0)):Vector3.zero;
            playLeft.Draw(reach,brace,hug,squeeze,gestureRight?0:cover,lip);
            playRight.Draw(reach,brace,hug,squeeze,gestureRight?cover:0,lip);

            bool flinch=tumble?t>.59f&&t<1.17f:miss&&t>.37f&&t<.68f;
            bool happyNow=laugh>.35f||hug>.57f;
            bool shut=sleepy&&gape>.43f;
            bool heavy=sleepy&&!shut&&t>.12f;
            bool eyes=!flinch&&!happyNow&&!shut&&!heavy;
            float scan=miss?sign*11*hold:tumble?sign*(trip*8-9*down):lookX;
            float up=-10*(down-chin);
            eyeL.Show(eyes); eyeR.Show(eyes);
            eyeL.Pose(0,scan,up,1,blink); eyeR.Pose(0,scan,up,1,blink);
            squint.Show(flinch); closed.Show(shut); happy.Show(happyNow); wink.Show(false);
            props.tiredL.Show(heavy); props.tiredR.Show(heavy);
            brows.Pose(0,0,10*droop-13*reach+7*chin-7*(down-chin));
            bool sparkle=(miss||caught)&&eyes&&reach>.45f&&blink>.6f;
            starL.Show(sparkle); starR.Show(sparkle);
            starL.Pose(0,scan,up); starR.Pose(0,scan,up);
            bool flushed=tumble&&t>1.13f&&progress<.91f;
            props.redL.Show(flushed); props.redR.Show(flushed);
            props.redL.Pose(0,23,9); props.redR.Pose(0,-23,9);
            blush.Show(hug>.3f||gape>.35f);
            bool worried=tumble&&t>.56f&&t<1.77f;
            bool poutNow=miss&&t>.47f&&progress<.87f;
            bool round=!worried&&!poutNow&&!happyNow&&(reach>.24f||Abs(trip)>.2f);
            props.yawn.Show(gape>.09f); props.yawn.Pose(0,0,0,.53f+.47f*gape,.3f+.74f*gape);
            props.worry.Show(worried); pout.Show(poutNow); open.Show(round);
            grin.Show(happyNow); grin.Pose(0,0,0,1,.87f+.12f*Sin(t*14));
            mouth.Show(!happyNow&&!round&&!poutNow&&!worried&&gape<=.09f);
        }
    }
}
