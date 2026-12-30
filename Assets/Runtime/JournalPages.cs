using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

namespace Phoebe
{
    internal sealed partial class PetJournal
    {
        static readonly string[] Titles={"菲比手账","海风集市","菲比衣橱","海风小屋","桌宠设置"};
        static readonly string[] Tabs={"工作","集市","衣橱","小屋","设置"};
        static readonly string[] ClipNames={"蓝色","番茄","蝴蝶结","小雏菊","星月"};
        static readonly string[] Sides={"隐藏小屋","桌面左侧","桌面右侧"};
        static readonly string[] Settings={"桌宠大小","菲比语音","动作音效","自动活动","主动邀请","桌面互动","对话气泡","上班加餐"};
        static readonly string[] Sizes={"75%","100%","125%"},Volumes={"关闭","轻声","正常"},Switch={"关闭","开启"};
        static readonly string[] Tips={
            "同时调整菲比和桌面小屋的大小","保留音效也能单独关闭语音","试听跳跃、换装和买东西时的音量",
            "暂停自动活动后，已接的工作仍会继续","允许菲比主动过来找你玩","跟着鼠标画圈，或伸手够鼠标","隐藏气泡后，手账里仍有提示",
            "快撑不住时吃背包点心，不会自动买东西"
        };
        Texture2D homeTexture;
        Sprite home;
        int previewDecor=-1;
        Transform mannequin;
        PhoebeRig model;
        string hint;

        void Refresh()
        {
            imageCount=boxCount=labelCount=0;buttons.Clear();
            Image(sheet,Width*.5f,Height*.5f,200);
            buttons.Add((new Rect(324,15,36,36),Op.Close,0));
            if(hot.op==Op.Close)Box(new Rect(327,18,30,30),Coral,203,outline);
            Label(26,44,22,Titles[tab],Ink,true);
            Box(new Rect(129,31,89,28),Cream);
            Icon(coin,145,45,21);
            Label(161,44,15,life.Coins.ToString(),Ink,true);
            Label(27,72,16,$"Lv.{life.Level}   {life.Rank}",Blue,true);
            for(int i=0;i<5;i++)
            {
                int x=20+i*68;
                Button(new Rect(x,102,64,36),Op.Tab,i,Cream,tab==i);
                Icon(tabs[i],x+17,120,22);
                Label(x+45,119,14,Tabs[i],tab==i?Teal:Ink,true,Center);
            }
            if(mannequin)mannequin.gameObject.SetActive(tab==2);
            switch(tab)
            {
                case 0:WorkPage();break;
                case 1:MarketPage();break;
                case 2:Outfits();break;
                case 3:HomePage();break;
                case 4:Options();break;
            }
            string text=pet.Receipt??hint;
            Label(188,536,text.Length>21?13:14,text,pet.Receipt!=null?Teal:Muted,pet.Receipt!=null,Center);
            for(int i=imageCount;i<images.Count;i++)images[i].enabled=false;
            for(int i=boxCount;i<boxes.Count;i++)boxes[i].enabled=false;
            for(int i=labelCount;i<labels.Count;i++)labels[i].gameObject.SetActive(false);
        }
        void WorkPage()
        {
            Label(25,157,14,life.AtMax?"经验已满":$"经验   {life.Progress} / {life.Goal}",Ink,true);
            Label(351,157,14,life.AtMax?"最高职阶":"下一级   "+life.NextRank,Muted,false,Right);
            Bar(25,171,326,9,life.AtMax?1:life.Progress/(float)life.Goal,new Color32(96,139,224,255));
            Icon(food,36,198,23);Icon(heart,208,198,23);
            Label(52,197,14,"饱食度",Ink,true);Label(224,197,14,"心情",Ink,true);
            Label(179,197,15,life.Food.ToString(),life.Food<20?Coral:Ink,true,Right);
            Label(351,197,15,life.Joy.ToString(),life.Joy<15?Coral:Ink,true,Right);
            Bar(25,211,154,8,life.Food*.01f,Gold);
            Bar(197,211,154,8,life.Joy*.01f,Rose);

            int sec=(int)life.WorkSeconds;
            Label(25,240,16,life.Working?life.Current.Name+"中":"今日工作",Ink,true);
            Label(351,240,13,life.Working?$"{sec/3600:00}:{sec/60%60:00}:{sec%60:00}   已赚 {life.Earned} 金币":"点一下开工，每分钟结算",life.Working?Teal:Muted,life.Working,Right);
            hint=life.Working?"点当前岗位收工，未满一分钟的进度会保留":"关掉手账也会继续工作，饿了会自动收工";
            for(int i=0;i<3;i++)
            {
                int x=76+112*i;
                var job=PetLife.Jobs[i];
                bool busy=job==life.Current;
                Button(new Rect(x-51,256,102,96),busy?Op.Stop:Op.Start,i,i==0?Peach:i==1?Sky:Lilac,busy,busy);
                Icon(jobs[i],x,281,47);
                Label(x,312,15,busy?"点击收工":job.Name,busy?Teal:Ink,true,Center);
                Icon(coin,x-36,334,16);
                Label(x-26,333,12,$"{job.Coins}  +{job.XP}经验/分",Ink);
                if(hot.index==i&&(hot.op==Op.Start||hot.op==Op.Stop))
                    hint=life.Working&&!busy?"换岗前请先点当前工作收工":
                        $"每 10 分钟   饱食 -{job.Cost}   心情 {job.Mood:+0;-0}"+(job.Fish>0?"   鱼 +1":"");
            }
            Label(25,374,16,"点心袋",Ink,true);
            if(life.AutoSnack)Label(86,374,12,"自动加餐",Teal,true);
            if(life.Working)
            {
                Bar(157,371,105,7,life.PayProgress,Teal);
                Label(351,374,12,$"{CeilToInt((1-life.PayProgress)*60)} 秒后发薪",Muted,false,Right);
            }
            else Label(351,374,13,"点选喂食",Muted,false,Right);
            for(int i=0;i<4;i++)
            {
                int x=25+168*(i%2),y=391+58*(i/2);
                int stock=i==0?0:i==1?life.Fish:life.Stock(i-2);
                bool empty=i>0&&stock==0;
                Button(new Rect(x,y,158,51),i<2?Op.Meal:Op.Snack,i<2?i:i-2,Cream);
                Icon(i==0?cookie:i==1?soup:goods[i-2],x+24,y+26,i==3?42:38);
                string name=i==0?"小饼干  ·  免费":(i==1?"鲜鱼汤":PetLife.Items[i-2])+(empty&&i>1?"  去买":$"  ×{stock}");
                Label(x+47,y+15,14,name,empty?Blue:Ink,true);
                string gains=i==0?"饱食 +20":i==1?"饱食+40  心情+12":$"饱食+{PetLife.FoodGain[i-2]}  心情+{PetLife.MoodGain[i-2]}";
                Label(x+47,y+35,12,gains,Muted);
            }
            if(hot==(Op.Meal,1))hint="出海捞鱼，每条鲜鱼能煮一碗汤";
            if(hot.op==Op.Snack)hint=life.Stock(hot.index)>0?"吃一份点心还能获得 2 经验":"点一下去海风集市看看";
        }

