using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using Object=UnityEngine.Object;

namespace Phoebe
{
    // Same coordinate system in the practice scene and on the Windows desktop.
    // Keep the page still while the pointer moves, even if Phoebe moves away.
    internal sealed partial class PetJournal : IDisposable
    {
        internal const int ToggleCommand=16,MarketCommand=17,SettingsCommand=18,Width=376,Height=568;
        enum Op { None,Close,Tab,Start,Stop,Meal,Snack,Select,Buy,Sell,Hat,Clip,Decor,Place,Setting }
        readonly List<(Rect rect,Op op,int index)> buttons=new List<(Rect,Op,int)>();
        (Op op,int index) hot,pressed;
        int tab,selected;
        readonly DesktopPet app;
        readonly PetSounds sounds;
        readonly PetLife life;
        readonly PhoebeRig rig;
        readonly List<SpriteRenderer> images=new List<SpriteRenderer>();
        readonly List<SpriteRenderer> boxes=new List<SpriteRenderer>();
        readonly List<TextMesh> labels=new List<TextMesh>();
        int imageCount,boxCount,labelCount;
        readonly Sprite sheet,card,outline,check,pill,coin,food,heart,cookie,soup;
        readonly Sprite[] tabs=new Sprite[5],jobs=new Sprite[3],pins=new Sprite[5],goods=new Sprite[9];
        static readonly Color32 Cream=new Color32(255,253,246,255),Sky=new Color32(220,240,255,255),
            Mint=new Color32(218,246,236,255),Peach=new Color32(255,231,201,255),
            Gold=new Color32(250,175,65,255),Rose=new Color32(243,124,146,255),
            Rim=new Color32(219,208,192,255),Lilac=new Color32(235,230,253,255);
        static readonly Color32 Ink=new Color32(49,49,83,255), Muted=new Color32(88,92,119,255),
            Blue=new Color32(34,103,156,255), Teal=new Color32(25,122,141,255), Coral=new Color32(174,70,61,255);
        readonly List<Sprite> owned=new List<Sprite>();
        readonly Transform root;
        readonly Font font;
        readonly WinPetWindow window;
        readonly Camera camera;
        readonly PetMotor pet;
        RenderTexture target;
        Texture2D readback;
        Color32[] pixels;
        RectInt area;
        Vector2 origin;
        float scale=1;
        bool dirty=true;
        int lastSecond=-1,lastFood=-1,lastJoy=-1,lastCoins=-1;
        string lastReceipt;

