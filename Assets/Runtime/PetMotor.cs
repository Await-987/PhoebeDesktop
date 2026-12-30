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
        internal bool Held => Action==Act.Lift||Action==Act.EdgeGrip;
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
        const float HeroHeight=260, HeroHold=.72f;
        Vector2 hoverAnchor;
        float hoverTime;
        bool heroReady;
        Vector2 start, end;
        internal const float EdgeMargin=84;
        float margin=>EdgeMargin*Zoom;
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
            stumble=napAfter=workPose=false;
            SnackPose=-1;
            Action=act;Age=0;duration=Max(.001f,span);nextSleep=0;nextAccent=0;
            switch(act)
            {
                case Act.Wave:case Act.Spin:case Act.Invite:emit("stars");break;
                case Act.Love:case Act.Nuzzle:emit("love");break;
                case Act.Pout:case Act.Lift:emit("surprise");break;
                case Act.Landing:emit("land");break;
                case Act.HeroLand:emit("impact");break;
                case Act.Dizzy:emit("dizzy");break;
                case Act.Kiss:nextAccent=.95f;break;
                case Act.Sneeze:nextAccent=1.03f;break;
                case Act.Shy:emit("shy");break;
                case Act.Rub:emit("love");break;
                case Act.HighFive:nextAccent=.46f;break;
                case Act.Tumble:nextAccent=.69f;break;
                case Act.Pounce:case Act.Catch:nextAccent=.46f;break;
                case Act.Hide:emit("shy");break;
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
            surveyTime=!OnFloor&&ReactionsEnabled&&usingMouse?.06f:.18f;
            surfaces.Refresh(CeilToInt(margin*2+1),CeilToInt(213*Zoom));
        }
        Vector2 Constrain(Vector2 p)=>new Vector2(Clamp(p.x,minX,maxX),Clamp(p.y,topLimit,Bounds.yMax));

        void Follow()
        {
            if(Held||Floating||Action==Act.Snag)return;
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
            if(Action==Act.Climb||Action==Act.Jump||Action==Act.Vault||Dropping)return;
            if(!OnFloor)
            {
                if(!Find(floor,out var live)){Fall();return;}
                var delta=new Vector2(live.FrameLeft-support.FrameLeft,live.Top-support.Top);
                support=live;Feet+=delta;start+=delta;end+=delta;
                if(Feet.x<platformLeft-2||Feet.x>platformRight+2){Fall();return;}
                if(Action==Act.Walk)end.x=Clamp(end.x,platformLeft,platformRight);
                RideWindow(delta);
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
            ResetStroke();
            if(Playing)EndGame();
            Zoom=zoom;Scan();Feet=Constrain(Feet);
            Fall();
        }
        internal void Drag(Vector2 point,float dt=0)
        {
            if(!Held)
            {
                ResetStroke();
                if(Playing)EndGame();
                commandOnLanding=0;
                CancelVisit();ClearLine();Mind.Postpone(35);
                intro=false;approaching=false;floor=IntPtr.Zero;Begin(Act.Lift,1);
                shakeAnchor=point.x;shakeWindow=0;shakeSign=reversals=0;
                hoverAnchor=Constrain(point);hoverTime=0;heroReady=false;
            }
            Feet=Constrain(point);
            if(GripEdge(point,dt))return;
            if((shakeWindow-=dt)<=0)shakeSign=reversals=0;
            if(Abs(Feet.x-shakeAnchor)>72*Zoom)
            {
                int direction=Feet.x>shakeAnchor?1:-1;
                if(shakeSign!=0&&direction!=shakeSign)reversals++;
                shakeSign=direction;shakeWindow=.48f;shakeAnchor=Feet.x;
            }
            // Tick is suspended during a drag. Arm only after holding still,
            // and measure the free space above the first real landing surface.
            if((Feet-hoverAnchor).sqrMagnitude>144*Zoom*Zoom)
            {
                hoverAnchor=Feet;hoverTime=0;heroReady=false;
            }
            else if(hoverTime<HeroHold&&reversals<2)
            {
                hoverTime+=Clamp(dt,0,.06f);
                if(hoverTime+.00001f>=HeroHold)
                {
                    hoverTime=HeroHold;
                    Scan();
                    heroReady=DropTarget(false,out _)-Feet.y>=HeroHeight*Zoom;
                    if(heroReady)emit("ready");
                }
            }
        }
        internal void Drop()
        {
            if(!Held)return;
            if(Action==Act.EdgeGrip)ClearLine();
            if(reversals>=2)commandOnLanding=22;
            Scan();Fall(hero:heroReady&&reversals<2);
            heroReady=false;
        }
        bool Dropping=>Action==Act.Drop||Action==Act.HeroDive;
        bool Grounded=>Action!=Act.Climb&&Action!=Act.Jump&&Action!=Act.Snag&&!Dropping&&Action!=Act.Vault
                       &&Action!=Act.WindUp&&!Held&&!Floating;
        float DropTarget(bool toGround,out IntPtr target)
        {
            float y=Bounds.yMax;
            target=IntPtr.Zero;
            if(!toGround)
                foreach(var ledge in surfaces.Ledges)
                    if(Feet.x>=ledge.Left+margin&&Feet.x<=ledge.Right-margin&&Feet.y<=ledge.Top+14*Zoom&&ledge.Top<y)
                    {target=ledge.Id;y=ledge.Top;}
            return y;
        }
        void Fall(bool toGround=false,bool hero=false)
        {
            ResetStroke();
            if(commandOnLanding==42&&approaching)commandOnLanding=0;
            if(Visiting)CancelVisit();
            approaching=false;floor=goal=IntPtr.Zero;
            start=Feet=Constrain(Feet);
            end=new Vector2(Feet.x,DropTarget(toGround,out goal));
            bool dive=hero&&end.y-start.y>=HeroHeight*Zoom&&commandOnLanding==0;
            Begin(dive?Act.HeroDive:Act.Drop,Max(.06f,Sqrt(Max(0,end.y-start.y)/(1290*Zoom))));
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
            if(Action==Act.HeroDive&&Feet.y-start.y>=HeroHeight*Zoom&&commandOnLanding==0&&!requested)
                Begin(Act.HeroLand,1.82f);
            else Begin(Act.Landing,.28f);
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
        const int CookiePose=48,CakePose=49,MilkPose=50;
        internal void Command(int cmd)
        {
            ResetStroke();
            if(cmd==ReactionsCommand)
            {
                ReactionsEnabled=!ReactionsEnabled;
                if(Action==Act.WatchCircle||Action==Act.ReachUp){ClearLine();Begin(Act.Idle,1);}
                return;
            }
            if(cmd==StarCommand)
            {
                if(Playing)EndGame();
                else if(!Held)StartGame();
                return;
            }
            if(Playing)EndGame();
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
            if(cmd==11||cmd==35){Call(cmd==35);return;}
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
                if(cmd==2||cmd==4||cmd==5||cmd>=20&&cmd<=MilkPose)commandOnLanding=cmd;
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
                case 30:Begin(Act.GuardHat,1.9f);break;
                case 31:Begin(Act.Rub,2.1f);break;
                case 32:Begin(Act.Cheek,1.6f);break;
                case 33:Begin(Act.HighFive,1.6f);break;
                case 34:RunUp();break;
                case 36:Begin(Act.Yawn,2.35f);break;
                case 37:Begin(Act.Tea,4.5f);break;
                case 38:Life.Meal(false);goto case CookiePose;
                case CookiePose:Begin(Act.Cookie,4f);break;
                case CakePose:Begin(Act.Cookie,4f);SnackPose=0;break;
                case MilkPose:Begin(Act.Tea,4.5f);SnackPose=1;break;
                case 39:Begin(Act.Butterfly,5f);break;
                case 40:Begin(Act.Hug,4f);break;
                case 41:OfferFlower();break;
                case 42:
                    Scan();
                    if(OnFloor&&surfaces.Ledges.Exists(s=>s.LeftFree||s.RightFree))
                    {commandOnLanding=42;Approach(true);}
                    else Begin(Act.Hide,4.2f);
                    break;
                case 43:Begin(Act.Blanket,9);break;
                case 44:Begin(Act.Doubt,2.3f);break;
                case 45:Begin(Act.Tears,2.6f);break;
                case 46:Begin(Act.Proud,2.1f);break;
                case 47:Begin(Act.Giggle,2.1f);break;
                case 28:case 29:
                    int direction=cmd==28?-1:1;
                    float room=direction<0?Feet.x-platformLeft:platformRight-Feet.x;
                    if(room<60*Zoom&&!OnFloor){commandOnLanding=cmd;Fall(true);break;}
                    Walk(Feet.x+direction*310*Zoom);
                    if(room<1){Facing=direction;Begin(Act.Idle,.6f);}
                    break;
            }
        }
        void RunUp()
        {
            var dir=Feet.x<(platformLeft+platformRight)*.5f?1:-1;
            Walk(Feet.x+dir*202*Zoom);
            walkSpeed=291*Zoom;
            stumble=true;
        }
        void OfferFlower()
        {
            Begin(Act.Gift,5);
            Line("这朵花，送你！",4.1f);
        }
        bool stumble,napAfter;
        int ledgeStep;
        void Think()
        {
            if(Life.Working&&!requested){ResumeWork();return;}
            if(Paused||JournalOpen||requested){Begin(Act.Idle,2);return;}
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
                case Pastime.Nap:Begin(Act.Yawn,2.35f);napAfter=true;break;
                case Pastime.Tea:Begin(Act.Tea,4.5f);break;
                case Pastime.Cookie:Begin(Act.Cookie,4);break;
                case Pastime.Butterfly:Begin(Act.Butterfly,5);break;
                case Pastime.Hug:Begin(Act.Hug,4);break;
                case Pastime.Gift:OfferFlower();break;
                case Pastime.GuardHat:Begin(Act.GuardHat,1.9f);break;
                case Pastime.Tumble:RunUp();break;
                case Pastime.Hide:Begin(Act.Hide,4.2f);break;
                case Pastime.Proud:Begin(Act.Proud,2.1f);break;
                case Pastime.Doubt:Begin(Act.Doubt,2.3f);break;
                case Pastime.Giggle:Begin(Act.Giggle,2.1f);break;
                default:Begin(Act.Wave,2.2f);break;
            }
        }
        internal void Tick(float dt,float lifeDt=-1)
        {
            // Only movement needs a capped timestep. Slow frames still count as work.
            TickLife(lifeDt<0?dt:lifeDt);
            surveyTime-=dt;
            if(Playing){TickGame(dt);return;}
            rideWindow-=dt;
            reactionWait-=dt;
            if(surveyTime<=0){Scan();Follow();}
            SocialTick(dt);
            if(Life.Working&&!requested&&!Visiting&&!approaching&&commandOnLanding==0&&Action==Act.Idle)ResumeWork();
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
                case Act.Snag:Snag(p);break;
                case Act.Drop:case Act.HeroDive:Feet=Vector2.Lerp(start,end,p*p);break;
                case Act.Hide:
                    if(overBody&&p>.2f&&p<.43f)Age=duration*.43f;
                    else if(overBody&&p>.69f&&p<.82f){Begin(Act.Shy,2.75f);return;}
                    break;
                case Act.Blanket:case Act.Doze:
                    if(Age>=nextSleep){emit("sleep");nextSleep=Age+.93f;}
                    break;
                case Act.HighFive:case Act.Tumble:case Act.Pounce:case Act.Catch:
                    if(Chasing)
                        meetingPoint=Vector2.Lerp(start,end,SmoothStep(0,1,(Age-.11f)/.32f));
                    if(Age>=nextAccent)
                    {
                        emit(Action==Act.HighFive?"stars":Action==Act.Catch?"love":"land");
                        if(Chasing)Line(Action==Act.Catch?"抓住啦！":"咦，跑掉了…",1.1f);
                        nextAccent=float.PositiveInfinity;
                    }
                    break;
                case Act.Dance:case Act.Sneeze:case Act.Kiss:
                    if(Age>=nextAccent)
                    {
                        emit(Action==Act.Dance?"dance":Action==Act.Kiss?"kiss":"sneeze");
                        nextAccent=Action==Act.Dance?Age+1.08f:float.PositiveInfinity;
                    }
                    break;
            }
            if(Floating)Feet=meetingPoint+Vector2.down*(Zoom*4*Sin(Age*3.6f));
            Feet=Constrain(Feet);
            SpeedY=Clamp((Feet.y-before.y)/Max(.001f,dt),-1300,1300);
            if(p<1||Held)return;
            if(workPose&&Life.Working){ResumeWork();return;}
            if(trace.Drawing&&CanWatch){Begin(Act.Idle,.48f);return;}
            if(visit==Visit.Walking){Rise();return;}
            if(visit==Visit.Rising){Arrive();return;}
            if(Aiming){Pounce();return;}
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
                case Act.ReachUp:ReachJump();break;
                case Act.Snag:
                    Land();
                    Line(caughtAtApex?"够到啦！":"差一点点！",1.4f);
                    break;
                case Act.Jump:case Act.Vault:case Act.Drop:case Act.HeroDive:
                    if(approaching){ScaleEdge();break;}
                    Land();break;
                case Act.Walk:case Act.Landing:case Act.HeroLand:
                    if(approaching){ScaleEdge();break;}
                    if(commandOnLanding!=0){Command(commandOnLanding);break;}
                    if(stumble){Begin(Act.Tumble,3.2f);break;}
                    Begin(Act.Idle,Rng.Range(.95f,2.2f));break;
                case Act.Idle:Think();break;
                case Act.Yawn:
                    if(napAfter){Begin(Rng.value<.5f?Act.Blanket:Act.Doze,Rng.Range(12f,18f));break;}
                    goto default;
                case Act.Doze:case Act.Blanket:if(!Paused&&!Away){Begin(Act.Stretch,2.65f);break;}goto default;
                case Act.Tumble:Begin(Act.GuardHat,1.9f);break;
                case Act.Wave:if(intro){Think();break;}goto default;
                case Act.Sit:if(!OnFloor&&!Paused&&!Away){Bounce(true);break;}goto default;
                case Act.Pout:Begin(Act.Sulk,4.2f);break;
                case Act.Sulk:if(Mind.Grumpy)Begin(Act.Idle,1.9f);else Begin(Act.Peek,1.8f);break;
                default:Begin(Act.Idle,Rng.Range(.9f,2f));break;
            }
        }
    }
}