        void MarketPage()
        {
            Label(25,165,15,$"鱼篓   ×{life.Fish}",Ink,true);
            Button(new Rect(185,149,166,32),Op.Sell,0,life.Fish>0?Sky:Cream);
            Label(268,164,14,$"卖 1 条鱼   +{PetLife.SellPrice} 金币",life.Fish>0?Blue:Muted,true,Center);
            for(int i=0;i<goods.Length;i++)
            {
                int x=76+112*(i%3),y=190+86*(i/3);
                bool bought=life.Owned(i);
                Button(new Rect(x-51,y,102,80),Op.Select,i,Cream,i==selected);
                Icon(goods[i],x,y+22,i==1?46:i>=5?40:35);
                Label(x,y+48,14,PetLife.Items[i]+(i>=2&&i<5?"发卡":""),Ink,true,Center);
                if(bought)Label(x,y+66,12,"已拥有",Teal,true,Center);
                else
                {
                    Icon(coin,x-12,y+67,16);
                    Label(x+8,y+66,13,PetLife.Prices[i].ToString(),life.Coins<PetLife.Prices[i]?Coral:Muted,true,Center);
                }
            }
            int k=selected;
            bool have=life.Owned(k);
            string detail=k<2?$"饱食+{PetLife.FoodGain[k]}   心情+{PetLife.MoodGain[k]}":k<5?"发卡 · 可搭配任意帽子":"家具 · 放在海风小屋";
            Label(26,461,14,detail,Ink,true);
            Label(26,485,13,k<2?$"背包 ×{life.Stock(k)}    吃下 +{PetLife.SnackXP} 经验":
                have?"可以随时更换":$"首次收藏 +{PetLife.PurchaseXP} 经验",Muted);
            Button(new Rect(218,451,133,46),Op.Buy,k,have?Sky:Peach);
            Label(284,473,15,have?(k<5?"去衣橱":"去小屋"):$"购买  {PetLife.Prices[k]} 金币",have?Blue:Ink,true,Center);
            hint=hot.op==Op.Sell?"一条鲜鱼可换 6 金币，也能留着煮汤":
                k<2?"买好后，去工作页的点心袋里喂菲比":k<5?"发卡买一次就能一直戴":"买下家具后，会自动摆进小屋";
        }

