using UnityEngine;
using static UnityEngine.Mathf;

namespace Phoebe
{
    internal sealed partial class PhoebeRig
    {
        const float TurnProfileYaw=54;
        // Both directions have their own drawings at 18, 27, ... 81 degrees.
        // Let the hair pass behind the sleeve. Only the chin overlaps the collar.
        sealed class TurnViews
        {
            internal readonly Bone pivot;
            readonly Bone pin,brim,sleeveL,sleeveR;
            readonly SpriteRenderer chin,portrait,hat;
            readonly SpriteRenderer pinInk;
            readonly int[] pinViews=new int[16];
            readonly Sprite[,] clips;
            readonly Sprite[] chins=new Sprite[16],heads=new Sprite[16],hats=new Sprite[48];
            readonly Vector2[] pins=new Vector2[16];
            internal int Index {get;private set;}=-1;
            internal TurnViews(PhoebeRig rig)
            {
                pivot=rig.Part(null,"Oblique view",440,500);
                pin=rig.Part(pivot,"TomatoClip",0,0,9);
                brim=rig.Part(pivot,"Turn brim",440,170);
                SpriteRenderer Ink(Bone parent,int layer,float y)
                {
                    var r=new GameObject("Turn ink").AddComponent<SpriteRenderer>();
                    r.transform.SetParent(parent.t,false);
                    r.transform.localPosition=new Vector3(0,y,0);
                    r.sortingOrder=InkOrder(layer);
                    return r;
                }
                sleeveL=rig.Part(rig.front,"sideArm",367,705,8);
                sleeveR=rig.Part(rig.front,"rightSleeve",515,705,8);
                chin=Ink(pivot,9,-124);
                portrait=Ink(pivot,3,44);
                hat=Ink(brim,10,0);
                pinInk=pin.t.GetComponentInChildren<SpriteRenderer>(true);
                clips=rig.clipArt;
                var art=Resources.Load<Texture2D>("TurnHeads");
                var caps=Resources.Load<Texture2D>("TurnHats");
                var anchors=Resources.Load<TextAsset>("TurnPins").text.Split('\n');
                Sprite Piece(Texture2D atlas,Rect rect,float scale,string key)
                {
                    var sprite=Sprite.Create(atlas,rect,Vector2.one*.5f,scale,0,SpriteMeshType.FullRect);
                    sprite.name=key;
                    rig.sheet.Add(key,(sprite,Vector2.zero));
                    return sprite;
                }
                for(int k=0;k<16;k++)
                {
                    int x=k%4*512,y=(3-k/4)*512;
                    chins[k]=Piece(art,new Rect(x,y,512,44),.5f,"Turn head "+k);
                    heads[k]=Piece(art,new Rect(x,y+44,512,468),.5f,"Turn locks "+k);
                    var a=anchors[k].Split(',');
                    // 0 is hidden, 1 uses the usual pin. The other three
                    // views have a curved edge where the hair covers it.
                    int clip=pinViews[k]=int.Parse(a[2]);
                    pins[k]=new Vector2(int.Parse(a[0]),int.Parse(a[1]));
                    if(clip>=2)clips[1,clip]=Piece(caps,new Rect(1200+128*(clip-2),76,128,128),2f/3,"Turn pin "+k);
                }
                for(int k=0;k<48;k++)
                    hats[k]=Piece(caps,new Rect(k%5*400,(9-k/5)*204,400,204),.4f,"Turn hat "+k);
            }
            internal void Dress(int style,int clip)
            {
                if(Index<0)return;
                hat.sprite=hats[style*16+Index];
                pinInk.sprite=clips[clip,pinViews[Index]];
                pin.Show(pinInk.sprite!=null);
            }
#if UNITY_EDITOR
            internal bool Matches(int style,int clip)
            {
                if(Index<0)return !pivot.t.gameObject.activeSelf&&!sleeveL.t.gameObject.activeSelf&&!sleeveR.t.gameObject.activeSelf;
                return pivot.t.gameObject.activeInHierarchy&&portrait.sprite==heads[Index]&&
                    chin.sprite==chins[Index]&&hat.sprite==hats[style*16+Index]&&
                    pinInk.sprite==clips[clip,pinViews[Index]]&&
                    pin.t.gameObject.activeInHierarchy==(clip!=0&&pinViews[Index]!=0)&&
                    pivot.t.localScale==Vector3.one&&Abs(pivot.t.localPosition.x)<=35;
            }
#endif
            internal void Hide()
            {
                pivot.Show(false);
                sleeveL.Show(false);sleeveR.Show(false);
                Index=-1;
            }
            internal void Pose(int k,float yaw,float air,float lift,float dip,int style,int clip)
            {
                Index=k;
                bool frontView=Abs(yaw)<=TurnProfileYaw;
                bool cross=frontView&&Abs(yaw)>=32;
                sleeveL.Show(cross&&yaw>0);
                sleeveR.Show(cross&&yaw<0);
                portrait.sortingOrder=frontView?3:6;
                pivot.Show(true);
                float sign=Sign(yaw),u=EaseBetween(Abs(yaw),13,88);
                if(cross)
                {
                    float lead=Clamp01((Abs(yaw)-32)/24);
                    float x=Lerp(566,421,lead);
                    (sign>0?sleeveL:sleeveR).Pose(sign*Lerp(36,20,lead),sign>0?x-367:365-x,dip);
                }
                pivot.Pose(-sign*Lerp(.35f,.9f,u),sign*Lerp(-4,20,u)+sign*16*Sin(PI*u),dip-6*air*u);
                chin.sprite=chins[k];portrait.sprite=heads[k];
                Dress(style,clip);
                brim.Pose(-sign*2*(1-u),-sign*(11*u+16*Sin(PI*u)),lift);
                var pos=pins[k];
                pin.Pose(0,pos.x,pos.y);
            }
        }
        TurnViews oblique;
        static int ObliqueIndex(float yaw)
        {
            int angle=FloorToInt(Abs(yaw)/9+.5f);
            return angle>=2&&angle<=9?angle-2+(yaw<0?8:0):-1;
        }

