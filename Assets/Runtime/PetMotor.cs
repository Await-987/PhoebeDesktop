using System;
using UnityEngine;
using static UnityEngine.Mathf;
using Rng = UnityEngine.Random;

namespace Phoebe
{
    // Feet use native desktop coordinates (positive Y goes down).
    internal sealed partial class PetMotor
    {
        internal Act Action { get; private set; }
        internal float Age { get; private set; }
        internal float Progress => Clamp01(Age / duration);
        internal Vector2 Feet {get; private set;}
        internal float SpeedY {get; private set;}
        internal float StepCycle {get;private set;}
        internal int Facing {get;private set;}=-1;
        internal bool Paused {get;private set;}
        internal bool OnFloor => floor == IntPtr.Zero;
        internal bool Held => Action==Act.Lift;
        internal float Zoom {get;private set;}
        internal RectInt Bounds => surfaces.Area;

        readonly DesktopSurfaces surfaces;
        readonly Action<string> emit;
        IntPtr floor, goal;
        Ledge support, ladder;
        int commandOnLanding;
        bool approaching, wall, edgeLeft, intro=true;
        float duration=1, nextSleep, surveyTime, arcHeight, walkSpeed, nextAccent;
        float shakeAnchor, shakeWindow;
        int reversals, shakeSign;
        Vector2 start, end;
        float margin=>84*Zoom;
        float topLimit=>Bounds.yMin+209*Zoom;
        float minX=>Bounds.xMin+margin;
        float maxX=>Max(minX,Bounds.xMax-margin);
        float wallX=>wall?(edgeLeft?minX:maxX):edgeLeft?ladder.Left-64*Zoom:ladder.Right+64*Zoom;
        float grabY=>wall?Bounds.yMax:Min(Bounds.yMax,Max(ladder.Top+113*Zoom,ladder.Bottom+40*Zoom));
        float platformLeft=>OnFloor?minX:support.Left+margin;
        float platformRight=>OnFloor?maxX:support.Right-margin;

        internal PetMotor(DesktopSurfaces surfaces,float zoom,Action<string> emit,
                          Action<string,float> say=null,int bond=0,bool allowsVisits=true)
        {
            this.surfaces=surfaces;this.emit=emit;
            this.say=say;Mind=new PetMind(bond,allowsVisits);
            Zoom=zoom;Scan();
            Feet=new Vector2(Lerp(minX,maxX,.67f),Bounds.yMax);
            Begin(Act.Wave,1.85f);
        }
        void Begin(Act act,float span)
        {
            Action=act;Age=0;duration=Max(.001f,span);nextSleep=0;nextAccent=0;
            switch(act)
            {
                case Act.Wave:case Act.Spin:case Act.Invite:emit("stars");break;
                case Act.Love:case Act.Nuzzle:emit("love");break;
                case Act.Pout:case Act.Lift:emit("surprise");break;
                case Act.Landing:emit("land");break;
                case Act.Dizzy:emit("dizzy");break;
                case Act.Kiss:nextAccent=.95f;break;
                case Act.Sneeze:nextAccent=1.03f;break;
                case Act.Shy:nextAccent=1.34f;break;
            }
        }
        bool Find(IntPtr id,out Ledge found)
        {
            foreach(var ledge in surfaces.Ledges)
                if(ledge.Id==id){found=ledge;return true;}
            found=default;return false;
        }
        void Scan()
        {
            surveyTime=.18f;
            surfaces.Refresh(CeilToInt(margin*2+1),CeilToInt(213*Zoom));
        }
        Vector2 Constrain(Vector2 p)=>new Vector2(Clamp(p.x,minX,maxX),Clamp(p.y,topLimit,Bounds.yMax));

