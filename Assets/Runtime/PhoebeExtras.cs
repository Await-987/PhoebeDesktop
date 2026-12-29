using UnityEngine;
using static UnityEngine.Mathf;

namespace Phoebe
{
    internal enum TouchZone { Body, Hat, Head, Cheek, Nose, Hand }

    internal sealed partial class PhoebeRig
    {
        // Transform the opaque pixel at mouse-down back to the character's design space.
        // Keep that hit while the head tilts, regardless of release position.
        internal TouchZone Hit(Vector2 offset, out int direction)
        {
            direction=offset.x<0?-1:1;
            if(!front.t.gameObject.activeSelf)
                return offset.y< -163 ? TouchZone.Hat : offset.y< -106 ? TouchZone.Head : TouchZone.Body;
            var world=body.parent.TransformPoint(offset.x,-114-offset.y,0);
            Vector2 Local(Bone b)
            {
                var p=b.t.InverseTransformPoint(world);
                return b.origin+new Vector2(p.x,-p.y);
            }
            var p=Local(face);
            direction=p.x<427?-1:1;
            if(Local(hat).y<209 || p.y<320&&Abs(p.x-433)>344)return TouchZone.Hat;
            if(p.y<465)return TouchZone.Head;
            if(p.y<650)
            {
                if(Abs(p.x-423)<48 && p.y>510 && p.y<582)return TouchZone.Nose;
                if(Abs(p.x-426)>57 && Abs(p.x-426)<246)return TouchZone.Cheek;
                return p.y<553 ? TouchZone.Head : TouchZone.Body;
            }
            p=Local(coat);
            return p.y>785&&p.y<958&&Abs(p.x-445)>128 ? TouchZone.Hand : TouchZone.Body;
        }

        Bone pawL,pawR,quilt,tearL,tearR,plead,flatLip,arch;
        SpriteMask ledgeMask;
        Sprite cutout;

        void SetupExtras()
        {
            pawL=Part(front,"mitt",215,807,21);
            pawR=Part(front,"mitt",215,807,21,450,0,true);
            quilt=Part(front,"quilt",440,1075,18);
            tearL=Part(face,"teardrop",300,573,12);
            tearR=Part(face,"teardrop",300,573,12,255,0,true);
            plead=Part(face,"plead",425,444,11);
            arch=Part(face,"arch",425,444,11);
            flatLip=Part(face,"flatLip",425,594,11);
            // A stencil at the ledge clips the pet only. The actual window remains untouched.
            ledgeMask=new GameObject("Window edge").AddComponent<SpriteMask>();
            ledgeMask.transform.SetParent(body,false);
            cutout=Sprite.Create(Texture2D.whiteTexture,new Rect(0,0,1,1),Vector2.one*.5f,1,0,SpriteMeshType.FullRect);
            ledgeMask.sprite=cutout;
            ledgeMask.transform.localPosition=new Vector3(0,630,0);
            ledgeMask.transform.localScale=new Vector3(1100,1260,1);
            foreach(var ink in front.t.GetComponentsInChildren<SpriteRenderer>(true))
                ink.maskInteraction=SpriteMaskInteraction.VisibleInsideMask;
            ResetExtra();
        }
        void ResetExtra()
        {
            if(!ledgeMask)return;
            ledgeMask.enabled=false;
            foreach(var ink in front.t.GetComponentsInChildren<SpriteRenderer>(true))
                ink.maskInteraction=SpriteMaskInteraction.None;
            front.Pose();pawL.Show(false);pawR.Show(false);quilt.Show(false);
            tearL.Show(false);tearR.Show(false);plead.Show(false);arch.Show(false);flatLip.Show(false);
            handL.Show(true);handR.Show(true);brows.Show(true);
            props.tiredL.Show(false);props.tiredR.Show(false);props.armR.Show(false);
        }
        void DrawExtra(Act act,float age,float progress,float hold,float blink,float drift,float breath)
        {
            if(!ledgeMask)SetupExtras();
            bool hide=act==Act.Hide, sleep=act==Act.Blanket, doubt=act==Act.Doubt,
                 cry=act==Act.Tears, proud=act==Act.Proud, laugh=act==Act.Giggle;
            bool half=doubt&&hold>.36f;
            float tilt=gestureRight?1:-1;
            float shake=Sin(age*19)*hold;
            if(hide)
            {
                if(!ledgeMask.enabled)
                {
                    foreach(var ink in front.t.GetComponentsInChildren<SpriteRenderer>(true))
                        ink.maskInteraction=SpriteMaskInteraction.VisibleInsideMask;
                    ledgeMask.enabled=true;
                }
                // The fingertips stay attached while the head ducks below the ledge.
                float duck=SmoothStep(0,1,Min(age/.42f,(1-progress)/.16f));
                float timid=Pulse(progress,.125f,.11f)+Pulse(progress,.54f,.12f);
                float depth=duck*(467+557*timid+17*breath);
                float side=tilt*duck*(SmoothStep(-1,1,(progress-.46f)/.15f));
                body.localRotation=Quaternion.identity;
                front.Pose(0,70*side,depth);
                face.Pose(4*side+drift,0,14);
                pawL.Show(duck>.09f);pawR.Show(duck>.09f);
                pawL.Pose(9,-side*43,243-depth+100*(1-duck));
                pawR.Pose(-9,-side*43,243-depth+100*(1-duck));
                eyeL.Pose(0,lookX+side*8,-5+lookY,1,blink);
                eyeR.Pose(0,lookX+side*8,-5+lookY,1,blink);
                mouth.Show(false);open.Show(true);
                return;
            }
            if(sleep)
            {
                float bed=SmoothStep(0,1,Min(age/.95f,(1-progress)/.09f));
                quilt.Show(true);
                quilt.Pose(0,0,18*(1-bed),.45f+.55f*bed,.04f+(.99f+.021f*breath)*bed);
                face.Pose(-7*bed+drift,0,(91+10*breath)*bed);
                l.Pose(-14*bed,0,-105*bed);r.Pose(14*bed,0,-105*bed);
                handL.Show(bed<.39f);handR.Show(bed<.39f);
                eyeL.Show(false);eyeR.Show(false);closed.Show(true);
                return;
            }
            float angle=(cry?3*shake:doubt?tilt*10:proud?-6:-3)*hold;
            face.Pose(angle+drift,0,cry?20*hold:proud?-21*hold:0);
            hat.Pose(-angle*.25f+drift*1.5f,0,-7*breath);
            coat.Pose(0,0,laugh?-13*Abs(shake):5*breath);
            bool joy=(laugh||proud)&&hold>.4f;
            eyeL.Show(!half&&!joy);eyeR.Show(!half&&!joy);
            happy.Show(joy);props.tiredL.Show(half);props.tiredR.Show(half);
            brows.Show(!cry&&!doubt);plead.Show(cry);arch.Show(doubt);
            mouth.Show(false);flatLip.Show(doubt);pout.Show(cry);grin.Show(laugh||proud);
            blush.Show(!doubt);
            if(cry)
            {
                float size=hold*(.9f+.11f*shake);
                tearL.Show(true);tearR.Show(true);
                tearL.Pose(0,-19,8*shake,size,size);
                tearR.Pose(0,18,20*Pulse(progress,.66f,.15f),size,size);
            }
            if(proud){handL.Pose(-37*hold);handR.Pose(37*hold);}
            if(laugh)
            {
                handR.Show(hold<.08f);
                if(hold>=.08f)props.armR.Raise(hold);else props.armR.Show(false);
            }
        }
    }
}
