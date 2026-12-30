using UnityEngine;
using static UnityEngine.Mathf;

namespace Phoebe
{
    // The rally owns the motor until the result or an explicit interruption.
    // All positions are in physical desktop pixels, positive Y down.
    internal sealed partial class PetMotor
    {
        internal const int StarCommand=14;
        internal const float TossDuration=.70f;
        const float Contact=.4f, Release=.72f;
        enum Rally { Off, Drop, Ready, Toss, Flight, Return, ToHat, Miss, Win }
        Rally rally;
        internal bool Playing => rally!=Rally.Off;
        internal bool Celebrating => rally==Rally.Win;
        internal bool StarVisible => Playing&&rally!=Rally.Drop&&rally!=Rally.Miss&&!Celebrating
            &&(rally!=Rally.Ready||Progress>=.34f);
        internal bool FlyingStar => rally==Rally.Flight||rally==Rally.Return||rally==Rally.ToHat;
        internal Vector2 Star { get; private set; }
        internal Vector2 Paddle { get; private set; } // centre of the upper face
        internal int Streak { get; private set; }
        internal int Misses { get; private set; }
        internal int StarSize => RoundToInt(52*gameScale);
        internal int PadHeight => RoundToInt(36*gameScale);
        internal int PadWidth => 5*PadHeight;
        internal float StarRadius => StarSize*.31f;
        internal float SparkAge { get; private set; }
        internal Vector2 SparkPoint { get; private set; }

        float gameScale, rallyTime, gravity, trip, hop, catchX, lastHit;
        Vector2 velocity, launch, destination;
        bool bounced;
        int catchSide;
        RectInt court;

        Vector2 PaddleAt(Vector2 mouse)
        {
            float half=PadWidth*.5f;
            return new Vector2(Clamp(mouse.x,Bounds.xMin+half,Bounds.xMax-half),
                Clamp(mouse.y+PadHeight*.58f,Bounds.yMin+StarRadius*2+4,Bounds.yMax-PadHeight*.75f));
        }
        Vector2 Hand => Feet+PhoebeRig.VolleyPoint(Progress,Facing)*Zoom;

        void StartGame()
        {
            CancelVisit();ClearLine();Scan();
            court=Bounds;
            gameScale=Clamp(Max(Zoom,Bounds.height/1120f),.8f,1.8f);
            if(Bounds.width<PadWidth+margin||Bounds.height<topLimit-Bounds.yMin+80)
            {Line("这里太小啦");return;}
            intro=approaching=false;
            commandOnLanding=0;
            floor=goal=System.IntPtr.Zero;
            Mind.Play();Mind.Postpone(45);
            Misses=Streak=0;SparkAge=1;
            Paddle=PaddleAt(pointer);
            start=Constrain(Feet);
            Feet=start;
            rally=Rally.Drop;
            Begin(Act.Drop,Max(.01f,Sqrt((Bounds.yMax-start.y)/(1500*Zoom))));
        }

        void EndGame()
        {
            rally=Rally.Off;
            ClearLine();Mind.Postpone(35);
            if(Feet.y<Bounds.yMax)Fall(true);
            else Begin(Act.Idle,1.4f);
        }

        void Ready()
        {
            Streak=0;hop=0;
            Facing=Feet.x<Bounds.center.x?1:-1;
            rally=Rally.Ready;rallyTime=0;
            Begin(Act.Volley,TossDuration);
            Star=Hand;
            Line(Misses==0?"移动鼠标接住星星！":Misses==1?"再来一次！":"最后一次机会哦",Misses==0?1.9f:1.25f);
        }