        void Outfits()
        {
            if(!mannequin)
            {
                mannequin=new GameObject("Fitting mirror").transform;
                mannequin.SetParent(root,false);
                mannequin.localPosition=new Vector3(103,-214,0);
                mannequin.localScale=Vector3.one*.54f;
                mannequin.gameObject.AddComponent<SortingGroup>().sortingOrder=205;
                model=new PhoebeRig(mannequin);
            }
            bool pin=hot.op==Op.Clip,hat=hot.op==Op.Hat;
            model.Clip=pin?hot.index:life.Clip;
            model.Headwear=hat?hot.index:life.Hat;
            model.Draw(Act.Idle,1,.4f,-1,0,Vector2.zero,0);
            SortingGroup.UpdateAllSortingGroups();
            Box(new Rect(25,151,326,133),Sky);
            bool preview=model.Clip!=life.Clip||model.Headwear!=life.Hat;
            Label(182,182,14,preview?"试戴中":"今天的搭配",Blue,true);
            Label(182,216,18,PetLife.Hats[model.Headwear],Ink,true);
            Label(182,247,16,ClipNames[model.Clip]+"发卡",Ink);
            Label(25,303,16,"帽子",Ink,true);
            Label(351,303,13,"晋升解锁",Muted,false,Right);
            for(int i=0;i<3;i++)
            {
                int x=76+i*112;
                Button(new Rect(x-51,320,102,70),Op.Hat,i,Cream,i==life.Hat,true);
                Icon(rig.HatIcon(i),x,344,i==0?60:70);
                Label(x,375,13,life.Unlocked(i)?PetLife.Hats[i]:$"Lv.{PetLife.HatLevels[i]} 解锁",life.Unlocked(i)?Ink:Muted,true,Center);
            }
            Label(25,411,16,"发卡",Ink,true);
            Label(351,411,13,"移到上面试戴",Muted,false,Right);
            for(int i=0;i<5;i++)
            {
                int x=56+i*66;
                bool have=i<2||life.Owned(i);
                Button(new Rect(x-31,428,62,72),Op.Clip,i,Cream,life.Clip==i,true);
                Icon(pins[i],x,452,35);
                if(have)Label(x,484,13,ClipNames[i],Ink,true,Center);
                else
                {
                    Icon(coin,x-13,485,16);
                    Label(x+8,484,13,PetLife.Prices[i].ToString(),Muted,true,Center);
                }
            }
            hint=hat&&!life.Unlocked(hot.index)?$"{PetLife.Hats[hot.index]}需要达到 Lv.{PetLife.HatLevels[hot.index]}":
                 pin&&hot.index>=2&&!life.Owned(hot.index)?"点一下去集市看看这枚发卡":"帽子和发卡可以分开搭配";
        }
        void HomePage()
        {
            if(!homeTexture)
            {
                homeTexture=new Texture2D(608,304,TextureFormat.RGBA32,false);
                home=Own(Sprite.Create(homeTexture,new Rect(0,0,608,304),Vector2.one*.5f,2,0,SpriteMeshType.FullRect));
            }
            int decor=life.Decor;
            if(hot.op==Op.Decor)decor|=1<<hot.index;
            if(decor!=previewDecor)
            {
                homeTexture.SetPixels32(PetCottage.Compose(decor,608));
                homeTexture.Apply(false);previewDecor=decor;
            }
            Box(new Rect(25,151,326,160),Sky);
            Icon(home,188,231,310);
            Label(25,330,16,"我的家具",Ink,true);
            Label(351,330,13,decor!=life.Decor?"预览中":"点选摆放或收起",Muted,false,Right);
            for(int i=0;i<4;i++)
            {
                int x=64+83*i;
                bool have=life.Owned(i+5),placed=(life.Decor&(1<<i))!=0;
                Button(new Rect(x-39,346,77,90),Op.Decor,i,Cream,placed,true);
                Icon(goods[5+i],x,370,43);
                Label(x,401,13,PetLife.Items[5+i],Ink,true,Center);
                if(have)Label(x,420,12,placed?"已摆放":"已收起",placed?Teal:Muted,false,Center);
                else
                {
                    Icon(coin,x-13,421,16);
                    Label(x+8,420,13,PetLife.Prices[5+i].ToString(),Muted,true,Center);
                }
            }
            for(int i=0;i<3;i++)
            {
                int x=76+112*i;
                Button(new Rect(x-51,455,102,42),Op.Place,i,Cream,life.HomeSide==i);
                Label(x,475,14,Sides[i],life.HomeSide==i?Teal:Ink,true,Center);
            }
            hint=hot.op==Op.Decor&&!life.Owned(5+hot.index)?"喜欢这件家具？点一下去集市看看":"小屋贴着桌面下沿，鼠标可以直接穿过";
        }
        void Options()
        {
            hint="设置立即生效，退出后自动保存";
            for(int row=0;row<Settings.Length;row++)
            {
                int y=170+44*row;
                Label(25,y-1,15,Settings[row],Ink,true);
                int value=app!=null?app.GetSetting(row):
                    (row==3&&pet.Paused||row==7&&!life.AutoSnack)?0:1;
                var choices=row==0?Sizes:row<3?Volumes:Switch;
                int w=228/choices.Length;
                for(int j=0;j<choices.Length;j++)
                {
                    int x=126+w*j;
                    Button(new Rect(x,y-18,w-5,36),Op.Setting,3*row+j,Cream,value==j);
                    Label(x+(w-5)/2,y-1,14,choices[j],value==j?Teal:Muted,value==j,Center);
                }
                if(hot.op==Op.Setting&&hot.index/3==row)hint=Tips[row];
            }
        }
    }
}