        // Extra angles use the original jacket under the profile, and the
        // original profile tucked behind the sweeping hair at the far shoulder.
        Bone leftCheek,rightCheek,turnClip;
        void SetupTurn()
        {
            oblique=new TurnViews(this);
            oblique.Hide();
            leftCheek=Part(back,"sideFace",420,435,3);
            rightCheek=Part(back,"rightFace",460,435,3);
            leftCheek.Show(false);rightCheek.Show(false);
            turnClip=Part(leftCheek,"TomatoClip",0,0,4,252,305);
            turnClip.Show(Clip!=0);
            Part(leftCheek,"sideBlink",203,514,4).Pose(0,0,1,1,-1);
            Part(rightCheek,"sideBlink",203,514,4,474,0,true).Pose(0,0,1,1,-1);
        }

        void EndTurn()
        {
            oblique.Hide();
            face.Show(true);handL.Show(true);handR.Show(true);
            leftSide.EndTurn();rightSide.EndTurn();
            leftCheek.Show(false);rightCheek.Show(false);
        }

        // A single hop. Turn fastest at the top, while the two feet are free.
        static float TurnAngle(float p)
        {
            float turn=360*EaseBetween(p,.095f,.885f);
            return turn<=180?turn:turn-360;
        }

        void DrawTurn(float p,float yaw,float drift,float breath,float blink)
        {
            float start=Pulse(p,.146f,.136f), land=Pulse(p,.813f,.107f);
            float hop=Clamp01((p-.203f)/.558f);
            float air=4*hop*(1-hop);
            float spread=EaseBetween(p,.085f,.31f)*(1-EaseBetween(p,.683f,.945f));
            float side=Sin(yaw*Deg2Rad),facing=Cos(yaw*Deg2Rad);
            float tilt=1.9f*start-1.7f*land+.5f*side;
            float dip=34*start+44*land-11*Pulse(p,.92f,.078f);
            float floatHat=-24*air+14*Pulse(p,.82f,.086f)-9*Pulse(p,.9f,.08f);
            body.localPosition+=new Vector3(0,25*air,0);

            int k=ObliqueIndex(yaw);
            bool angled=k>=0;
            face.Show(!angled);
            if(angled)oblique.Pose(k,yaw,air,floatHat,dip,Headwear,Clip);
            else oblique.Hide();

            if(back.t.gameObject.activeSelf)
            {
                // The crown leads the turn. The ends of the hair follow a beat later.
                float peek=EaseBetween(Abs(side),.34f,.91f);
                turnClip.Show(Clip!=0);
                leftCheek.Show(side>0&&peek>.18f);
                rightCheek.Show(side<0&&peek>.18f);
                float offset=82-112*peek;
                (side>0?leftCheek:rightCheek).Pose(-3*side,side>0?offset:-offset,-26,.91f,.93f);
                float sweep=side<0?Lerp(46,104,peek):104;
                hair.Pose(8*side-1,sweep*side+5,-8*air,1-.19f*peek);
                backHat.Pose(-18*side+1,11*side,floatHat,1-.09f*peek);
                gripL.Pose(-10-6*side,-24*side,7);
                gripR.Pose(10-6*side,-24*side,7);
                bl.Pose(-14-2*side,-9+46*peek,-35-8*side);
                br.Pose(14-2*side,9-46*peek,-35+8*side);
                return;
            }
            if(!front.t.gameObject.activeSelf)
            {
                (yaw<0?rightSide:leftSide).Turn(this,facing,air,floatHat,angled);
                return;
            }

            props.Prepare(this,Act.Spin);
            float rest=1-spread;
            float swing=(45-49*side*side)*spread+3*drift*rest;

            if(angled)
            {
                // Rotate the leading arm in over the lapel before the profile
                // takes over. Keep both feet under the moving shoulder line.
                float turn=EaseBetween(Abs(yaw),14,60),sign=Sign(yaw);
                coat.Pose(tilt,-8*side,dip,1-.08f*turn);
                var close=side>0?handR:handL;
                var far=side>0?handL:handR;
                close.Show(Abs(yaw)<32);far.Show(true);
                close.Pose(sign*Lerp(swing+10*Abs(side),-6,turn),-sign*32*turn);
                far.Pose(-sign*Lerp(swing-10*Abs(side),3,turn),sign*4*turn);
                l.Pose(Lerp((-13+7*side)*air,-11,turn),36*turn,-air*(34+22*side));
                r.Pose(Lerp((13+7*side)*air,11,turn),-36*turn,-air*(34-22*side));
                return;
            }

            handL.Show(true);handR.Show(true);
            coat.Pose(tilt+.9f*breath*rest,-7*side,5*breath*rest+dip);
            handL.Pose(-swing+10*side,16*side);
            handR.Pose(swing+10*side,16*side);
            l.Pose((-13+7*side)*air,0,-air*(34+22*side));
            r.Pose((13+7*side)*air,0,-air*(34-22*side));

            // Move the complete original face as a unit, keeping the fringe,
            // eyes and pin together. Counter the motion at the back of the head.
            float glance=-(side>0?82:58)*side+6*start;
            face.Pose((-lookX*.18f+1.5f*drift)*rest+tilt-3*side,glance);
            locks.Pose(1.4f*drift*rest+1.8f*side,-glance*.83f);
            hat.Pose(1.35f*drift*rest-14*side,-glance*.90f,6*breath*rest+floatHat);
            // Pin the centre of the hair mass over the collar in body space.
            // The cheeks turn inside the hair without dragging the head sideways.
            float centre=body.InverseTransformPoint(locks.t.position).x;
            float correction=(-10-12*side-centre)*EaseBetween(p,0,.13f)*(1-EaseBetween(p,.86f,1));
            face.t.position+=body.TransformVector(correction,0,0);
            bool smile=p>.12f&&p<.915f;
            bool winkNow=p>.77f&&p<.91f;
            eyeL.Show(!smile||winkNow);eyeR.Show(!smile);
            eyeL.Pose(0,lookX*rest,lookY*rest,1,winkNow?1:blink);
            eyeR.Pose(0,lookX*rest,lookY*rest,1,blink);
            closed.Show(false);happy.Show(smile&&!winkNow);squint.Show(false);
            wink.Show(winkNow);wink.Pose();
            starL.Show(winkNow);starL.Pose();starR.Show(false);
            brows.Show(true);brows.Pose(0,0,-5*spread);blush.Show(smile);
            open.Show(false);pout.Show(false);mouth.Show(!smile);
            grin.Show(smile);grin.Pose(0,0,0,1,.86f+.12f*spread);
        }