        void Follow()
        {
            if(Held||Floating)return;
            if(Action==Act.Climb||Action==Act.Vault||approaching)
            {
                if(!wall)
                {
                    if(!Find(ladder.Id,out var live)||!(edgeLeft?live.LeftFree:live.RightFree))
                    {Fall();return;}
                    float dx=live.Left-ladder.Left,dy=live.Top-ladder.Top;
                    if(!edgeLeft)dx=live.Right-ladder.Right;
                    ladder=live;
                    if(approaching)
                    {
                        end.x=wallX;
                        if(Action==Act.Jump)end.y=grabY;
                    }
                    else
                    {
                        var delta=new Vector2(dx,dy);
                        start+=delta;end+=delta;Feet+=delta;
                    }
                }
            }
            if(Action==Act.Climb||Action==Act.Jump||Action==Act.Vault||Action==Act.Drop)return;
            if(!OnFloor)
            {
                if(!Find(floor,out var live)){Fall();return;}
                var delta=new Vector2(live.FrameLeft-support.FrameLeft,live.Top-support.Top);
                support=live;Feet+=delta;start+=delta;end+=delta;
                if(Feet.x<platformLeft-2||Feet.x>platformRight+2){Fall();return;}
                if(Action==Act.Walk)end.x=Clamp(end.x,platformLeft,platformRight);
            }
            else Feet=Constrain(new Vector2(Feet.x,Bounds.yMax));
        }

        void Walk(float target)
        {
            start=Feet;
            end=new Vector2(Clamp(target,platformLeft,platformRight),Feet.y);
            Facing=end.x<Feet.x?-1:1;
            float pace=Visiting?345:approaching?232:Mind.Feeling==Mood.Playful?198:Mind.Energy<.4f?109:148;
            walkSpeed=pace*Zoom;
            StepCycle=.25f;
            Begin(Act.Walk,Max(.16f,Abs(end.x-Feet.x)/(Zoom*pace)));
        }
        internal void Resize(float zoom)
        {
            Zoom=zoom;Scan();Feet=Constrain(Feet);
            Fall();
        }
        internal void Drag(Vector2 point,float dt=0)
        {
            if(!Held)
            {
                commandOnLanding=0;
                CancelVisit();ClearLine();Mind.Postpone(35);
                intro=false;approaching=false;floor=IntPtr.Zero;Begin(Act.Lift,1);
                shakeAnchor=point.x;shakeWindow=0;shakeSign=reversals=0;
            }
            Feet=Constrain(point);
            if((shakeWindow-=dt)<=0)shakeSign=reversals=0;
            if(Abs(Feet.x-shakeAnchor)>72*Zoom)
            {
                int direction=Feet.x>shakeAnchor?1:-1;
                if(shakeSign!=0&&direction!=shakeSign)reversals++;
                shakeSign=direction;shakeWindow=.48f;shakeAnchor=Feet.x;
            }
        }
        internal void Drop()
        {
            if(!Held)return;
            if(reversals>=2)commandOnLanding=22;
            Scan();Fall();
        }
        bool Grounded=>Action!=Act.Climb&&Action!=Act.Jump&&Action!=Act.Drop&&Action!=Act.Vault
                       &&Action!=Act.WindUp&&!Held&&!Floating;
        void Fall(bool toGround=false)
        {
            if(Visiting)CancelVisit();
            approaching=false;floor=goal=IntPtr.Zero;
            start=Feet=Constrain(Feet);
            end=new Vector2(Feet.x,Bounds.yMax);
            if(!toGround)
                foreach(var ledge in surfaces.Ledges)
                    if(Feet.x>=ledge.Left+margin&&Feet.x<=ledge.Right-margin&&Feet.y<=ledge.Top+14*Zoom&&ledge.Top<end.y)
                    {goal=ledge.Id;end.y=ledge.Top;}
            Begin(Act.Drop,Max(.06f,Sqrt(Max(0,end.y-start.y)/(1290*Zoom))));
        }
        void Land()
        {
            floor=goal;Feet=end;
            if(!OnFloor)
            {
                if(!Find(floor,out support)||end.x<platformLeft||end.x>platformRight||Abs(end.y-support.Top)>5)
                {Fall();return;}
                Feet=new Vector2(Feet.x,support.Top);
            }
            Begin(Act.Landing,.28f);
        }

