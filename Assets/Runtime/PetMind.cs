using static UnityEngine.Mathf;
using Rng = UnityEngine.Random;

namespace Phoebe
{
    internal enum Mood { Calm, Curious, Playful, Affectionate, Grumpy, Sleepy }
    internal enum Invitation { Cuddle, Twirl }
    internal enum Pastime { Stroll, Explore, Jump, Spin, Watch, Peek, Wave, Nap, Sit, Read, Dance, Tease, Shy, Kiss, Sneeze,
                            Tea, Cookie, Butterfly, Hug, Gift, Tumble, Hide, GuardHat, Giggle, Doubt, Proud }

    // The motor owns physical commitments (a jump must land). This class owns
    // temperament. All its clocks run on simulation seconds, including the tap streak.
    internal sealed class PetMind
    {
        internal PetLife Life { get; } = new PetLife();
        static readonly string[] MoodNames={"悠闲","好奇","想玩","黏人","闹别扭","犯困"};
        internal int Bond { get; private set; }
        internal float Energy { get; private set; }=.84f;
        internal float Curiosity { get; private set; }=.82f;
        internal bool AllowsVisits { get; private set; }
        internal bool Grumpy => temper>0;
        internal float Cooldown { get; private set; }
        internal bool WantsCompany => Cooldown<=0 && AllowsVisits && !Grumpy && Energy>.27f;
        internal string Status => MoodNames[(int)Feeling]+"  ·  "+(Bond<15?"初识":Bond<45?"熟悉":Bond<75?"亲近":"形影不离");
        internal Mood Feeling
        {
            get
            {
                if(Grumpy)return Mood.Grumpy;
                if(asleep||Energy<.21f)return Mood.Sleepy;
                if(affection>0)return Mood.Affectionate;
                if(play>0)return Mood.Playful;
                return Curiosity>.64f?Mood.Curious:Mood.Calm;
            }
        }
        float temper, affection, play, lastTouch=10, bondLock;
        int taps, misses;
        bool asleep, firstVisit=true;
        Invitation previousVisit;
        Pastime last=Pastime.Watch;

        internal PetMind(int bond,bool allowsVisits)
        {
            Bond=Clamp(bond,0,100);
            AllowsVisits=allowsVisits;
            Cooldown=Rng.Range(17f,23f);
        }
        internal void Tick(float dt,Act act,bool paused)
        {
            lastTouch+=dt;
            bondLock=Max(0,bondLock-dt);
            temper=Max(0,temper-dt);
            affection=Max(0,affection-dt);
            play=Max(0,play-dt);
            asleep=act==Act.Doze||act==Act.Blanket;
            if(asleep)Energy=Min(1,Energy+dt*.05f);
            if(paused)return;
            Cooldown=Max(0,Cooldown-dt);
            if(asleep)return;
            bool active=act==Act.Jump||act==Act.Spin||act==Act.Vault||act==Act.Climb||act==Act.Dance;
            bool resting=act==Act.Sit||act==Act.Look||act==Act.Sulk;
            Energy=Clamp01(Energy+dt*(resting?.004f:active?-.023f:act==Act.Walk?-.009f:-.0032f));
            Curiosity=Clamp01(Curiosity+dt*(act==Act.Climb?-.21f:act==Act.Look?-.08f:act==Act.Read?-.048f:.011f));
        }
        internal void SetVisits(bool value)
        {
            AllowsVisits=value;
            if(value)Cooldown=Max(Cooldown,12);
        }
        internal void RestoredFocus() => Curiosity=1;
        internal void Postpone(float seconds) => Cooldown=Max(Cooldown,seconds);

