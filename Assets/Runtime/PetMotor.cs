using System;
using UnityEngine;
using static UnityEngine.Mathf;
using Rng = UnityEngine.Random;

namespace Phoebe
{
    // Feet use native desktop coordinates (positive Y goes down).
    internal sealed class PetMotor
    {
        internal Act Action { get; private set; }
        internal float Age { get; private set; }
        internal float Progress => Clamp01(Age / duration);
        internal Vector2 Feet {get; private set;}
        internal float SpeedY {get; private set;}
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
        bool approaching, wall, edgeLeft, intro=true;
        float duration=1, nextSleep, surveyTime, arcHeight;
        Vector2 start, end;
        float margin=>84*Zoom;
        float topLimit=>Bounds.yMin+209*Zoom;
        float minX=>Bounds.xMin+margin;
        float maxX=>Max(minX,Bounds.xMax-margin);
        float wallX=>wall?(edgeLeft?minX:maxX):edgeLeft?ladder.Left-64*Zoom:ladder.Right+64*Zoom;
        float grabY=>wall?Bounds.yMax:Min(Bounds.yMax,Max(ladder.Top+113*Zoom,ladder.Bottom+40*Zoom));
        float platformLeft=>OnFloor?minX:support.Left+margin;
        float platformRight=>OnFloor?maxX:support.Right-margin;

        internal PetMotor(DesktopSurfaces surfaces,float zoom,Action<string> emit)
        {
            this.surfaces=surfaces;this.emit=emit;
            Zoom=zoom;Scan();
            Feet=new Vector2(Lerp(minX,maxX,.67f),Bounds.yMax);
            Begin(Act.Wave,1.85f);
        }
        void Begin(Act act,float span)
        {
            Action=act;Age=0;duration=Max(.001f,span);nextSleep=0;
            switch(act)
            {
                case Act.Wave:case Act.Spin:emit("stars");break;
                case Act.Love:emit("love");break;
                case Act.Pout:case Act.Lift:emit("surprise");break;
                case Act.Landing:emit("land");break;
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
            if(Held)return;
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
                var delta=new Vector2(live.Left-support.Left,live.Top-support.Top);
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
            Begin(Act.Walk,Max(.16f,Abs(end.x-Feet.x)/(Zoom*(approaching?232:140))));
        }
        internal void Resize(float zoom)
        {
            Zoom=zoom;Scan();Feet=Constrain(Feet);
            Fall();
        }
        internal void Drag(Vector2 point)
        {
            if(!Held){intro=false;approaching=false;floor=IntPtr.Zero;Begin(Act.Lift,1);}
            Feet=Constrain(point);
        }
        internal void Drop(){if(Held){Scan();Fall();}}
        internal void Pat(bool sulk)
        {
            intro=false;approaching=false;
            if(!Grounded){emit("love");return;}
            Begin(sulk?Act.Pout:Act.Love,sulk?1.26f:1.55f);
        }
        bool Grounded=>Action!=Act.Climb&&Action!=Act.Jump&&Action!=Act.Drop&&Action!=Act.Vault&&!Held;
        void Fall(bool toGround=false)
        {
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
            intro=false;
            if(cmd==1){Paused=!Paused; if(Paused&&Grounded){approaching=false;Begin(Act.Idle,1);}return;}
            if(cmd==3){Approach(true);return;}
            if(cmd==6){Fall(true);return;}
            if(!Grounded){Fall();return;}
            approaching=false;
            switch(cmd)
            {
                case 2:Bounce(!OnFloor&&Feet.y-topLimit<50);break;
                case 4:Begin(Act.Doze,16);break;
                case 5:Begin(Act.Wave,2);break;
            }
        }
        int step, ledgeStep;
        void Think()
        {
            if(Paused){Begin(Act.Idle,2);return;}
            if(intro){intro=false;Walk(Feet.x-155*Zoom);return;}
            if(!OnFloor)
            {
                if(ledgeStep++==0&&platformRight-platformLeft>45)
                {Walk(Feet.x<(.5f*(platformLeft+platformRight))?platformRight:platformLeft);return;}
                Begin(Act.Sit,3.8f);return;
            }
            ledgeStep=0;
            switch(step++%8)
            {
                case 0:Approach(false);break;
                case 1:Begin(Act.Spin,1.32f);break;
                case 2:case 6:
                    float direction=Feet.x<Bounds.center.x?1:-1;
                    Walk(Feet.x+direction*Zoom*Rng.Range(175,380));break;
                case 3:Bounce(false);break;
                case 4:Begin(Act.Look,3.6f);break;
                case 5:Approach(false);break;
                default:Begin(Rng.value<.45f?Act.Doze:Act.Wave,Rng.Range(2.7f,5.2f));break;
            }
        }
        internal void Tick(float dt)
        {
            surveyTime-=dt;
            if(surveyTime<=0){Scan();Follow();}
            var before=Feet;Age+=dt;
            float p=Progress;
            switch(Action)
            {
                case Act.Walk:
                    Feet=Vector2.Lerp(start,end,p);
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
            }
            Feet=Constrain(Feet);
            SpeedY=Clamp((Feet.y-before.y)/Max(.001f,dt),-1300,1300);
            if(p<1||Held)return;
            switch(Action)
            {
                case Act.Climb:PullUp();break;
                case Act.WindUp:Leap(false);break;
                case Act.Jump:case Act.Vault:case Act.Drop:
                    if(approaching){ScaleEdge();break;}
                    Land();break;
                case Act.Walk:case Act.Landing:
                    if(approaching){ScaleEdge();break;}
                    Begin(Act.Idle,Rng.Range(.95f,2.2f));break;
                case Act.Idle:Think();break;
                case Act.Wave:if(intro){Think();break;}goto default;
                case Act.Sit:if(!OnFloor&&!Paused){Bounce(true);break;}goto default;
                case Act.Pout:Begin(Act.Love,1.15f);break;
                default:Begin(Act.Idle,Rng.Range(.9f,2f));break;
            }
        }
    }
}
