using static UnityEngine.Mathf;

namespace Phoebe
{
    internal sealed partial class PhoebeRig
    {
        // The two profile views are drawn in their final screen orientation.
        // Only symmetrical garment and foot parts reuse a reflected sprite.
        sealed class SideView
        {
            internal readonly Bone root;
            readonly Bone nearBoot,farBoot,torso,eye,lid,brim,ribbon,sleeve,farHand;
            readonly float sign;
            internal SideView(PhoebeRig rig,bool right)
            {
                sign=right?-1:1;
                root=rig.Part(null,right?"Facing right":"Facing left",440,1080);
                farBoot=rig.Part(root,"sideBoot",378,900,1,right?75:49,0,right);
                nearBoot=rig.Part(root,"sideBoot",378,900,3,right?88:36,0,right);
                torso=rig.Part(root,"Profile torso",right?466:414,885);
                rig.Part(torso,"sideSkirt",400,758,4,right?80:0,0,right);
                farHand=rig.Part(torso,"grip",350,699,2,right?201:-21,0,right);
                if(right)
                {
                    rig.Part(torso,"rightFace",460,435,6);
                    brim=rig.Part(torso,"rightHat",470,172,9);
                    ribbon=rig.Part(torso,"rightSash",564,682,8);
                    sleeve=rig.Part(torso,"rightSleeve",515,705,10);
                }
                else
                {
                    rig.Part(torso,"sideFace",420,435,6);
                    brim=rig.Part(torso,"sideHat",410,172,9);
                    ribbon=rig.Part(torso,"sash",282,682,8);
                    sleeve=rig.Part(torso,"sideArm",367,705,10);
                }
                eye=rig.Part(torso,"sideEye",203,514,7,right?474:0);
                lid=rig.Part(torso,"sideBlink",203,514,7,right?474:0,0,right);
            }

            // In the contact half the sole travels back by one step, cancelling
            // horizontal motion. The recovery half lifts the toe before touchdown.
            void Step(Bone shoe,float cycle)
            {
                float t=Repeat(cycle,1);
                float offset=t<.5f?Lerp(-93,93,2*t):93*Cos(2*PI*(t-.5f));
                float lift=t<.5f?0:-49*Sin(2*PI*t);
                float angle=Asin(offset/174);
                float correction=174*(1-Cos(angle))-Abs(Sin(angle))*51;
                shoe.Pose(sign*angle*Rad2Deg,0,correction-lift);
            }
            internal void Draw(PhoebeRig rig,Act act,float cycle,float blink,float drift,float breath)
            {
                bool walking=act==Act.Walk, climbing=act==Act.Climb, vault=act==Act.Vault;
                float stride=0,bounce=0;
                if(walking)
                {
                    if(cycle<0)cycle=rig.phase/(PI*2);
                    Step(nearBoot,cycle);
                    Step(farBoot,cycle+.5f);
                    stride=Cos(cycle*PI*2);
                    bounce=Abs(Sin(cycle*PI*2));
                }
                else
                {
                    if(climbing)stride=Sin(rig.phase);
                    if(vault)stride=.72f;
                    float reach=climbing?-79:0;
                    float lift=climbing?110:0;
                    nearBoot.Pose(-sign*stride*43,sign*reach,-Max(0,Cos(rig.phase))*lift);
                    farBoot.Pose(sign*stride*43,sign*reach,-Max(0,-Cos(rig.phase))*lift);
                    bounce=Abs(stride);
                }
                torso.Pose(sign*((climbing?4:1)+stride*1.4f),0,4*breath-bounce*(climbing?27:17));
                brim.Pose(sign*(1.5f*drift+2*stride),0,-8*bounce-rig.trail*.39f);
                ribbon.Pose(sign*(-8*bounce-rig.trail*.28f+3*drift));
                sleeve.Pose(sign*(climbing?-86+stride*28:vault?-56:stride*28),sign*(climbing?-70:0),climbing?-45:0);
                farHand.Pose(sign*(climbing?-88-stride*28:-stride*28),sign*(climbing?-51:0),climbing?-30:0);
                eye.Show(blink>.38f);
                eye.Pose(0,-5*sign,-4,1,blink);
                lid.Show(blink<=.38f);
            }
        }
    }
}