        void Bounce(bool down)
        {
            approaching=false;
            goal=down?IntPtr.Zero:floor;
            float x=Clamp(Feet.x+Facing*Rng.Range(85f,175f)*Zoom,down?minX:platformLeft,down?maxX:platformRight);
            if(Abs(x-Feet.x)<25*Zoom)
            {
                Facing=-Facing;
                x=Clamp(Feet.x+Facing*100*Zoom,platformLeft,platformRight);
            }
            end=new Vector2(x,down?Bounds.yMax:Feet.y);
            arcHeight=Zoom*(down?58:153);
            Begin(Act.WindUp,.17f);
        }
        void Leap(bool vault)
        {
            start=Feet;floor=IntPtr.Zero;
            arcHeight=Max(0,Min(arcHeight,Min(start.y,end.y)-topLimit));
            // Constant vertical acceleration. Solve the two segments from the apex.
            float apex=Min(start.y,end.y)-arcHeight;
            float halfG=1180*Zoom;
            float rise=Sqrt(Max(0,start.y-apex)/halfG);
            float span=rise+Sqrt(Max(0,end.y-apex)/halfG);
            Begin(vault?Act.Vault:Act.Jump,Max(.29f,span));
            arcHeight=halfG*duration*duration;
        }

        void Approach(bool instant)
        {
            approaching=true;Scan();
            float best=float.MaxValue;
            foreach(var s in surfaces.Ledges)
            {
                float left=s.LeftFree?Abs(Feet.x-s.Left+64*Zoom):float.MaxValue;
                float right=s.RightFree?Abs(Feet.x-s.Right-64*Zoom):float.MaxValue;
                if(Min(left,right)>=best)continue;
                best=Min(left,right);ladder=s;edgeLeft=left<=right;
            }
            wall=best==float.MaxValue;
            if(wall)edgeLeft=Feet.x<Bounds.center.x;
            if(!OnFloor||!Grounded||instant&&Abs(Feet.x-wallX)>430*Zoom)
            {
                // Catch the actual lower corner, even if a window floats high above the taskbar.
                floor=goal=IntPtr.Zero;
                end=new Vector2(wallX,grabY);
                Facing=wallX<Feet.x?-1:1;
                arcHeight=102*Zoom;Leap(false);
            }
            else Walk(wallX);
        }
        void ScaleEdge()
        {
            if(Feet.y>grabY+2)
            {
                goal=IntPtr.Zero;
                end=new Vector2(wallX,grabY);
                arcHeight=10*Zoom;
                Leap(false);
                return;
            }
            approaching=false;
            Facing=wall?(edgeLeft?-1:1):(edgeLeft?1:-1);
            start=Feet=new Vector2(wallX,Feet.y);
            float target=wall?Max(topLimit+18,Bounds.yMax-380*Zoom):ladder.Top+98*Zoom;
            end=new Vector2(wallX,Min(Feet.y,target));
            Begin(Act.Climb,Max(.34f,(start.y-end.y)/(180*Zoom)));
        }
        void PullUp()
        {
            if(wall)
            {
                Facing=-Facing;goal=IntPtr.Zero;
                end=new Vector2(Clamp(Feet.x+Facing*206*Zoom,minX,maxX),Bounds.yMax);
                arcHeight=49*Zoom;
            }
            else
            {
                goal=ladder.Id;
                float inset=Min(131*Zoom,(ladder.Right-ladder.Left)*.5f);
                end=new Vector2(edgeLeft?ladder.Left+inset:ladder.Right-inset,ladder.Top);
                arcHeight=55*Zoom;
            }
            Leap(true);
        }
        internal void Command(int cmd)
        {
            if(cmd==12)
            {
                Mind.SetVisits(!Mind.AllowsVisits);
                if(!Mind.AllowsVisits)
                {
                    if(Visiting)Fall();
                    CancelVisit();ClearLine();
                }
                return;
            }
            commandOnLanding=0;
            if(cmd==11){Call();return;}
            intro=false;
            bool airborne=Floating||visit==Visit.Rising||approaching&&Action==Act.Jump;
            CancelVisit();ClearLine();
            if(cmd==1)
            {
                Paused=!Paused;
                if(airborne){Fall();return;}
                if(Paused)
                {
                    approaching=false;
                    if(Grounded)Begin(Act.Idle,1);
                    else if(Action==Act.Climb)Fall();
                }
                return;
            }
            Mind.Postpone(30);
            if(cmd==3){Approach(true);return;}
            if(cmd==6){Fall(true);return;}
            if(!Grounded||airborne)
            {
                if(cmd==2||cmd==4||cmd==5||cmd>=20&&cmd<=29)commandOnLanding=cmd;
                Fall();
                return;
            }
            approaching=false;
            switch(cmd)
            {
                case 2:Mind.Play();Bounce(!OnFloor&&Feet.y-topLimit<50);break;
                case 4:Begin(Act.Doze,16);Line("就眯一小会儿…");break;
                case 5:Begin(Act.Wave,2);break;
                case 20:Begin(Act.Kiss,2.2f);break;
                case 21:Begin(Act.Shy,2.75f);break;
                case 22:Begin(Act.Dizzy,2.35f);break;
                case 23:Begin(Act.Stretch,2.65f);break;
                case 24:Begin(Act.Tease,2.15f);break;
                case 25:Begin(Act.Read,7.5f);break;
                case 26:Mind.Play();Begin(Act.Dance,4.28f);break;
                case 27:Begin(Act.Sneeze,2.05f);break;
                case 28:case 29:
                    int direction=cmd==28?-1:1;
                    float room=direction<0?Feet.x-platformLeft:platformRight-Feet.x;
                    if(room<60*Zoom&&!OnFloor){commandOnLanding=cmd;Fall(true);break;}
                    Walk(Feet.x+direction*310*Zoom);
                    if(room<1){Facing=direction;Begin(Act.Idle,.6f);}
                    break;
            }
        }
        int ledgeStep;
        void Think()
        {
            if(Paused||requested){Begin(Act.Idle,2);return;}
            if(intro){intro=false;Walk(Feet.x-155*Zoom);return;}
            if(Mind.Grumpy){Begin(Act.Sulk,3.2f);return;}
            if(OnFloor)ledgeStep=0;
            var plan=Mind.Choose(!OnFloor,Away);
            if(!OnFloor&&ledgeStep++>=2&&plan!=Pastime.Nap&&!Away)plan=Pastime.Sit;
            switch(plan)
            {
                case Pastime.Explore:Mind.Explore();Approach(false);break;
                case Pastime.Spin:Mind.Play();Begin(Act.Spin,1.32f);break;
                case Pastime.Dance:Mind.Play();Begin(Act.Dance,4.28f);break;
                case Pastime.Kiss:Begin(Act.Kiss,2.2f);break;
                case Pastime.Shy:Begin(Act.Shy,2.75f);break;
                case Pastime.Tease:Begin(Act.Tease,2.15f);break;
                case Pastime.Read:Begin(Act.Read,7.5f);break;
                case Pastime.Sneeze:Begin(Act.Sneeze,2.05f);break;
                case Pastime.Stroll:
                    if(platformRight-platformLeft<45*Zoom){Begin(Act.Sit,3.8f);break;}
                    float direction=Feet.x<(platformLeft+platformRight)*.5f?1:-1;
                    Walk(Feet.x+direction*Zoom*Rng.Range(175,380));break;
                case Pastime.Jump:Mind.Play();Bounce(!OnFloor&&Feet.y-topLimit<50);break;
                case Pastime.Sit:Begin(Act.Sit,Rng.Range(4f,7f));break;
                case Pastime.Watch:Begin(Act.Look,Away?8:3.6f);break;
                case Pastime.Peek:Facing=pointer.x<Feet.x?-1:1;Begin(Act.Peek,2.1f);break;
                case Pastime.Nap:Begin(Act.Doze,Rng.Range(12f,18f));break;
                default:Begin(Act.Wave,2.2f);break;
            }
        }
        internal void Tick(float dt)
        {
            surveyTime-=dt;
            if(surveyTime<=0){Scan();Follow();}
            SocialTick(dt);
            var before=Feet;Age+=dt;
            float p=Progress;
            switch(Action)
            {
                case Act.Walk:
                    // A moving window can cross our path. Follow the actual
                    // horizontal displacement rather than the initial heading.
                    float dx=MoveTowards(Feet.x,end.x,dt*walkSpeed)-Feet.x;
                    if(Abs(dx)>.001f)Facing=dx<0?-1:1;
                    Feet=new Vector2(Feet.x+dx,Feet.y);
                    StepCycle=Repeat(StepCycle+Abs(dx)/(76*Zoom),1);
                    if(Abs(end.x-Feet.x)>.01f)p=0;
                    else p=1;
                    break;
                case Act.Climb:
                    float stepped=p-.009f*Sin(p*PI*Min(32,2*Round(duration*2)));
                    Feet=Vector2.Lerp(start,end,stepped);
                    break;
                case Act.Jump:case Act.Vault:
                    Feet=Vector2.Lerp(start,end,p)+Vector2.down*(arcHeight*p*(1-p));
                    break;
                case Act.Drop:Feet=Vector2.Lerp(start,end,p*p);break;
                case Act.Doze:
                    if(Age>=nextSleep){emit("sleep");nextSleep=Age+.93f;}
                    break;
                case Act.Dance:case Act.Sneeze:case Act.Kiss:case Act.Shy:
                    if(Age>=nextAccent)
                    {
                        emit(Action==Act.Dance?"dance":Action==Act.Kiss?"kiss":Action==Act.Sneeze?"sneeze":"love");
                        nextAccent=Action==Act.Dance?Age+1.08f:float.PositiveInfinity;
                    }
                    break;
            }
            if(Floating)Feet=meetingPoint+Vector2.down*(Zoom*4*Sin(Age*3.6f));
            Feet=Constrain(Feet);
            SpeedY=Clamp((Feet.y-before.y)/Max(.001f,dt),-1300,1300);
            if(p<1||Held)return;
            if(visit==Visit.Walking){Rise();return;}
            if(visit==Visit.Rising){Arrive();return;}
            if(Floating)
            {
                bool missed=visit==Visit.Waiting;
                if(missed)Mind.Unanswered();
                Fall();
                if(missed)Line("那我去玩啦～",1.75f);
                return;
            }
            switch(Action)
            {
                case Act.Climb:PullUp();break;
                case Act.WindUp:Leap(false);break;
                case Act.Jump:case Act.Vault:case Act.Drop:
                    if(approaching){ScaleEdge();break;}
                    Land();break;
                case Act.Walk:case Act.Landing:
                    if(commandOnLanding!=0){Command(commandOnLanding);break;}
                    if(approaching){ScaleEdge();break;}
                    Begin(Act.Idle,Rng.Range(.95f,2.2f));break;
                case Act.Idle:Think();break;
                case Act.Doze:if(!Paused&&!Away){Begin(Act.Stretch,2.65f);break;}goto default;
                case Act.Wave:if(intro){Think();break;}goto default;
                case Act.Sit:if(!OnFloor&&!Paused&&!Away){Bounce(true);break;}goto default;
                case Act.Pout:Begin(Act.Sulk,4.2f);break;
                case Act.Sulk:if(Mind.Grumpy)Begin(Act.Idle,1.9f);else Begin(Act.Peek,1.8f);break;
                default:Begin(Act.Idle,Rng.Range(.9f,2f));break;
            }
        }
    }
}
