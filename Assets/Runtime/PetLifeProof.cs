#if UNITY_EDITOR
using UnityEngine;

namespace Phoebe
{
    internal static class PetLifeProof
    {
        internal static void Verify()
        {
            PetMotor pet=null;
            PetLife life=null;
            void require(bool ok,string message)
            {
                if(!ok)throw new System.Exception($"Pet life ({pet.Action}, {life.Serialize()}): "+message);
            }
            void advance(int seconds)
            {
                for(int i=0;i<20*seconds;i++)pet.Tick(.05f);
            }
            void reload(string save=null)
            {
                pet=new PetMotor(new DesktopSurfaces(false),1,_=>{});
                pet.Command(1);
                life=pet.Life;
                life.Restore(save);
            }

            reload();
            advance(601);
            require(life.Clip==1&&life.Hat==0&&life.Coins==60,"starting outfit and purse");
            require(life.Food==80&&life.Joy==75,"pause idle decay");
            pet.Feed(true);
            require(life.Food==80&&life.Joy==75&&life.Fish==0&&!life.Dirty,"no soup without fish");
            pet.Pat(true);
            require(life.Joy==81,"gentle touch");
            pet.Work(0);advance(8);pet.Work(2);
            require(pet.Action==Act.Pray&&Mathf.Abs(life.WorkSeconds-8)<.01f,"one job at a time");
            pet.StopWork();advance(25);
            require(!life.Working&&life.XP==0&&life.Coins==60,"no premature pay");
            require(!life.Wear(1)&&!life.Wear(2),"locked hats");

            pet.Work(1);advance(3);
            pet.Drag(new Vector2(950,250));pet.Drop();advance(3);
            require(pet.Action==Act.Fish&&pet.OnFloor,"resume fishing after drop");
            pet.Command(PetMotor.StarCommand);advance(1);
            require(pet.Playing&&life.Working,"rally interrupts pose");
            pet.Command(PetMotor.StarCommand);advance(1);
            require(!pet.Playing&&pet.Action==Act.Fish&&pet.Paused,"resume after rally");
            reload(life.Serialize());
            require(!life.Dirty&&Mathf.Abs(life.WorkSeconds-8)<.02f,"resume saved work");
            advance(51);
            require(pet.Action==Act.Fish&&life.Coins==60,"no cross-job transfer of seconds");
            pet.Command(PetMotor.StarCommand);
            for(int i=0;i<25;i++)pet.Tick(.05f);
            require(pet.Playing&&pet.Action==Act.Volley&&life.XP==2&&life.Coins==63,"paid during rally");
            pet.Feed(true);pet.Work(0);
            require(pet.Playing&&life.Current==PetLife.Jobs[1]&&life.Dirty,"rally takes priority");
            pet.Command(PetMotor.StarCommand);
            pet.Tick(.02f,539);
            require(life.Earned==27&&life.Fish==0&&life.Food==80,"catch up nine minutes");
            pet.Tick(.02f,1);
            require(life.Earned==30&&life.Fish==1&&life.Food==74&&life.Joy==79,"ten minute catch");
            pet.Tick(.02f,300);advance(6);
            require(pet.Action==Act.Fish&&life.Working&&life.Level==2&&life.Earned==45,"promotion resumes work");
            pet.StopWork();pet.SwitchHat(1);
            reload(life.Serialize());advance(62);
            require(life.Hat==1&&life.Clip==1&&life.Coins==105&&life.Fish==1&&!life.Working,"no duplicate reward");
            require(pet.SellFish()&&life.Coins==111&&!pet.SellFish()&&life.Fish==0,"sell exactly one fish");
            pet.Work(1);pet.Tick(.02f,294);pet.StopWork();
            require(life.Fish==1&&life.Earned==15&&life.Coins==126,"ten minute cost survives switching");
            pet.SwitchClip(0);pet.Feed(true);
            require(life.Hat==1&&life.Clip==0&&life.Food==100&&life.Joy==89&&life.Fish==0,"soup and clip");
            pet.Work(2);advance(90);
            require(pet.Action==Act.Read&&life.Working&&life.Earned==4,"continuous reading");
            pet.StopWork();pet.Work(0);
            require(Mathf.Abs(life.PayProgress-8f/60)<.001f,"saved fractions stay with original job");
            pet.Tick(.02f,52);
            require(life.Earned==2&&life.WorkSeconds==52&&life.XP==44,"recover last pay fraction");

            reload();
            pet.SwitchClip(2);
            require(life.Clip==1&&!pet.Buy(-1)&&!pet.Buy(9)&&!pet.Snack(1),"bad index and unowned items");
            require(pet.Buy(2)&&!pet.Buy(2)&&life.XP==5&&life.Clip==1&&life.Coins==15,"permanent purchase once");
            pet.SwitchClip(2);
            require(pet.Buy(0)&&!pet.Buy(1)&&life.Stock(0)==1&&life.Coins==3,"inventory and insufficient funds");
            reload(life.Serialize());
            require(life.Clip==2&&life.Owned(2)&&pet.Snack(0)&&!pet.Snack(0),"restore and eat once");
            require(life.Food==100&&life.Joy==83&&life.XP==7&&pet.SnackPose==0,"cake benefits and pose");
            pet.Work(2);pet.Tick(.02f,120);
            require(pet.SnackPose<0&&pet.Buy(1)&&pet.Snack(1)&&pet.SnackPose==1,"working milk break");
            require(life.Joy==100&&life.Food==100&&life.XP==15&&life.Coins==3,"milk benefits");
            advance(6);
            require(pet.Action==Act.Read&&pet.SnackPose<0,"meal art cleared on work restart");
            pet.Tick(.02f,180);
            require(pet.Buy(0)&&!pet.Snack(0)&&life.Stock(0)==1,"do not waste a meal at full stats");

            reload("{\"version\":2,\"food\":84,\"mood\":5,\"coins\":500,\"cake\":99}");
            require(!pet.Buy(0)&&life.Coins==500,"no charge for a full stack");
            pet.Drag(new Vector2(950,250));pet.Drop();
            require(pet.Snack(0)&&pet.SnackPose<0,"meal waits for landing");
            advance(2);require(pet.SnackPose==0&&life.Stock(0)==98,"deferred meal charged exactly once");
            pet.Command(5);require(pet.SnackPose<0,"interruption clears cake");
            pet.Work(2);
            for(int i=0;i<2999;i++)pet.Tick(.02f);
            require(life.Earned==0,"no pay one frame early");
            reload(life.Serialize());pet.Tick(.02f);
            require(life.Earned==4&&life.Coins==504,"one minute across a save");
            pet.Tick(.02f,1200);
            require(!life.Working&&life.Joy==3&&life.Earned==80,"low mood ends work once");

            reload("{\"version\":2,\"coins\":1800,\"food\":100,\"mood\":100}");
            pet.ToggleDecor(0);
            require(life.Decor==0&&pet.Buy(5)&&life.HomeSide==1&&life.Decor==1,"first decor appears");
            pet.ToggleDecor(0);life.HomeSide=0;
            require(pet.Buy(6)&&life.HomeSide==0&&life.Decor==2,"respect hidden home");
            life.HomeSide=2;pet.ToggleDecor(0);
            require(pet.Buy(7)&&pet.Buy(8)&&pet.Buy(3)&&pet.Buy(4),"multiple purchases");
            pet.SwitchClip(4);
            reload(life.Serialize());
            require(life.Decor==15&&life.HomeSide==2&&life.Clip==4&&life.Level==2,"restore decor and rank");
            int balance=life.Coins;
            require(!pet.Buy(8)&&life.Coins==balance&&life.XP==30,"no duplicate cost or XP");
            pet.ToggleDecor(2);require(life.Decor==11,"independent furnishings");
            pet.Work(2);pet.Tick(.02f,9600);
            require(!life.Working&&life.Earned==480&&life.WorkSeconds==7200&&life.Food==4&&life.Joy==40,
                "stop after 120 minutes with enough food for the last interval");
            pet.Work(2);require(!life.Working,"cannot restart without food");
            pet.Feed(false);pet.Work(2);pet.Tick(.02f,60);
            require(life.Earned==4&&life.Working,"free cookie recovery");

            // The optional lunch break uses only existing inventory, after the
            // last affordable interval, and can cover multiple hours in one tick.
            reload("{\"version\":2,\"food\":8,\"mood\":5,\"coins\":60,\"cake\":1,\"milk\":1}");
            require(!life.AutoSnack,"packed lunch is opt-in");
            pet.Work(2);pet.TickLife(600);
            require(!life.Working&&life.Stock(0)==1&&life.Stock(1)==1,"no implicit use of stock");
            reload("{\"version\":2,\"food\":8,\"mood\":5,\"coins\":60,\"cake\":1,\"milk\":1}");
            life.AutoSnack=true;pet.Work(2);
            reload(life.Serialize());pet.TickLife(600);
            require(life.Working&&life.AutoSnack&&life.Food==35&&life.Joy==8&&life.Stock(0)==0&&life.Stock(1)==1,
                "eat cake for hunger and restore preference");
            pet.TickLife(600);
            require(life.Working&&life.Food==39&&life.Joy==21&&life.Stock(1)==0&&life.Coins==140&&life.XP==64,
                "drink milk for mood, no automatic charge");
            pet.TickLife(3600);
            require(!life.Working&&life.Coins==300&&life.Earned==240,"empty pack stops work without spending");

            reload();
            string[] ranks={"见习修女","修女","司礼修女","执事","司铎","主教","大主教"};
            int[] xp={0,30,100,220,400,650,1000};
            pet.Work(0);
            for(int i=0;i<=1001;i++)
            {
                int total=Mathf.Min(i,1000),rank=0;
                while(rank+1<xp.Length&&total>=xp[rank+1])rank++;
                require(life.XP==total&&life.Level==rank+1&&life.Rank==ranks[rank],"rank ladder");
                require(life.Progress==total-xp[rank]&&life.Goal==(rank==6?0:xp[rank+1]-xp[rank]),"XP bar");
                require(life.Unlocked(2)==(rank==6)&&life.Coins==60+i*2,"mitre unlock and pay past max");
                if(life.Food<=4)pet.Feed(false);
                pet.Tick(.02f,60);
            }
            require(life.AtMax&&life.Wear(2)&&life.Joy==100,"maximum rank and joy");
            life.Saved();
            life.Restore("{");life.Restore("{\"version\":3}");
            require(!life.Dirty&&life.AtMax&&life.Hat==2,"ignore corrupt or unsupported saves");
            reload("{\"version\":1,\"job\":3,\"remaining\":45,\"xp\":120,\"food\":80,\"mood\":70,\"fish\":4,\"hat\":1,\"tomatoClip\":true}");
            require(life.Dirty&&life.Level==3&&life.Hat==1&&life.Clip==1&&life.Fish==4&&life.PayProgress==.5f,
                "migrate legacy countdown and outfit");
            pet.Tick(.02f,30);
            reload(life.Serialize());
            require(life.Coins==64&&life.XP==123&&life.Working&&!life.Dirty,"migration pays only once");
            reload("{\"version\":2,\"job\":99,\"xp\":-1,\"hat\":2,\"clip\":4,\"decor\":15,\"food\":-5,\"mood\":101,\"fish\":-1,\"coins\":-1}");
            require(!life.Working&&life.Level==1&&life.Hat==0&&life.Clip==1&&life.Decor==0&&life.Coins==0,
                "discard bad job, currency and locked equipment");
            require(life.Food==0&&life.Joy==100&&life.Fish==0,"sanitize care data");
            pet.Work(0);require(!life.Working,"hungry");
            reload("{\"version\":1,\"job\":1,\"remaining\":31,\"food\":80,\"mood\":0}");
            pet.Work(2);
            require(!life.Working&&life.Clip==0,"invalid legacy timer and low mood");
            pet.Command(1);advance(601);
            require(life.Food==78&&life.Joy==0&&life.XP==0,"idle decay and lower bound");
            reload("{\"version\":1,\"food\":12,\"mood\":50}");
            pet.Command(1);advance(201);
            require(life.Food==12&&life.Joy==49,"hunger accelerates mood decay");
            pet.Command(38);
            require(life.Food==32&&pet.Action==Act.Cookie,"menu snack");
            pet.Feed(false);
            require(life.Food==52&&pet.Action==Act.Cookie,"one portion per click");
            Debug.Log("PET LIFE AND MARKET TESTS PASSED");
        }
    }
}
#endif