        sealed partial class SideView
        {
            Bone turnCoat;
            internal void EndTurn()
            {
                turnCoat?.Show(false);
                profile.Show(true);brim.Show(true);
                ribbon.Show(true);
                lid.Pose();
            }
            internal void Turn(PhoebeRig rig,float facing,float air,float hatLift,bool angled)
            {
                // Use the actual left and right drawings, including the ribbon
                // and cuff details. The trailing shoe bends back in the air.
                float arc=facing*sign;
                float quarter=EaseBetween(facing,.11f,.65f);
                if(turnCoat==null)turnCoat=rig.Part(torso,"coat",441,740,5);
                turnCoat.Show(quarter>.05f);
                if(quarter>.05f)turnCoat.Pose(-sign*2,sign*(-70+38*quarter),0,.72f+.23f*quarter);
                // The left profile's fringe is wider. Bring its collar over
                // the supporting foot while keeping the brim on the turn axis.
                float align=sign>0?16*quarter:0;
                torso.Pose(-sign+2*arc,8*arc+17*sign+align,-6*air);
                brim.Pose(12*Abs(arc)*sign,-6*arc-align,hatLift);
                ribbon.Show(quarter<=.05f);
                ribbon.Pose(sign*(9+14*facing));
                sleeve.Pose(42*arc-3*sign,33*arc+7*sign,1);
                farHand.Pose(-43*arc,-33*arc,-4);
                nearBoot.Pose(sign*(8+9*facing),88*arc+27*sign,-26*air);
                farBoot.Pose(-sign*(13-7*facing),-73*arc+27*sign,-39*air);
                profile.Show(!angled);brim.Show(!angled);
                eye.Show(false);lid.Show(!angled);lid.Pose(0,0,1,1,-1);
            }
        }
    }
}
