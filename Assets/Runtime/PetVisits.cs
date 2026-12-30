using System;
using UnityEngine;
using static UnityEngine.Mathf;
using Rng = UnityEngine.Random;

namespace Phoebe
{
    internal sealed partial class PetMotor
    {
        enum Visit { None, Walking, Rising, Waiting, Responding, Aiming, Teased }
        bool hunting;
        Vector2 aim;
        internal bool Chasing => hunting && Visiting||Action==Act.Snag||Action==Act.ReachUp;
        internal bool Quiet => Away || !Mind.AllowsVisits;
        internal bool CanRub => !Playing && Grounded && !Visiting && !Mind.Grumpy && Action!=Act.Doze && Action!=Act.Blanket;
        internal void ContinueRub(float dt)
        {
            if(Action==Act.Rub){Age+=dt;if(Age>1.23f)Age-=.91f;}
        }
        Visit visit;
        Invitation invitation;
        Vector2 meetingPoint, pointer, lastPosition;
        bool observed, overBody, usingMouse, requested, returned;
        float still, settle, callDelay, hover, peekLock, afterReturn, speechLock;
        readonly Action<string,float> say;
        internal PetMind Mind { get; }
        internal bool Visiting => visit!=Visit.None;
        bool Aiming => visit==Visit.Aiming||visit==Visit.Teased;
        bool Floating => visit==Visit.Waiting||visit==Visit.Responding||Aiming;
        internal bool Away => observed&&still>=80;
        bool PointerInView => observed&&Bounds.Contains(Vector2Int.FloorToInt(pointer));
        internal Mood Expression => Action==Act.Doze?Mood.Sleepy:Mind.Feeling;

