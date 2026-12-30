using UnityEngine;
using static UnityEngine.Mathf;

namespace Phoebe
{
    internal sealed partial class PetMotor
    {
        internal const int ReactionsCommand=15;
        internal bool ReactionsEnabled {get; private set;}=true;
        readonly PointerTrace trace=new PointerTrace();
        float reactionWait, rideWindow, rideDistance;
        int rideSamples;
        Vector2 reachTarget, jumpOffset;
        bool caughtAtApex;
        static Vector2 Fingertips(int side)=>new Vector2(59*side,-143);

        void ResetStroke()
        {
            trace.Reset();
            rideWindow=rideDistance=0;
            rideSamples=0;
        }

        bool CanWatch => Action==Act.Idle||Action==Act.Sit||Action==Act.Look||Action==Act.Peek||
            Action==Act.Wave||Action==Act.WatchCircle||Action==Act.Read||Action==Act.Butterfly||
            Action==Act.Tea||Action==Act.Cookie||Action==Act.Hug;

        // A drawn gesture is an explicit interaction, even with roaming paused.
        // Do not turn a parked cursor into repeated jumps or an interrupt while working.
        bool WatchPointer(float dt,bool free)
        {
            if(!ReactionsEnabled||!free||!CanWatch||Mind.Grumpy||!PointerInView||
                usingMouse||requested||still>2f||reactionWait>0)
            {
                trace.Reset();
                return false;
            }
            var local=(pointer-Feet)/Zoom;
            var kind=trace.Sample(local,dt);
            if(kind==TraceKind.None)return trace.Drawing;
            if(kind==TraceKind.Circling)
            {
                if(Action!=Act.WatchCircle)Begin(Act.WatchCircle,1);
                else duration=Age+.55f;
                return true;
            }

            ResetStroke();CancelVisit();ClearLine();
            intro=false;
            Mind.Postpone(32);
            reactionWait=3f;
            Facing=local.x<0?-1:1;
            switch(kind)
            {
                case TraceKind.Circle:
                    Begin(Act.SwirlSit,2.6f);
                    emit("dizzy");Line("转、转晕啦…",2.3f);
                    break;
                case TraceKind.Heart:
                    Mind.Reward(true);Begin(Act.HeartHands,2.6f);
                    emit("love");Line("也送你一颗心！",2.35f);
                    break;
                case TraceKind.Wiggle:
                    Mind.Play();
                    // Use the same one-shot pounce and click-through as the menu game.
                    hunting=true;visit=Visit.Teased;aim=pointer;meetingPoint=Feet;
                    Begin(Act.Peek,.45f);Line("看我扑！",.62f);
                    break;
                case TraceKind.Rise:case TraceKind.Hover:
                    reachTarget=pointer;
                    bool tiptoe=kind==TraceKind.Rise;
                    Begin(Act.ReachUp,tiptoe?.72f:.34f);
                    if(tiptoe)Line("再高一点！",.98f);
                    break;
            }
            return true;
        }

        void ReachJump()
        {
            // Follow a slow lift until takeoff, then commit to one arc, returning
            // to the same ledge. The hand closes at the apex, not on release.
            if(Abs(pointer.x-Feet.x)<168*Zoom&&pointer.y<=reachTarget.y+12*Zoom&&PointerInView)
                reachTarget=pointer;
            var landing=reachTarget-Fingertips(Facing)*Zoom;
            float room=Max(0,Feet.y-topLimit-15*Zoom);
            float dx=Clamp(Clamp(landing.x,minX,maxX)-Feet.x,-120*Zoom,120*Zoom);
            float height=Min(room,Clamp(Feet.y-landing.y,26*Zoom,245*Zoom));
            jumpOffset=new Vector2(dx,-height);
            start=end=Feet;
            goal=floor;floor=System.IntPtr.Zero;
            Begin(Act.Snag,.86f);
            nextAccent=duration*.5f;
        }

        void Snag(float progress)
        {
            Feet=start+jumpOffset*(4*progress*(1-progress));
            if(Age<nextAccent)return;
            nextAccent=float.PositiveInfinity;
            Vector2 hand=start+jumpOffset+Fingertips(Facing)*Zoom;
            caughtAtApex=!usingMouse&&PointerInView&&(pointer-hand).sqrMagnitude<=39*39*Zoom*Zoom;
            emit(caughtAtApex?"stars":"surprise");
        }

        // Compare actual supporting-window movement, independent of her footsteps
        // or changes in the visible length of the ledge. A single snap is not a ride.
        void RideWindow(Vector2 delta)
        {
            if(delta.sqrMagnitude<16*Zoom*Zoom)return;
            trace.Reset();
            if(!ReactionsEnabled||reactionWait>0||Visiting||requested||approaching||
                commandOnLanding!=0||Mind.Grumpy||(!CanWatch&&Action!=Act.Walk))return;
            if(rideWindow<=0)
            {
                rideWindow=.88f;
                rideDistance=0;rideSamples=0;
            }
            rideSamples++;
            rideDistance+=Min(90,delta.magnitude/Zoom);
            if(rideSamples<3||rideDistance<130)return;
            ResetStroke();
            intro=false;
            reactionWait=4;
            Mind.Play();Mind.Postpone(24);
            Facing=delta.x<0?-1:1;
            Begin(Act.Ride,2.15f);emit("surprise");Line("呜哇，慢一点！",1.95f);
        }

        bool GripEdge(Vector2 point,float dt)
        {
            if(!ReactionsEnabled)return false;
            bool gripping=Action==Act.EdgeGrip;
            float near=(gripping?30:8)*Zoom;
            int side=point.x<=minX+near?-1:point.x>=maxX-near?1:0;
            if(side==0&&!gripping)return false;
            // Leaving the edge starts a fresh drag. No stale shake or charged drop.
            heroReady=false;hoverTime=shakeWindow=0;reversals=shakeSign=0;
            hoverAnchor=Feet;shakeAnchor=Feet.x;
            if(side==0){ClearLine();Begin(Act.Lift,1);return false;}
            Feet=new Vector2(side<0?minX:maxX,Feet.y);
            if(!gripping||side!=Facing)
            {
                Facing=side;Begin(Act.EdgeGrip,.35f);
                Line("我抓紧啦！",1.7f);
            }
            // Normal motor ticks are suspended while the mouse button is down.
            Age+=Clamp(dt,0,.06f);
            return true;
        }
    }
}
