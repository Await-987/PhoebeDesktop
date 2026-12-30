#if UNITY_EDITOR
using UnityEngine;
using static UnityEngine.Mathf;

namespace Phoebe
{
    internal static class PointerTraceProof
    {
        internal static void Verify()
        {
            var trace=new PointerTrace();
            void check(TraceKind expected,float seconds,System.Func<float,Vector2> path,int fps=45)
            {
                trace.Reset();
                var result=TraceKind.None;
                bool watched=false;
                int frames=RoundToInt(fps*seconds);
                for(int i=0;i<=frames;i++)
                {
                    var kind=trace.Sample(path((float)i/frames),1f/fps);
                    if(kind==TraceKind.Circling)watched=true;
                    else if(kind!=TraceKind.None){result=kind;break;}
                }
                if(result!=expected||expected==TraceKind.Circle&&!watched)
                    throw new System.Exception($"Pointer gesture expected {expected}, got {result}, watched={watched}");
            }
            foreach(int dir in new[]{-1,1})
            foreach(float start in new[]{0,.27f,.5f,.83f})
            foreach(int fps in new[]{20,45,90})
            {
                check(TraceKind.Circle,2.1f,t=>{
                    float a=2*PI*(start+dir*t);
                    return new Vector2(119*Cos(a),-140+109*Sin(a));
                },fps);
                check(TraceKind.Heart,2.4f,t=>{
                    float a=2*PI*(start+dir*t);
                    return new Vector2(113*dir+95*Pow(Sin(a),3),
                        -174+6*(-13*Cos(a)+5*Cos(2*a)+2*Cos(3*a)+Cos(4*a)));
                },fps);
            }
            check(TraceKind.Wiggle,.94f,t=>new Vector2(Cos(4*PI*t)*100,-127+6*Sin(4*PI*t)));
            check(TraceKind.Rise,1.65f,t=>new Vector2(51+8*t,-110-138*t));
            check(TraceKind.Circle,3.85f,t=>new Vector2(20+125*Cos(2*PI*t),-160+125*Sin(2*PI*t)));
            check(TraceKind.Hover,1.4f,t=>new Vector2(12+Sin(17*t),-229));
            check(TraceKind.None,.28f,t=>new Vector2(45,-90-190*t));
            check(TraceKind.None,.65f,t=>new Vector2(230-490*t,-166));
            check(TraceKind.None,2,t=>new Vector2(86,-110));
            check(TraceKind.None,1.6f,t=>new Vector2(86*Cos(PI*t),-145+100*Sin(PI*t)));
            check(TraceKind.None,2,t=>new Vector2(213+76*Cos(2*PI*t),-196+85*Sin(2*PI*t)));
            foreach(float zoom in new[]{.75f,1f,1.25f})CheckReactions(zoom);
            Debug.Log("PET POINTER AND WINDOW REACTIONS PASSED");
        }

        static void CheckReactions(float zoom)
        {
            PetMotor pet=null;
            Vector2 basePoint=default;
            string line=null;
            void start()
            {
                pet=new PetMotor(new DesktopSurfaces(false),zoom,_=>{},(s,_)=>line=s);
                pet.Command(1);
                basePoint=pet.Feet;
            }
            void require(bool pass,string what)
            {
                if(!pass)throw new System.Exception($"Reaction ({zoom}x, {pet.Action}): {what}");
            }
            void advance(int frames)
            {
                for(int i=0;i<frames;i++)pet.Tick(.02f);
            }
            void point(float x,float y,bool pressed=false)
            {
                pet.Observe(basePoint+new Vector2(x,y)*zoom,false,pressed);
                pet.Tick(.02f);
            }
            start();
            for(int i=0;i<=95;i++)
            {
                float a=2*PI*i/95;
                point(122*Cos(a),-137+109*Sin(a));
                if(i==49)require(pet.Action==Act.WatchCircle,"follow a partial circle");
            }
            require(pet.Action==Act.SwirlSit,"sit after circling");
            advance(150);require(pet.Action==Act.Idle,"recover from dizziness");

            start();
            for(int i=0;i<=95;i++)
            {
                float a=2*PI*i/95;
                point(125+104*Pow(Sin(a),3),-181+6*(-13*Cos(a)+5*Cos(2*a)+2*Cos(3*a)+Cos(4*a)));
            }
            require(pet.Action==Act.HeartHands&&pet.Mind.Bond>0,"heart");

            start();
            for(int i=0;i<=42;i++)point(-92*Cos(3*PI*i/42),-127);
            require(pet.Chasing&&pet.Action==Act.Peek,"aim after wiggle");
            advance(24);require(pet.Action==Act.Catch,"pounce on held target");
            advance(150);require(!pet.Chasing&&!pet.Visiting,"stop chasing");

            start();point(16,-242);
            advance(45);require(pet.Action==Act.Idle,"short hover");
            advance(32);require(pet.Action==Act.Snag&&pet.Feet.y<basePoint.y,"jump at pointer");
            advance(42);require(line=="够到啦！"&&pet.Feet==basePoint,"land with catch");
            for(int i=0;i<300;i++){advance(1);require(!pet.Chasing,"do not re-trigger on a parked mouse");}

            start();
            for(int i=0;i<=69;i++)point(-46,-106-2.35f*i);
            require(pet.Action==Act.ReachUp&&pet.Facing==-1,"tiptoe before jumping");
            advance(22);require(pet.Action==Act.Snag,"launch after tiptoe");
            point(220,-188);advance(42);
            require(line=="差一点点！"&&pet.Feet==basePoint,"miss and recover");

            foreach(int dir in new[]{-1,1})
            {
                start();
                var edge=new Vector2(dir<0?0:pet.Bounds.xMax,285);
                for(int i=0;i<42;i++)pet.Drag(edge,.02f);
                require(pet.Held&&pet.Action==Act.EdgeGrip&&pet.Progress==1&&pet.Facing==dir,"grip");
                pet.Drag(new Vector2(540,335),.02f);
                require(pet.Action==Act.Lift,"pull away");
                pet.Drag(edge,.02f);pet.Drop();
                require(pet.Action==Act.Drop&&!pet.Held,"edge release");
            }
            start();
            pet.Drag(new Vector2(390,325));pet.Drop();advance(60);
            require(!pet.OnFloor,"test window");
            pet.SimulateFrameShift(66);
            require(pet.Action==Act.Idle,"single window snap");
            pet.SimulateFrameShift(-62);pet.SimulateFrameShift(54);
            require(pet.Action==Act.Ride&&!pet.OnFloor&&pet.Feet.x==448,"follow moving ledge");
            advance(130);require(!pet.OnFloor&&pet.Action==Act.Idle&&pet.Feet.x==390,"settle on window");

            start();
            for(int i=0;i<80;i++)point(0,-238,true);
            require(pet.Action==Act.Idle,"ignore held mouse");
            pet.Command(PetMotor.ReactionsCommand);point(5,-214);advance(80);
            require(pet.Action==Act.Idle,"disabled");
            pet.Command(PetMotor.ReactionsCommand);pet.Command(PetMotor.StarCommand);
            point(0,-245);advance(85);
            require(pet.Playing&&!pet.Chasing,"rally owns pointer");
        }
    }

    internal sealed partial class PetMotor
    {
        // Change only the simulated geometry, then run the live support check.
        internal void SimulateFrameShift(int dx)
        {
            var window=surfaces.Ledges[0];
            window.FrameLeft+=dx;window.Left+=dx;window.Right+=dx;
            surfaces.Ledges[0]=window;
            Follow();
        }
    }
}
#endif