        void TickGame(float dt)
        {
            if(surveyTime<=0)
            {
                Scan();
                if(!court.Equals(Bounds)){Feet=Constrain(Feet);EndGame();return;}
            }
            var before=Feet;
            var old=Paddle;
            Paddle=PaddleAt(pointer);
            Mind.Tick(dt,Action,Paused);
            rallyTime+=dt;SparkAge+=dt;Age+=dt;
            switch(rally)
            {
                case Rally.Drop:
                    Feet=new Vector2(start.x,Lerp(start.y,Bounds.yMax,Progress*Progress));
                    if(Progress>=1)Ready();
                    break;
                case Rally.Ready:
                    Age=Min(Age,Contact*TossDuration);
                    Star=Hand;
                    if(rallyTime>=(Misses==0?1.6f:1.05f))rally=Rally.Toss;
                    break;
                case Rally.Toss:
                    SettleHop();
                    Star=Hand;
                    if(Streak==10)
                    {
                        if(Progress>=1)
                        {
                            rally=Rally.Win;
                            Begin(Act.Dance,2.7f);
                            Mind.Reward(true);emit("stars");Line("十连击！我们赢啦！",2.6f);
                        }
                    }
                    else if(Progress>=Release)Serve();
                    break;
                case Rally.Flight:
                    if(Action==Act.Volley)
                    {
                        SettleHop();
                        if(Progress>=1)Begin(Act.Idle,3);
                    }
                    Fly(old,dt);
                    break;
                case Rally.Return:case Rally.ToHat:
                    Catch();
                    break;
                case Rally.Miss:
                    if(Action==Act.GuardHat&&Age>=.62f)Begin(Act.Tears,1.68f);
                    if(Action==Act.Tears&&Progress>=1)
                    {
                        if(Misses==3)EndGame();
                        else Ready();
                    }
                    break;
                case Rally.Win:
                    if(Progress>=1)EndGame();
                    break;
            }
            SpeedY=Clamp((Feet.y-before.y)/Max(.001f,dt),-1300,1300);
        }

        void SettleHop()
        {
            float t=Clamp01((Progress-Contact)/(1-Contact));
            Feet=new Vector2(Feet.x,Bounds.yMax-hop*(1-t*t));
        }

        void Serve()
        {
            rally=Rally.Flight;
            bounced=false;
            // Aim the opening throw at the current side of the board. Later
            // throws vary around the previous hit, independent of mouse motion.
            float h=Bounds.height,w=Bounds.width;
            float target=Paddle.x;
            if(Streak>0)
            {
                float direction=lastHit<Bounds.center.x?1:-1;
                float spacing=Min(w*.33f,Max(PadWidth*1.18f,w*Random.Range(.14f,.26f)));
                target=lastHit+direction*spacing;
                if(Streak%3==2)
                {
                    float wall=Star.x<Bounds.center.x?Bounds.xMin+StarRadius:Bounds.xMax-StarRadius;
                    target=wall+Sign(wall-Star.x)*w*.16f;
                }
            }
            float apex=Bounds.yMin+h*Random.Range(.095f,.23f);
            if(Streak==4||Streak==8)apex=Bounds.yMin-h*.045f;
            float rise=Max(1,Star.y-apex);
            float fall=Max(1,Bounds.yMin+h*.75f-apex);
            float span=1.62f-Streak*.047f;
            float k=(Sqrt(rise)+Sqrt(fall))/span;
            gravity=2*k*k;
            velocity=new Vector2((target-Star.x)/span,-2*k*Sqrt(rise));
        }

        void Spark()
        {
            SparkAge=0;
            SparkPoint=Star;
        }

        void Fly(Vector2 fromPad,float dt)
        {
            // Sweep the sphere's bottom against the moving paddle and one-way
            // ledges. Substeps bound error at the apex and wall reflections.
            int steps=Max(1,CeilToInt(dt*120));
            float step=dt/steps,r=StarRadius;
            for(int i=1;i<=steps;i++)
            {
                Vector2 toPad=Vector2.Lerp(fromPad,Paddle,1f/(steps-i+1));
                var a=Star;
                var b=a+velocity*step+Vector2.up*(.5f*gravity*step*step);
                velocity.y+=gravity*step;
                float left=Bounds.xMin+r,right=Bounds.xMax-r,top=Bounds.yMin+r;
                if(b.x<left||b.x>right)
                {
                    b.x=2*(b.x<left?left:right)-b.x;velocity.x=-velocity.x;
                    Spark();
                }
                if(b.y<top){b.y=2*top-b.y;velocity.y=Abs(velocity.y);Spark();}
                Star=b;
                if(b.y>a.y)
                {
                    float hit=2;
                    float gap=fromPad.y-a.y-r,over=b.y+r-toPad.y;
                    if(gap>=0&&over>=0&&gap+over>0)
                    {
                        float t=gap/(gap+over);
                        float offset=Lerp(a.x,b.x,t)-Lerp(fromPad.x,toPad.x,t);
                        if(Abs(offset)<=PadWidth*.5f-PadHeight*.25f+r*.8f)hit=t;
                    }
                    float ledgeHit=2;
                    if(!bounced)
                    {
                        foreach(var ledge in surfaces.Ledges)
                        {
                            float t=(ledge.Top-a.y-r)/(b.y-a.y);
                            if(t<0||t>1||t>=ledgeHit)continue;
                            float x=Lerp(a.x,b.x,t);
                            if(x>=ledge.Left&&x<=ledge.Right)ledgeHit=t;
                        }
                    }
                    if(hit<=1&&hit<=ledgeHit)
                    {
                        Star=Vector2.Lerp(a,b,hit);
                        ReturnStar(false,(Star.x-Lerp(fromPad.x,toPad.x,hit))/PadWidth);
                        return;
                    }
                    if(ledgeHit<=1)
                    {
                        Star=Vector2.Lerp(a,b,ledgeHit);
                        velocity.y=-velocity.y*.58f;
                        bounced=true;Spark();
                    }
                    else if(b.y+r>=Bounds.yMax)
                    {
                        Star=new Vector2(b.x,Bounds.yMax-r);
                        ReturnStar(true,0);
                        return;
                    }
                }
                fromPad=toPad;
            }
        }

