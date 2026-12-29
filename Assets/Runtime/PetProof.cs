#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;

namespace Phoebe
{
    public static class PetProof
    {
        [MenuItem("Phoebe/Check Motion")]
        public static void CheckMotion()
        {
            var state=Random.state;
            try { Random.InitState(99); Verify(); }
            finally { Random.state=state; }
        }
        static void Verify()
        {
            var test=new PetMotor(new DesktopSurfaces(false),1,_=>{});
            void require(bool ok,string message){if(!ok) throw new System.Exception(message);}
            void advance(int steps){for(int j=0;j<steps;j++)test.Tick(.02f);}
            test.Command(1);advance(200);require(test.Paused&&test.Action==Act.Idle,"pause");
            test.Command(3);advance(200);require(!test.OnFloor&&test.Feet.y==420,"climb");
            test.Command(2);advance(25);require(test.Action==Act.Jump&&test.Feet.y<300,"hop");
            advance(70);require(!test.OnFloor&&test.Feet.y==420,"land");
            test.Drag(new Vector2(760,215));require(test.Held,"drag");test.Drop();advance(70);
            require(!test.OnFloor&&test.Feet.y==240,"top window");
            test.Command(2);advance(100);require(test.OnFloor&&test.Feet.y==640,"down");
            for(int i=0;i<4;i++){test.Pat();advance(8);}
            require(test.Action==Act.Pout&&test.Mind.Grumpy,"overstimulated");
            advance(55);require(test.Action==Act.Sulk,"sulk");
            test.Pat(true);require(test.Action==Act.Nuzzle&&!test.Mind.Grumpy,"soothed");
            test.Command(4);advance(100);require(test.Action==Act.Doze,"sleep");
            test.Command(5);require(test.Action==Act.Wave,"wave");
            test.Command(6);advance(50);
            test.Resize(.75f);advance(50);test.Resize(1.25f);advance(50);
            require(test.Zoom==1.25f&&test.Feet.y==640,"size");
            test.Command(1);advance(12000);
            string line=null;
            var point=new Vector2(260,188);
            test=new PetMotor(new DesktopSurfaces(false),1,_=>{},(text,duration)=>line=text);
            test.Observe(point,false,false);
            void wait(Act act,float timeout)
            {
                for(int i=0;i<timeout*50&&test.Action!=act;i++)advance(1);
                require(test.Action==act,"expected "+act+", got "+test.Action);
            }
            wait(Act.Invite,43);
            require(!string.IsNullOrEmpty(line)&&line.Contains("摸")&&Mathf.Abs(test.Feet.x-point.x)>127,"proactive visit");
            var where=test.Feet;
            test.Observe(new Vector2(840,155),false,false);
            advance(80);require(Mathf.Abs(test.Feet.x-where.x)<1,"do not chase pointer");
            test.Pat();require(test.Action==Act.Nuzzle&&test.Mind.Bond>0,"cuddle accepted");
            advance(160);require(!test.Visiting,"leave");
            test.Command(11);wait(Act.Invite,7);test.Pat();
            require(test.Action==Act.Spin,"play invitation");
            advance(150);test.Command(11);wait(Act.Invite,7);advance(475);
            require(!test.Visiting&&test.Mind.Cooldown>150,"ignored invite backs off");
            test.Command(12);require(!test.Mind.AllowsVisits,"silence");
            test.Command(11);wait(Act.Invite,7);
            test.Drag(new Vector2(700,340));require(test.Held&&!test.Visiting,"drag interrupts");
            test.Drop();advance(50);require(!test.Held,"drop after invite");
            test.Command(4);advance(20);test.Pat();require(test.Mind.Grumpy,"woken up");
            advance(400);require(!test.Mind.Grumpy,"self-regulation");
            test.Command(1);advance(600);require(!test.Visiting&&test.Action==Act.Idle,"pause");
            test.Command(1);
            float minEnergy=1;
            bool napped=false,climbed=false;
            for(int i=0;i<22000;i++)
            {
                if(i%300==0)test.Observe(new Vector2(i%600==0?300:805,150),false,false);
                advance(1);
                require(!test.Visiting&&test.Feet.x>=83&&test.Feet.x<=997&&test.Feet.y>=208&&test.Feet.y<=640,"quiet and in bounds");
                minEnergy=Mathf.Min(minEnergy,test.Mind.Energy);
                napped|=test.Action==Act.Doze||test.Action==Act.Blanket;
                climbed|=test.Action==Act.Climb;
            }
            require(minEnergy<.22f&&napped&&climbed,"fatigue, rest and exploration");
            test=new PetMotor(new DesktopSurfaces(false),1,_=>{});
            test.Observe(point,false,false);
            test.Command(11);wait(Act.Jump,6);advance(12);test.Command(1);
            require(test.Paused&&!test.Visiting&&test.Action==Act.Drop,"pause in flight");
            advance(90);require(test.Action==Act.Idle&&(test.Feet.y==640||test.Feet.y==420),"safe landing");
            foreach(int cmd in new[]{4,5,2})
            {
                test.Command(11);wait(Act.Invite,7);test.Command(cmd);
                wait(cmd==4?Act.Doze:cmd==5?Act.Wave:Act.Jump,2);
                advance(100);
            }
            test.Command(1);
            test.Observe(new Vector2(-100,80),false,false);
            for(int i=0;i<5000;i++){advance(1);require(!test.Visiting,"pointer outside main screen");}
            test.Observe(point,false,false);
            wait(Act.Wave,12);
            require(test.Mind.Cooldown>15,"greet after absence, avoid immediate invitation");
            for(int k=0;k<16;k++)
            {
                Random.InitState(k);
                test=new PetMotor(new DesktopSurfaces(false),.75f+.25f*(k%3),_=>{});
                test.Observe(point,false,true);advance(1600);
                require(!test.Visiting,"no interruption while mouse held");
                test.Observe(point,false,false);
                wait(Act.Invite,25);
                test.Command(12);advance(55);
                require(!test.Visiting&&!test.Mind.AllowsVisits,"toggle cancels");
            }
            var marks=new System.Collections.Generic.HashSet<string>();
            test=new PetMotor(new DesktopSurfaces(false),1,mark=>marks.Add(mark));
            test.Command(1);
            var expected=new[]{Act.Kiss,Act.Shy,Act.Dizzy,Act.Stretch,Act.Tease,Act.Read,Act.Dance,Act.Sneeze};
            for(int i=0;i<expected.Length;i++)
            {
                test.Command(20+i);
                require(test.Action==expected[i],"menu "+expected[i]);
                wait(Act.Idle,8);
                test.Command(20+i);advance(9);
                test.Drag(new Vector2(620,380));
                require(test.Held,"could not interrupt "+expected[i]);
                test.Drop();wait(Act.Idle,2);
            }
            foreach(string mark in new[]{"kiss","shy","dizzy","dance","sneeze"})
                require(marks.Contains(mark),"missing particle event "+mark);
            foreach(int dir in new[]{-1,1})
            {
                float from=test.Feet.x;
                test.Command(dir<0?28:29);
                float cycle=test.StepCycle;
                for(int j=0;j<10;j++)
                {
                    float before=test.Feet.x;
                    advance(1);
                    require(test.Action==Act.Walk&&test.Facing==dir&&(test.Feet.x-before)*dir>0,"profile heading");
                }
                float distance=Mathf.Abs(test.Feet.x-from);
                require(Mathf.Abs(test.StepCycle-Mathf.Repeat(cycle+distance/76f,1))<.001f,"walking cadence");
                wait(Act.Idle,4);
            }
            foreach(int x in new[]{420,580,380,620})test.Drag(new Vector2(x,350),.09f);
            test.Drop();wait(Act.Dizzy,2);
            test.Command(25);test.Drag(new Vector2(690,240));test.Drop();wait(Act.Idle,2);
            require(!test.Held&&!test.Visiting,"book can be interrupted");
            test=new PetMotor(new DesktopSurfaces(false),1,_=>{});
            test.Command(1);
            foreach(var zone in new[]{TouchZone.Hat,TouchZone.Head,TouchZone.Hand,TouchZone.Cheek,TouchZone.Nose})
            {
                test.Pat(false,zone,-1);
                var action=zone==TouchZone.Hat?Act.GuardHat:zone==TouchZone.Head?Act.Rub:
                    zone==TouchZone.Hand?Act.HighFive:zone==TouchZone.Cheek?Act.Cheek:Act.Sneeze;
                require(test.Action==action&&test.Facing==-1,"touch "+zone);
                if(zone==TouchZone.Head)
                {
                    for(int n=0;n<250;n++)test.ContinueRub(.02f);
                    require(test.Action==Act.Rub&&test.Age<1.5f,"continuous rub");
                }
                wait(Act.Idle,3);
            }
            var more=new[]{Act.GuardHat,Act.Rub,Act.Cheek,Act.HighFive,Act.Tumble,Act.Catch,Act.Yawn,Act.Tea,
                Act.Cookie,Act.Butterfly,Act.Hug,Act.Gift,Act.Hide,Act.Blanket,Act.Doubt,Act.Tears,Act.Proud,Act.Giggle};
            test.Observe(new Vector2(520,316),false,false);
            for(int i=0;i<more.Length;i++)
            {
                test.Command(30+i);wait(more[i],8);
                if(more[i]==Act.Gift){test.Pat();require(test.Action==Act.Giggle,"accepted flower");}
                if(more[i]==Act.Hide){require(!test.OnFloor,"peek above window");test.Pat();require(test.Action==Act.Shy,"found");}
                wait(Act.Idle,11);
            }
            test.Command(35);wait(Act.Peek,8);
            test.Observe(new Vector2(762,184),false,false);
            wait(Act.Pounce,2);wait(Act.Idle,5);require(!test.Chasing,"release pointer");
            test.Command(34);test.Drag(new Vector2(303,387));test.Drop();
            wait(Act.Idle,2);require(test.Action==Act.Idle,"interrupted run");
            Debug.Log("PET TOUCH, PURSUIT AND DAILY ACTIONS PASSED");
            Debug.Log("PET PROFILES AND GESTURES PASSED");
            Debug.Log("PET MOOD AND VISIT TESTS PASSED");
            Debug.Log("PET TESTS PASSED");
        }
    }
}
#endif
