using System;
using System.Runtime.InteropServices;
using UnityEngine;
using static UnityEngine.Mathf;
using Object=UnityEngine.Object;

namespace Phoebe
{
    // A single, click-through cutaway, composited only when its contents or
    // display size change. The journal preview uses exactly the same artwork.
    internal sealed class PetCottage : IDisposable
    {
        // Positions in Cottage.svg, with the upper left as the origin.
        static readonly Rect[] Slots={
            new Rect(28,134,94,94),new Rect(89,82,78,78),
            new Rect(267,110,98,98),new Rect(380,93,83,83)
        };
        internal static Rect IconRect(int index)=>new Rect(256*index,0,256,256);

        internal static Color32[] Compose(int decor,int width)
        {
            var atlas=Resources.Load<Texture2D>("Cottage");
            int height=width/2;
            var result=new Color32[width*height];
            int mip=Clamp(RoundToInt(Log(1024f/width,2)),0,atlas.mipmapCount-1);
            // The top two thirds are the bare room. Unity stores the bottom row first.
            for(int y=0;y<height;y++)
            {
                float v=(1+2*(y+.5f)/height)/3;
                for(int x=0;x<width;x++)
                    result[y*width+x]=atlas.GetPixelBilinear((x+.5f)/width,v,mip);
            }
            for(int i=0;i<Slots.Length;i++)
            {
                if((decor&(1<<i))==0)continue;
                var slot=Slots[i];
                float w=slot.width*width/512f, left=slot.x*width/512f;
                float bottom=(256-slot.yMax)*height/256f;
                int level=Clamp(RoundToInt(Log(256/w,2)),0,atlas.mipmapCount-1);
                for(int y=RoundToInt(bottom);y<RoundToInt(bottom+w);y++)
                for(int x=RoundToInt(left);x<RoundToInt(left+w);x++)
                {
                    var color=atlas.GetPixelBilinear((i+(x+.5f-left)/w)/4,(y+.5f-bottom)/w/3,level);
                    if(color.a<=0)continue;
                    // All four slots sit inside the opaque walls and floor.
                    int p=y*width+x;
                    float opacity=color.a;
                    color.a=1;
                    result[p]=Color.Lerp(result[p],color,opacity);
                }
            }
            return result;
        }

        readonly bool desktop;
        readonly WinPetWindow portrait;
        readonly Transform parent;
        WinPetWindow window;
        SpriteRenderer view;
        Texture2D texture;
        Color32[] pixels;
        int furniture=-1,size;
        RectInt last;

        internal PetCottage(bool desktop,Transform parent,WinPetWindow portrait=null)
        {
            this.desktop=desktop;
            this.parent=parent;
            this.portrait=portrait;
        }

        // Keep the house just behind Phoebe, including when it is opened
        // while her journal is already visible. Neither window takes focus.
        [DllImport("user32.dll")]
        static extern bool SetWindowPos(IntPtr window,IntPtr after,int x,int y,int w,int h,uint flags);
        const uint KeepBoundsAndFocus=0x0001|0x0002|0x0010|0x0200;

        internal void Draw(PetMotor pet)
        {
            int side=pet.Life.HomeSide,decor=pet.Life.Decor;
            var area=pet.Bounds;
            int width=RoundToInt(150*pet.Zoom)*2;
            width=Min(width,Min(area.width/2,area.height-8)*2);
            if(side==0||width<2)
            {
                if(last.width==0)return;
                window?.Hide();
                if(view)view.enabled=false;
                last=default;
                return;
            }
            int inset=Min(8,(area.width-width)/2);
            int left=side==1?area.xMin+inset:area.xMax-inset-width;
            var rect=new RectInt(left,area.yMax-width/2-2,width,width/2);
            bool changed=size!=width||decor!=furniture;
            if(!changed&&rect.Equals(last))return;
            if(changed)
            {
                pixels=Compose(decor,width);
                size=width;furniture=decor;
            }
            if(desktop)
            {
                if(window==null)window=new WinPetWindow(overlay:true);
                window.Present(pixels,width,rect.height,rect.x,rect.y);
                if(last.width==0&&portrait!=null)
                    SetWindowPos(window.Handle,portrait.Handle,0,0,0,0,KeepBoundsAndFocus);
            }
            else
            {
                if(!view)
                {
                    view=new GameObject("Sea breeze cottage").AddComponent<SpriteRenderer>();
                    view.transform.SetParent(parent,false);
                    view.sortingOrder=-10;
                }
                if(!texture||texture.width!=width)
                {
                    Free(view.sprite);Free(texture);
                    texture=new Texture2D(width,rect.height,TextureFormat.RGBA32,false);
                    view.sprite=Sprite.Create(texture,new Rect(0,0,width,rect.height),Vector2.one*.5f,1,0,SpriteMeshType.FullRect);
                }
                if(changed){texture.SetPixels32(pixels);texture.Apply(false);}
                view.transform.position=new Vector3(rect.center.x,-rect.center.y,0);
                view.enabled=true;
            }
            last=rect;
        }
        static void Free(Object obj)
        {
            if(!obj)return;
            if(Application.isPlaying)Object.Destroy(obj);else Object.DestroyImmediate(obj);
        }
        public void Dispose()
        {
            window?.Dispose();
            if(view){Free(view.sprite);Free(texture);Free(view.gameObject);}
            pixels=null;
        }
    }
}