        // Only a short, nearby stroke is used for gestures. No click history,
        // keyboard, window text or screenshots are consumed by the behaviour model.
        internal void Observe(Vector2 point,bool onCharacter,bool mouseBusy)
        {
            if(!observed||(point-lastPosition).sqrMagnitude>36*Zoom*Zoom)
            {
                if(Away&&afterReturn<=0&&!Paused&&Mind.AllowsVisits)
                {
                    returned=true;
                    afterReturn=130;
                    Mind.RestoredFocus();
                }
                lastPosition=point;
                still=0;
            }
            pointer=point;
            observed=true;
            overBody=onCharacter;
            usingMouse=mouseBusy;
            if(mouseBusy){settle=.85f;trace.Reset();}
        }
        void Line(string text,float seconds=2.65f)
        {
            say?.Invoke(text,seconds);
            speechLock=seconds;
        }
        void ClearLine()
        {
            say?.Invoke(null,0);
            speechLock=0;
        }
        void CancelVisit()
        {
            if(Visiting||requested)ClearLine();
            visit=Visit.None;
            hunting=false;
            requested=false;
            returned=false;
            hover=0;
        }
        void Call(bool hunt=false)
        {
            if(Visiting)
            {
                if(!hunt)return;
                CancelVisit();Fall();
            }
            if(approaching&&!Grounded||Action==Act.Climb||Action==Act.Vault)Fall();
            if(Grounded){approaching=false;Begin(Act.Idle,1.25f);}
            requested=true;
            hunting=hunt;
            // Give the user time to place the cursor after dismissing the menu.
            callDelay=1.15f;
            intro=false;
            Line(hunt?"让我抓一次嘛！":"我来啦！",1.1f);
        }
        void VisitUser()
        {
            intro=false;
            approaching=false;
            requested=false;
            returned=false;
            if(hunting){Mind.Play();Mind.Postpone(85);}
            else invitation=Mind.Ask();
            // Commit to a point beside the pointer, never chase it frame to frame.
            // Keep a free lane for the cursor and enough space above for the bubble.
            float gap=151*Zoom;
            float x=pointer.x+(Feet.x>pointer.x?gap:-gap);
            if(x<minX||x>maxX)x=pointer.x+(pointer.x<Bounds.center.x?gap:-gap);
            meetingPoint=Constrain(new Vector2(x,Max(Bounds.yMin+276*Zoom,pointer.y+137*Zoom)));
            visit=Visit.Walking;
            float run=Clamp(meetingPoint.x-Feet.x,-430*Zoom,430*Zoom);
            if(OnFloor&&Abs(run)>52*Zoom)Walk(Feet.x+run);
            else Rise();
        }
        void Rise()
        {
            visit=Visit.Rising;
            start=Feet;
            end=meetingPoint;
            floor=goal=IntPtr.Zero;
            Facing=end.x>Feet.x?1:-1;
            float distance=Vector2.Distance(end,start)/Zoom;
            arcHeight=4*Clamp(Min(end.y,start.y)-topLimit,0,66*Zoom);
            Begin(Act.Jump,Clamp(distance/1110f,.46f,1.52f));
        }
        void Arrive()
        {
            visit=Visit.Waiting;
            Feet=meetingPoint;
            Facing=pointer.x<Feet.x?-1:1;
            hover=0;
            if(hunting)
            {
                visit=Visit.Aiming;
                aim=pointer;
                Begin(Act.Peek,1.05f);
                Line("准备，扑！",.98f);
                return;
            }
            Begin(Act.Invite,8.5f);
            string line=invitation==Invitation.Twirl?"点我，转个圈？":
                Mind.Bond>=15?"今天也想蹭蹭你～":Rng.value<.5f?"能摸摸我的头吗？":"想要摸摸头～";
            Line(line,7.7f);
        }
        void Pounce()
        {
            // One leap at the point seen on arrival. Never move or lock the system cursor.
            bool caught=!usingMouse&&(pointer-aim).sqrMagnitude<42*42*Zoom*Zoom;
            visit=Visit.Responding;
            start=Feet;
            end=Constrain(aim+Vector2.up*(67*Zoom));
            caught&=(end-aim-Vector2.up*(67*Zoom)).sqrMagnitude<50*50*Zoom*Zoom;
            Facing=end.x<Feet.x?-1:1;
            Begin(caught?Act.Catch:Act.Pounce,caught?1.85f:1.65f);
        }
        void Respond(bool gentle,TouchZone zone,int direction)
        {
            bool wasGrumpy=Mind.Grumpy,wake=Action==Act.Doze||Action==Act.Blanket;
            var before=Action;
            bool invited=visit==Visit.Waiting;
            var reaction=Mind.Touch(gentle,wake,invited);
            if(Floating)visit=Visit.Responding;
            else CancelVisit();
            if(reaction==Act.Pout)
            {
                Begin(Act.Pout,1.05f);
                Line(wake?"唔…还没睡醒呢":wasGrumpy?"先让我缓一缓嘛":"哼，帽子都歪啦！");
            }
            else if(invited&&invitation==Invitation.Twirl)
            {
                Mind.Play();
                Begin(Act.Spin,1.6f);
                Line("一圈，再一圈！",1.65f);
            }
            else if(before==Act.Gift)
            {
                Begin(Act.Giggle,2.1f);emit("love");Line("送给你啦～",1.9f);
            }
            else if(before==Act.Hide)
            {
                Begin(Act.Shy,2.75f);Line("被发现啦…",1.8f);
            }
            else if(!invited&&!wasGrumpy&&!wake&&zone!=TouchZone.Body)
            {
                Facing=direction;
                if(zone==TouchZone.Head||gentle)Begin(Act.Rub,2.1f);
                else if(zone==TouchZone.Hat)Begin(Act.GuardHat,1.9f);
                else if(zone==TouchZone.Hand)Begin(Act.HighFive,1.6f);
                else if(zone==TouchZone.Nose)Begin(Act.Sneeze,2.05f);
                else Begin(Act.Cheek,1.6f);
            }
            else if(reaction==Act.Nuzzle)
            {
                Begin(Act.Nuzzle,2.25f);
                Line(wasGrumpy?"好啦，和好啦～":invited?"嘿嘿，接住我啦！":"再蹭一下就好～",2.3f);
            }
            else
            {
                Begin(Act.Love,1.55f);
                if(speechLock<=0&&Rng.value<.35f)Line(Mind.Bond>=15?"嗯，是熟悉的手！":"痒痒的～",1.8f);
            }
        }
        internal void Pat(bool gentle=false,TouchZone zone=TouchZone.Body,int direction=1)
        {
            if(Playing){EndGame();return;}
            if(!Grounded&&!Floating)
            {
                emit("love");
                return;
            }
            intro=approaching=false;
            Respond(gentle,zone,direction);
        }
        void SocialTick(float dt)
        {
            Mind.Tick(dt,Action,Paused);
            still+=dt;settle-=dt;peekLock-=dt;afterReturn-=dt;speechLock-=dt;
            callDelay-=dt;
            // Let the last deliberate sweep finish, then lock on once.
            if(visit==Visit.Teased&&Age<.2f&&!usingMouse&&PointerInView&&
                (pointer-Feet).sqrMagnitude<330*330*Zoom*Zoom)aim=pointer;
            if(Visiting||Held||Life.Working&&!requested)return;
            bool free=Grounded&&!approaching&&commandOnLanding==0;
            if(requested&&callDelay<=0&&free)
            {
                if(!PointerInView)pointer=Feet-Vector2.up*(130*Zoom);
                VisitUser();
                return;
            }
            if(WatchPointer(dt,free))return;
            if(Paused||JournalOpen||requested||!free||usingMouse||settle>0||!PointerInView)return;
            bool idle=Action==Act.Idle||Action==Act.Sit||Action==Act.Look||Action==Act.Peek;
            if(returned&&(idle||Action==Act.Doze||Action==Act.Blanket)&&!Mind.Grumpy)
            {
                returned=false;
                if(Mind.AllowsVisits)
                {
                    Begin(Act.Wave,2.2f);
                    Line("回来啦？",2.2f);
                    Mind.Postpone(24);
                    return;
                }
            }
            if(!idle)return;
            if(Mind.WantsCompany&&still>.38f&&still<70&&!overBody)
            {
                hunting=Mind.Bond>=15&&Mind.Feeling==Mood.Playful&&Rng.value<.28f;
                VisitUser();
                return;
            }
            hover=overBody?hover+dt:0;
            if(hover>1.1f&&peekLock<=0&&Mind.AllowsVisits&&!Mind.Grumpy&&Action==Act.Idle)
            {
                hover=0;peekLock=40;
                Begin(Act.Peek,2.1f);
                Line("在看我吗？",2.1f);
            }
        }
    }
}
