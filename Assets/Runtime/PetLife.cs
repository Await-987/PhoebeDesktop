using System;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Phoebe
{
    // One simulation clock. Closing the app pauses both care and the current shift.
    internal sealed class PetLife
    {
        internal sealed class Shift
        {
            internal readonly string Name;
            internal readonly Act Pose;
            internal readonly int Coins, XP;          // per minute
            internal readonly int Cost, Mood, Fish;  // per ten minutes
            internal Shift(string name,Act pose,int coins,int xp,int cost,int mood,int fish=0)
            {
                Name=name;Pose=pose;Coins=coins;XP=xp;Cost=cost;Mood=mood;Fish=fish;
            }
        }
        internal static readonly Shift[] Jobs={
            new Shift("修会祈祷",Act.Pray,2,1,4,5),
            new Shift("出海捞鱼",Act.Fish,3,2,6,-2,1),
            new Shift("书库值班",Act.Read,4,3,8,-5)
        };
        static readonly string[] Ranks={"见习修女","修女","司礼修女","执事","司铎","主教","大主教"};
        static readonly int[] Thresholds={0,30,100,220,400,650,1000};
        internal static readonly string[] Hats={"白礼帽","水手帽","大主教冠"};
        internal static readonly int[] HatLevels={1,2,7};

        // Indices are permanent save identifiers. 0–1 are stackable foods,
        // 2–4 are extra hair clips, 5–8 are independently placed furnishings.
        internal static readonly string[] Items={"草莓蛋糕","蜂蜜牛奶","蝴蝶结","小雏菊","星月",
            "铃兰盆栽","星月吊灯","小熊玩偶","海湾鱼缸"};
        internal static readonly int[] Prices={12,8,45,95,180,36,80,150,260};
        internal static readonly int[] FoodGain={35,12}, MoodGain={8,18};
        internal const int SellPrice=6, SnackXP=2, PurchaseXP=5;
        const int FirstDecor=5, InitialCoins=60, WalletLimit=999999;

        [Serializable]
        struct Data
        {
            public int version, xp, food, mood, fish, hat, job;
            public float hungerClock, moodClock;
            public int coins, earned, cake, milk, owned, clip, decor, homeSide;
            public bool autoSnack;
            public double workSeconds;
            public double[] jobClocks;
            // Version 1 only. Never treat a legacy countdown as a new payout.
            public bool tomatoClip;
            public float remaining;
        }
        Data data=new Data{version=2,food=80,mood=75,clip=1,coins=InitialCoins,jobClocks=new double[Jobs.Length]};
        internal bool Dirty {get;private set;}
        internal int Food=>data.food;
        internal int Joy=>data.mood;
        internal int Fish=>data.fish;
        internal int Hat=>data.hat;
        internal int Clip=>data.clip;
        internal int Decor=>data.decor;
        internal bool AutoSnack
        {
            get=>data.autoSnack;
            set{if(value!=AutoSnack){data.autoSnack=value;Dirty=true;}}
        }
        internal int HomeSide
        {
            get=>data.homeSide;
            set
            {
                if(value<0||value>2||HomeSide==value)return;
                data.homeSide=value;Dirty=true;
            }
        }
        internal int Coins=>data.coins;
        internal int XP=>data.xp;
        internal int Level {get;private set;}=1;
        internal bool AtMax=>Level==Ranks.Length;
        internal string Rank=>Ranks[Level-1];
        internal string NextRank=>AtMax?"":Ranks[Level];
        internal int Progress=>XP-Thresholds[Level-1];
        internal int Goal=>AtMax?0:Thresholds[Level]-Thresholds[Level-1];
        internal bool Working=>data.job>0;
        internal Shift Current=>Working?Jobs[data.job-1]:null;
        internal float WorkSeconds=>(float)data.workSeconds;
        internal int Earned=>data.earned;
        internal float PayProgress=>Working?(float)(data.jobClocks[data.job-1]%60/60):0;
        internal bool Unlocked(int hat)=>hat>=0&&hat<Hats.Length&&Level>=HatLevels[hat];
        internal int Stock(int item)=>item==0?data.cake:item==1?data.milk:0;
        internal bool Owned(int item)=>item>=2&&item<Items.Length&&(data.owned&(1<<item))!=0;
        internal string Serialize()=>JsonUtility.ToJson(data);
        internal void Saved()=>Dirty=false;
        void GainXP(int amount)
        {
            data.xp=Clamp(XP+amount,0,Thresholds[Thresholds.Length-1]);
            while(!AtMax&&XP>=Thresholds[Level])Level++;
            Dirty=true;
        }
        static float Clock(float n,float max)=>n>=0&&n<max?n:0;
        internal void Restore(string json)
        {
            if(string.IsNullOrEmpty(json))return;
            Data saved;
            try{saved=JsonUtility.FromJson<Data>(json);}
            catch(ArgumentException){return;}
            if(saved.version!=1&&saved.version!=2)return;
            bool legacy=saved.version==1;
            data=saved;
            if(data.job<0||data.job>Jobs.Length)data.job=0;
            if(legacy)
            {
                data.version=2;
                data.autoSnack=false;
                data.coins=InitialCoins;
                data.clip=data.tomatoClip?1:0;
                data.owned=data.decor=data.homeSide=data.cake=data.milk=data.earned=0;
                data.jobClocks=new double[Jobs.Length];
                data.workSeconds=0;
                if(Working)
                {
                    // Credit the same fraction of the first pay minute.
                    int duration=data.job*30;
                    if(data.remaining>0&&data.remaining<=duration)
                        data.workSeconds=data.jobClocks[data.job-1]=60*(1-data.remaining/(double)duration);
                    else data.job=0;
                }
                data.remaining=0;data.tomatoClip=false;
            }
            if(data.jobClocks==null||data.jobClocks.Length!=Jobs.Length)data.jobClocks=new double[Jobs.Length];
            for(int i=0;i<Jobs.Length;i++)
                if(!(data.jobClocks[i]>=0&&data.jobClocks[i]<600))data.jobClocks[i]=0;
            if(!(data.workSeconds>=0&&data.workSeconds<=int.MaxValue))data.workSeconds=0;
            data.earned=Clamp(Earned,0,WalletLimit);
            data.coins=Clamp(Coins,0,WalletLimit);
            data.cake=Clamp(data.cake,0,99);data.milk=Clamp(data.milk,0,99);
            data.owned=Max(0,data.owned)&((1<<Items.Length)-1)&~3;
            data.decor=Max(0,data.decor)&(data.owned>>FirstDecor);
            if(HomeSide<0||HomeSide>2)data.homeSide=0;
            if(!ClipAvailable(Clip))data.clip=1;
            data.food=Clamp(Food,0,100);
            data.mood=Clamp(Joy,0,100);
            data.fish=Clamp(Fish,0,999);
            data.hungerClock=Clock(data.hungerClock,300);
            data.moodClock=Clock(data.moodClock,600);
            Level=1;GainXP(0);
            if(!Unlocked(Hat))data.hat=0;
            if(Working&&CannotWork(Current)!=null)data.job=0;
            Dirty=legacy;
        }

        internal bool Wear(int index)
        {
            if(!Unlocked(index))return false;
            data.hat=index;
            Dirty=true;
            return true;
        }
        bool ClipAvailable(int index)=>index==0||index==1||index<FirstDecor&&Owned(index);
        internal bool WearClip(int index)
        {
            if(!ClipAvailable(index))return false;
            data.clip=index;
            Dirty=true;
            return true;
        }
        internal bool ToggleDecor(int index)
        {
            if(index<0||index>=Items.Length-FirstDecor||!Owned(index+FirstDecor))return false;
            data.decor^=1<<index;
            Dirty=true;
            return true;
        }
        internal void Cheer(int amount)
        {
            int next=Clamp(Joy+amount,0,100);
            if(next==Joy)return;
            data.mood=next;Dirty=true;
        }
        internal string Meal(bool soup)
        {
            if(soup&&Fish==0)return "先去捞一条鱼吧";
            if(Food==100&&(!soup||Joy==100))return "已经吃饱啦";
            if(soup){data.fish--;Cheer(12);}
            data.food=Min(100,Food+(soup?40:20));
            Dirty=true;
            return null;
        }
        internal string Buy(int item)
        {
            if(item<0||item>=Items.Length)return "找不到这件商品";
            if(Owned(item))return "已经买过啦";
            if(Stock(item)>=99)return "背包放不下啦";
            if(Coins<Prices[item])return "金币不够啦";
            data.coins-=Prices[item];
            if(item==0)data.cake++;
            else if(item==1)data.milk++;
            else
            {
                if(item>=FirstDecor)
                {
                    if((data.owned>>FirstDecor)==0&&HomeSide==0)HomeSide=1;
                    data.decor|=1<<(item-FirstDecor);
                }
                data.owned|=1<<item;
                GainXP(PurchaseXP);
            }
            Dirty=true;
            return null;
        }
        internal string Snack(int item)
        {
            if(Stock(item)<=0)return "先去集市买一点吧";
            if(Food==100&&Joy==100)return "吃饱啦，留着下次吧";
            if(item==0)data.cake--;else data.milk--;
            data.food=Min(100,Food+FoodGain[item]);
            Cheer(MoodGain[item]);
            GainXP(SnackXP);
            return null;
        }
        internal string SellFish()
        {
            if(Fish==0)return "先去捞一条鱼吧";
            if(Coins+SellPrice>WalletLimit)return "钱包满啦";
            data.fish--;data.coins+=SellPrice;
            Dirty=true;
            return null;
        }

        // At a ten-minute boundary, use one packed snack only if the next
        // interval would otherwise be impossible. Never shop on the user's behalf.
        void TakeBreak(Shift job)
        {
            if(!AutoSnack||Coins+job.Coins>WalletLimit||Fish+job.Fish>999)return;
            if(Food>=job.Cost&&Joy+job.Mood>=0)return;
            int first=Food<job.Cost?0:1;
            int meal=Stock(first)>0?first:1-first;
            if(Stock(meal)>0)Snack(meal);
        }

        string CannotWork(Shift job)
        {
            if(Food<job.Cost)return "饿啦，先吃点东西吧";
            if(Joy+job.Mood<0)return "先祈祷放松一下吧";
            if(Fish+job.Fish>999)return "鱼篓满啦";
            if(Coins+job.Coins>WalletLimit)return "钱包满啦";
            return null;
        }
        internal string Start(int index)
        {
            if(index<0||index>=Jobs.Length)return "找不到这份工作";
            if(Working)return "先收工再换岗位吧";
            string reason=CannotWork(Jobs[index]);
            if(reason!=null)return reason;
            data.job=index+1;
            data.workSeconds=data.earned=0;
            Dirty=true;
            return null;
        }
        internal void Stop()
        {
            data.job=0;Dirty=true;
        }

        // Only full minutes pay. Each job owns its own ten-minute clock so a
        // switch never loses a partial minute, transfers it, or evades a cost.
        internal string Tick(float dt,bool paused)
        {
            if(!(dt>0)||float.IsInfinity(dt))return null;
            if(!Working)
            {
                if(paused)return null;
                data.hungerClock+=dt;
                data.moodClock+=dt*(Food<20?3:1);
                if(data.hungerClock>=300)
                {
                    data.food=Max(0,Food-FloorToInt(Min(100,data.hungerClock/300)));
                    data.hungerClock%=300;Dirty=true;
                }
                if(data.moodClock>=600)
                {
                    Cheer(-FloorToInt(Min(100,data.moodClock/600)));
                    data.moodClock%=600;
                }
                return null;
            }
            var job=Current;
            int index=data.job-1;
            double remaining=dt;
            // Catch up slow frames minute by minute. Even a huge delta is
            // bounded by available food and the finite snack inventory.
            while(remaining>0)
            {
                string reason=CannotWork(job);
                if(reason!=null){Stop();return reason;}
                double clock=data.jobClocks[index];
                int next=((int)(clock/60)+1)*60;
                double untilPay=next-clock;
                if(remaining+.00001<untilPay)
                {
                    data.jobClocks[index]+=remaining;
                    data.workSeconds+=remaining;
                    break;
                }
                remaining-=untilPay;
                data.workSeconds+=untilPay;
                data.jobClocks[index]=next%600;
                data.coins+=job.Coins;
                data.earned=Min(WalletLimit,Earned+job.Coins);
                GainXP(job.XP);
                if(next==600)
                {
                    data.food-=job.Cost;
                    Cheer(job.Mood);
                    data.fish+=job.Fish;
                    TakeBreak(job);
                }
                reason=CannotWork(job);
                if(reason!=null){Stop();return reason;}
            }
            return null;
        }
    }

    internal sealed partial class PetMotor
    {
        internal PetLife Life=>Mind.Life;
        internal bool JournalOpen {get;set;}
        internal string Receipt {get;private set;}
        internal int SnackPose {get;private set;}=-1;
        float receiptTime;
        bool workPose;

        void LifeMessage(string text,string bubble=null)
        {
            Receipt=text;receiptTime=4;
            if(!Playing&&!Visiting)Line(bubble??text,3);
        }

        internal void SwitchHat(int index)
        {
            if(index<0||index>=PetLife.Hats.Length)return;
            if(!Life.Wear(index))
            {
                LifeMessage($"升到 {PetLife.HatLevels[index]} 级解锁");
                return;
            }
            emit("stars");
            LifeMessage(PetLife.Hats[index]+"，好看吗？");
        }
        internal void SwitchClip(int clip)
        {
            if(!Life.WearClip(clip)){LifeMessage("先去集市买发卡吧");return;}
            emit("stars");
            LifeMessage(clip==0?"换回蓝发卡啦":clip==1?"小番茄，戴好啦！":"戴上"+PetLife.Items[clip]+"啦！");
        }
        internal void ToggleDecor(int index)
        {
            if(!Life.ToggleDecor(index)){LifeMessage("先去集市买家具吧");return;}
            LifeMessage(((Life.Decor&(1<<index))!=0?"摆好":"收起")+PetLife.Items[index+5]+"啦");
        }
        void Promotion()
        {
            emit("stars");
            string extra=Life.Level==2?"解锁水手帽":Life.AtMax?"解锁大主教冠":"";
            LifeMessage("晋升为"+Life.Rank+"！"+extra,"晋升为"+Life.Rank+"！");
        }
        internal bool Buy(int item)
        {
            int level=Life.Level;
            string message=Life.Buy(item);
            if(message!=null){LifeMessage(message);return false;}
            if(Life.Level>level)Promotion();
            else LifeMessage(PetLife.Items[item]+(item<2?"已放入背包":item<5?"已收入衣橱":"已摆好")+"！");
            return true;
        }
        internal bool Snack(int item)
        {
            if(Playing){LifeMessage("等这局结束再吃吧");return false;}
            int level=Life.Level;
            string message=Life.Snack(item);
            if(message!=null){LifeMessage(message);return false;}
            Command(item==0?CakePose:MilkPose);
            emit("love");
            if(Life.Level>level)Promotion();
            else LifeMessage(item==0?"草莓蛋糕好甜呀！":"蜂蜜牛奶暖呼呼！");
            return true;
        }
        internal bool SellFish()
        {
            string message=Life.SellFish();
            if(message!=null){LifeMessage(message);return false;}
            LifeMessage($"卖出鲜鱼，金币+{PetLife.SellPrice}");
            return true;
        }
        internal void Feed(bool soup)
        {
            if(Playing){LifeMessage("等这局结束再吃吧");return;}
            string message=Life.Meal(soup);
            if(message!=null){LifeMessage(message);return;}
            Command(soup?37:CookiePose);
            emit("love");
            LifeMessage(soup?"鲜鱼汤暖呼呼！":"饼干真香呀！");
        }
        internal void Work(int index)
        {
            if(Playing){LifeMessage("先玩完这一局吧");return;}
            string message=Life.Start(index);
            if(message!=null){LifeMessage(message);return;}
            ResetStroke();
            intro=approaching=false;
            commandOnLanding=0;
            bool land=!Grounded||Visiting;
            CancelVisit();ClearLine();
            if(land)Fall();else ResumeWork();
            LifeMessage(index==0?"愿你今天也平安":index==1?"扬帆，捞鱼去！":"我去整理藏书啦");
        }
        internal void StopWork()
        {
            if(!Life.Working)return;
            Life.Stop();
            if(workPose)Begin(Act.Idle,1);
            LifeMessage($"本次收入 {Life.Earned} 金币","先休息一下吧");
        }
        void ResumeWork()
        {
            var pose=Life.Current.Pose;
            if(pose==Act.Fish)Facing=Feet.x<Bounds.center.x?1:-1;
            Begin(pose,pose==Act.Read?7.5f:60);
            workPose=true;
        }
        internal void TickLife(float dt)
        {
            if(receiptTime>0&&(receiptTime-=dt)<=0)Receipt=null;
            int level=Life.Level,cake=Life.Stock(0),milk=Life.Stock(1);
            string reason=Life.Tick(dt,Paused);
            if(reason!=null&&workPose)Begin(Act.Idle,1);
            if(Life.Level>level)
            {
                if(workPose||Action==Act.Idle&&!Playing&&!requested&&!Visiting)Begin(Act.Dance,4.28f);
                Promotion();
            }
            else if(cake>Life.Stock(0)||milk>Life.Stock(1))
            {
                bool hadCake=cake>Life.Stock(0);
                if(workPose&&Life.Working)
                {
                    Begin(hadCake?Act.Cookie:Act.Tea,hadCake?4:4.5f);
                    SnackPose=hadCake?0:1;
                }
                LifeMessage("上班加餐 · "+PetLife.Items[hadCake?0:1]);
            }
            if(reason!=null)
                LifeMessage("已收工 · "+reason,reason);
        }
    }
}