        internal PetJournal(Transform parent,PetMotor pet,PhoebeRig rig,bool desktop,DesktopPet app=null,PetSounds sounds=null)
        {
            this.rig=rig;life=pet.Life;this.app=app;this.sounds=sounds;
            this.pet=pet;
            root=new GameObject("Phoebe • journal").transform;
            root.SetParent(parent,false);
            font=Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei UI","Microsoft YaHei","微软雅黑",
                "DengXian","SimHei","SimSun","PingFang SC","Noto Sans CJK SC"},32);
            var paper=Resources.Load<Texture2D>("Journal");
            Sprite cut(int x,int y,int w,int h,int edge=0)
            {
                var rect=new Rect(x*2,paper.height-(y+h)*2,w*2,h*2);
                return Own(Sprite.Create(paper,rect,Vector2.one*.5f,2,0,SpriteMeshType.FullRect,Vector4.one*(edge*2)));
            }
            sheet=cut(0,0,Width,Height);
            card=cut(0,576,36,36,11);
            outline=cut(44,576,40,40,14);
            check=cut(90,584,20,20);
            pill=cut(120,584,12,12,5);
            coin=cut(137,577,30,30);
            food=cut(218,581,24,24);heart=cut(247,581,24,24);
            cookie=cut(3,696,44,44);soup=cut(171,696,44,44);
            pins[0]=cut(177,578,32,32);
            for(int i=0;i<5;i++)tabs[i]=cut(i*48,756,48,48);
            for(int i=0;i<3;i++)jobs[i]=cut(21+112*i,621,60,60);
            for(int i=1;i<5;i++)pins[i]=rig.ClipIcon(i);
            var cottage=Resources.Load<Texture2D>("Cottage");
            for(int i=0;i<goods.Length;i++)
                goods[i]=i<2?rig.SnackIcon(i):i<5?pins[i]:
                    Own(Sprite.Create(cottage,PetCottage.IconRect(i-5),Vector2.one*.5f,1,0,SpriteMeshType.FullRect));
            if(desktop)
            {
                window=new WinPetWindow(overlay:true,interactive:true);
                camera=new GameObject("Journal camera").AddComponent<Camera>();
                camera.transform.SetParent(root,false);
                camera.transform.localPosition=new Vector3(Width/2,-Height/2,-10);
                camera.enabled=false;camera.orthographic=true;camera.orthographicSize=Height/2;
                camera.aspect=(float)Width/Height;
                camera.clearFlags=CameraClearFlags.SolidColor;
                camera.backgroundColor=Color.clear;
                camera.allowHDR=camera.allowMSAA=false;
                root.position=new Vector3(10000,0,0);
            }
            root.gameObject.SetActive(false);
        }

        Sprite Own(Sprite sprite){owned.Add(sprite);return sprite;}
        // The five pages share the same pool. No new scene objects when a timer changes.
        SpriteRenderer Image(Sprite sprite,float x,float y,int order)
        {
            if(imageCount==images.Count)
            {
                var item=new GameObject("Journal ink").AddComponent<SpriteRenderer>();
                item.transform.SetParent(root,false);
                images.Add(item);
            }
            var image=images[imageCount++];
            image.enabled=true;
            image.transform.localPosition=new Vector3(x,-y,0);
            image.transform.localScale=Vector3.one;
            image.sprite=sprite;image.sortingOrder=order;image.color=Color.white;
            return image;
        }
        void Icon(Sprite sprite,float x,float y,float width,int order=205)
        {
            var image=Image(sprite,x,y,order);
            image.transform.localScale=Vector3.one*(width/sprite.bounds.size.x);
        }
        const TextAnchor Left=TextAnchor.MiddleLeft,Right=TextAnchor.MiddleRight,Center=TextAnchor.MiddleCenter;
        void Label(float x,float y,int size,string text,Color color,bool bold=false,TextAnchor align=Left)
        {
            if(labelCount==labels.Count)
            {
                var item=new GameObject("Journal label").AddComponent<TextMesh>();
                item.transform.SetParent(root,false);
                item.font=font;item.characterSize=5;
                var renderer=item.GetComponent<MeshRenderer>();
                renderer.sharedMaterial=font.material;renderer.sortingOrder=207;
                labels.Add(item);
            }
            var label=labels[labelCount++];
            label.gameObject.SetActive(true);
            label.transform.localPosition=new Vector3(x,-y,0);
            label.fontSize=size*2;label.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;
            label.anchor=align;label.color=color;label.text=text;
        }
        void Box(Rect r,Color color,int order=201,Sprite shape=null)
        {
            if(boxCount==boxes.Count)
            {
                var item=new GameObject("Journal panel").AddComponent<SpriteRenderer>();
                item.transform.SetParent(root,false);
                item.drawMode=SpriteDrawMode.Sliced;
                boxes.Add(item);
            }
            var image=boxes[boxCount++];
            image.enabled=true;
            image.transform.localPosition=new Vector3(r.center.x,-r.center.y,0);
            image.sprite=shape?shape:card;
            image.sortingOrder=order;
            image.size=r.size;image.color=color;
        }
        void Button(Rect r,Op op,int index,Color color,bool active=false,bool tick=false)
        {
            buttons.Add((r,op,index));
            bool over=hot==(op,index);
            Box(r,active?Mint:color,202);
            Box(r,over?(hot==pressed?Coral:Blue):active?Teal:Rim,203,outline);
            if(tick&&active)Icon(check,r.xMax-5,r.y+6,17,206);
        }
        void Bar(float x,float y,float w,float h,float fraction,Color color)
        {
            Box(new Rect(x,y,w,h),new Color32(232,226,218,255),202,pill);
            if(fraction>0)Box(new Rect(x,y,Max(4,w*Clamp01(fraction)),h),color,203,pill);
        }
        internal void Invalidate()=>dirty=true;
        internal void Open(int page)
        {
            tab=page;
            if(!pet.JournalOpen)Toggle();
            pressed=hot=default;dirty=true;
        }
        internal void Toggle()
        {
            pet.JournalOpen=!pet.JournalOpen;
            root.gameObject.SetActive(pet.JournalOpen);
            pressed=hot=default;dirty=true;
            if(pet.JournalOpen)Position();
            else window?.Hide();
        }
        void Position()
        {
            area=pet.Bounds;
            float preferred=window==null?1:Clamp(Round(area.height/270f)*.25f,1,1.5f);
            scale=Min(preferred,Min((area.width-4f)/Width,(area.height-4f)/Height));
            scale=Max(.1f,scale);
            int w=RoundToInt(Width*scale),h=RoundToInt(Height*scale);
            float gap=126*pet.Zoom;
            float x=pet.Feet.x<(area.xMin+area.xMax)*.5f?pet.Feet.x+gap:pet.Feet.x-gap-w;
            origin=new Vector2(Round(Clamp(x,area.xMin,area.xMax-w)),Round(Clamp(pet.Feet.y-h,area.yMin,area.yMax-h)));
            if(window==null)
            {
                root.localScale=Vector3.one*scale;
                root.localPosition=new Vector3(origin.x,-origin.y,0);
            }
            else if(!target||target.width!=w||target.height!=h)
            {
                ReleaseFrame();
                target=new RenderTexture(w,h,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear);
                target.Create();camera.targetTexture=target;
                readback=new Texture2D(w,h,TextureFormat.RGBA32,false,true);
                pixels=new Color32[w*h];
            }
            dirty=true;
        }

        internal bool Over(Vector2 point,IntPtr handle)
        {
            if(!pet.JournalOpen)return false;
            if(window!=null)return window.Handle==handle;
            return new Rect(5,5,366,556).Contains((point-origin)/scale);
        }
        internal void Pointer(Vector2 mouse,bool over,bool down,bool up)
        {
            if(!pet.JournalOpen)return;
            var p=(mouse-origin)/scale;
            var previous=hot;
            hot=default;
            if(over)foreach(var b in buttons)
                if(b.rect.Contains(p)){hot=(b.op,b.index);break;}
            if(previous!=hot||down||up)dirty=true;
            if(down)pressed=hot;
            if(!up)return;
            bool click=pressed==hot&&hot.op!=Op.None;
            pressed=default;
            if(!click)return;
            int i=hot.index;
            switch(hot.op)
            {
                case Op.Close:Toggle();break;
                case Op.Tab:Open(i);break;
                case Op.Start:pet.Work(i);break;
                case Op.Stop:pet.StopWork();break;
                case Op.Meal:pet.Feed(i==1);break;
                case Op.Snack:
                    if(life.Stock(i)>0)pet.Snack(i);else Shop(i);
                    break;
                case Op.Select:selected=i;break;
                case Op.Buy:
                    if(life.Owned(i))Open(i<5?2:3);
                    else if(pet.Buy(i))sounds?.Coin();
                    break;
                case Op.Sell:if(pet.SellFish())sounds?.Coin();break;
                case Op.Hat:pet.SwitchHat(i);if(life.Unlocked(i))sounds?.Pop();break;
                case Op.Clip:
                    if(i<2||life.Owned(i)){pet.SwitchClip(i);sounds?.Pop();}
                    else Shop(i);
                    break;
                case Op.Decor:
                    if(life.Owned(i+5)){pet.ToggleDecor(i);sounds?.Pop();}
                    else Shop(i+5);
                    break;
                case Op.Place:life.HomeSide=i;sounds?.Pop();break;
                case Op.Setting:app?.SetSetting(i/3,i%3);if(i/3==2)sounds?.Pop();break;
            }
        }
        void Shop(int item){selected=item;Open(1);}

        internal void Draw()
        {
            if(!pet.JournalOpen)return;
            if(!area.Equals(pet.Bounds))Position();
            int second=life.Working?FloorToInt(life.WorkSeconds):-1;
            if(!dirty&&second==lastSecond&&lastReceipt==pet.Receipt&&lastFood==life.Food&&lastJoy==life.Joy&&lastCoins==life.Coins)return;
            lastSecond=second;lastReceipt=pet.Receipt;lastFood=life.Food;lastJoy=life.Joy;lastCoins=life.Coins;
            dirty=false;Refresh();
            if(window==null)return;
            var old=RenderTexture.active;
            try
            {
                camera.Render();
                RenderTexture.active=target;
                readback.ReadPixels(new Rect(0,0,target.width,target.height),0,0,false);
                readback.GetRawTextureData<Color32>().CopyTo(pixels);
            }
            finally{RenderTexture.active=old;}
            window.Present(pixels,target.width,target.height,(int)origin.x,(int)origin.y);
        }
        static void Free(Object obj)
        {
            if(!obj)return;
            if(Application.isPlaying)Object.Destroy(obj);else Object.DestroyImmediate(obj);
        }
        void ReleaseFrame()
        {
            if(target){camera.targetTexture=null;target.Release();Free(target);}
            Free(readback);
        }
        public void Dispose()
        {
            window?.Dispose();
            ReleaseFrame();
            if(model!=null)
            {
#if UNITY_EDITOR
                if(!Application.isPlaying)model.ReleaseReelSprites();
                else
#endif
                model.Dispose();
            }
            Free(root.gameObject);
            foreach(var sprite in owned)Free(sprite);
            Free(homeTexture);Free(font);
        }
    }
}