        internal Invitation Ask()
        {
            // The first visit teaches the simplest gesture. Later requests vary
            // with recent attention, fatigue and what she asked for last time.
            bool game=!firstVisit && Energy>.42f &&
                (previousVisit==Invitation.Cuddle || (play>0 && Rng.value<.35f));
            firstVisit=false;
            previousVisit=game?Invitation.Twirl:Invitation.Cuddle;
            if(game)play=12;else affection=12;
            Cooldown=Rng.Range(100f,150f)-Bond*.32f;
            return previousVisit;
        }
        internal void Unanswered()
        {
            misses=Min(3,misses+1);
            Cooldown=Max(Cooldown,120+misses*60);
            affection=play=0;
        }
        internal void Reward(bool special)
        {
            misses=0;
            if(bondLock<=0)
            {
                Life.Cheer(special?6:3);
                Bond=Min(100,Bond+(special?3:1));
                bondLock=7;
            }
            Energy=Min(1,Energy+.045f);
            affection=special?16:8;
            play=0;
            Postpone(45);
        }
        internal void Play()
        {
            play=Rng.Range(6f,11f);
            affection=0;
        }
        internal void Explore() => Curiosity=Max(0,Curiosity-.43f);

        internal Act Touch(bool gentle,bool wake,bool invited)
        {
            float since=lastTouch;
            lastTouch=0;
            taps=gentle?0:since<.8f?taps+1:1;
            if(Grumpy)
            {
                if(!gentle&&since<2f)
                {
                    temper=Max(temper,4f);
                    return Act.Pout;
                }
                temper=0;taps=0;
                Reward(true);
                return Act.Nuzzle;
            }
            if(!gentle&&(wake||taps>=4))
            {
                Life.Cheer(-5);
                taps=0;temper=wake?5f:7f;
                affection=play=0;
                Postpone(50);
                return Act.Pout;
            }
            if(gentle||invited)taps=0;
            Reward(gentle||invited);
            return gentle||invited||Bond>=30&&Rng.value<.4f?Act.Nuzzle:Act.Love;
        }

        internal Pastime Choose(bool onLedge,bool away)
        {
            if(Energy<.21f||away&&(Energy<.70f||last==Pastime.Watch||last==Pastime.Sit))return last=Pastime.Nap;
            if(away)return last=onLedge?Pastime.Sit:Pastime.Watch;
            // Weighted reservoir sampling. No fixed animation order and no arrays
            // allocated per decision. A recently completed activity gets less weight.
            float total=0;
            Pastime pick=Pastime.Watch;
            void Offer(Pastime item,float weight)
            {
                if(item==last)weight*=.09f;
                total+=weight;
                if(Rng.value*total<weight)pick=item;
            }
            bool playful=Feeling==Mood.Playful;
            bool close=Feeling==Mood.Affectionate;
            Offer(Pastime.Stroll,onLedge?1.4f:1.6f);
            Offer(Pastime.Peek,close?2.8f:.55f+Curiosity);
            Offer(Pastime.Wave,close?2f:.45f+Bond*.006f);
            Offer(Pastime.Jump,playful?3f:Energy);
            Offer(Pastime.Spin,playful?2f:.75f*Energy);
            Offer(Pastime.Read,onLedge?1.7f:.42f+Curiosity*.75f);
            Offer(Pastime.Dance,playful?1.75f:Energy*.38f);
            Offer(Pastime.Tease,playful?1.2f:.15f);
            Offer(Pastime.Sneeze,.14f);
            Offer(Pastime.Tea,Energy<.5f?1.5f:.56f);
            Offer(Pastime.Cookie,.54f);
            Offer(Pastime.Butterfly,Curiosity*1.24f);
            Offer(Pastime.Hug,close?1.3f:.44f);
            Offer(Pastime.GuardHat,.41f);
            Offer(Pastime.Giggle,playful?.9f:.19f);
            Offer(Pastime.Doubt,Curiosity*.39f);
            Offer(Pastime.Proud,playful?.77f:.16f);
            if(onLedge)Offer(Pastime.Hide,1.22f+Curiosity);
            else Offer(Pastime.Tumble,playful?.84f:.21f);
            if(AllowsVisits&&Bond>=5)Offer(Pastime.Gift,close?1.7f:.25f);
            if(close)
            {
                Offer(Pastime.Shy,1.85f);
                Offer(Pastime.Kiss,.70f+Bond*.015f);
            }
            if(onLedge)Offer(Pastime.Sit,2.8f);
            else
            {
                Offer(Pastime.Explore,.38f+Curiosity*4.8f);
                Offer(Pastime.Watch,1.25f-Energy);
            }
            return last=pick;
        }
    }
}