        void ReturnStar(bool miss,float offset)
        {
            Spark();rallyTime=0;
            rally=miss?Rally.ToHat:Rally.Return;
            launch=Star;
            start=Feet;
            if(miss)
            {
                Misses++;
                destination=Feet-Vector2.up*(194*Zoom+StarRadius);
                Begin(Act.Idle,2);
            }
            else
            {
                Streak++;lastHit=Star.x;
                // Off-centre hits push the return farther to that side.
                int side=Star.x<Feet.x?-1:1;
                float run=Clamp((Star.x-Feet.x)*.32f+offset*250*gameScale,-245*Zoom,245*Zoom);
                if(Abs(run)<75*Zoom)run=side*75*Zoom;
                catchX=Clamp(Feet.x+run,minX,maxX);
                catchSide=Star.x<catchX?-1:1;
                hop=Min(Bounds.yMax-topLimit,Zoom*(52+Streak%3*17));
                destination=new Vector2(catchX,Bounds.yMax-hop)+PhoebeRig.VolleyPoint(Contact,catchSide)*Zoom;
                Facing=catchX<Feet.x?-1:1;
                StepCycle=.25f;
                Begin(Act.Walk,2);
                if(Streak==1||Streak==5||Streak==9)Line(Streak==1?"接得好！":Streak==5?"五连击！":"还差一颗！",1.1f);
            }
            // A controlled return arc guarantees that the helper can reach the
            // catch even when a window is moved in front of her mid-jump.
            trip=(miss?.73f:.98f)+.34f*Abs(destination.x-launch.x)/Bounds.width;
            float apex=Max(Bounds.yMin+StarRadius,Min(launch.y,destination.y)-Bounds.height*.24f);
            float k=Sqrt(Max(0,launch.y-apex))+Sqrt(Max(0,destination.y-apex));
            arcHeight=k*k;
        }

        void Catch()
        {
            float t=Clamp01(rallyTime/trip);
            Star=Vector2.Lerp(launch,destination,t)+Vector2.down*(arcHeight*t*(1-t));
            if(rally==Rally.ToHat)
            {
                if(t<1)return;
                rally=Rally.Miss;
                Begin(Act.GuardHat,1.9f);emit("dizzy");Spark();
                Line(Misses==3?"呜，帽子歪啦…":"哎呀，我的帽子！",2);
                return;
            }
            float runTime=trip-Contact*TossDuration;
            float x=Lerp(start.x,catchX,Min(rallyTime/runTime,1));
            StepCycle=Repeat(StepCycle+Abs(x-Feet.x)/(76*Zoom),1);
            Feet=new Vector2(x,Bounds.yMax);
            if(rallyTime<runTime)return;
            if(Action!=Act.Volley){Facing=catchSide;Begin(Act.Volley,TossDuration);}
            Age=Min(Contact*TossDuration,rallyTime-runTime);
            float up=Progress/Contact;
            Feet=new Vector2(catchX,Bounds.yMax-hop*up*(2-up));
            if(t<1)return;
            Star=Hand;Spark();
            rally=Rally.Toss;
        }
    }
}
