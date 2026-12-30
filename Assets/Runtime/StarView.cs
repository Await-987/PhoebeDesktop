using UnityEngine;
using static UnityEngine.Mathf;

namespace Phoebe
{
    // The portrait only covers 320 design pixels. Keep the rally in small
    // independent stamps so a 4K desktop never needs a full-screen readback.
    internal sealed class StarView : System.IDisposable
    {
        readonly Transform root;
        readonly bool desktop;
        readonly Stamp[] stamps=new Stamp[26];
        readonly Vector2[] path=new Vector2[4];
        Color32[] ball, board, glint, small, large;
        int score=-1, size;
        bool following;
        float sample;

        internal StarView(bool desktop,Transform root)
        {
            this.desktop=desktop;
            this.root=root;
        }

        internal void Draw(PetMotor pet,float dt)
        {
            if(!pet.Playing)
            {
                if(ball!=null)Dispose();
                return;
            }
            if(size!=pet.StarSize)
            {
                size=pet.StarSize;
                ball=StarArt.Ball(size);
                glint=StarArt.Glint(size/2);
                small=StarArt.Glint(size/3);
                large=StarArt.Ball(size*3/4);
                score=-1;
            }
            if(score!=pet.Streak)
            {
                score=pet.Streak;
                board=StarArt.Paddle(pet.PadWidth,pet.PadHeight,score);
            }
            Vector2 paddle=pet.Paddle+Vector2.up*(pet.PadHeight*.25f);
            Show(0,board,pet.PadWidth,paddle);
            if(pet.StarVisible)Show(1,ball,size,pet.Star);
            else stamps[1]?.Hide();

            if(pet.Celebrating)
            {
                // Offset rows of drifting stars, with a wave of light from left to right.
                for(int i=0;i<24;i++)
                {
                    float u=(i%6+.5f+.23f*Sin(i*14+pet.Age*3))/6;
                    float v=Repeat((i/6+.48f+.29f*Cos(i*8))/4+pet.Age*.21f,1);
                    var point=new Vector2(pet.Bounds.xMin+pet.Bounds.width*u,pet.Bounds.yMin+pet.Bounds.height*v);
                    float alpha=SmoothStep(0,1,(pet.Age-u*.26f)*4)*SmoothStep(0,1,(1-pet.Progress)*5);
                    bool star=i%3==0||i%5==1;
                    Show(i+2,star?large:glint,star?size*3/4:size/2,point,alpha*(.8f+.2f*Sin(i+pet.Age*9)));
                }
                return;
            }

            if(!following||pet.SparkAge<dt)for(int i=0;i<path.Length;i++)path[i]=pet.Star;
            following=pet.FlyingStar;
            if((sample+=dt)>=.038f)
            {
                sample%=.038f;
                for(int i=path.Length-1;i>0;i--)path[i]=path[i-1];
                path[0]=pet.Star;
            }
            for(int i=0;i<path.Length;i++)
            {
                if(following&&Vector2.Distance(pet.Star,path[i])>size*.36f)
                    Show(i+2,small,size/3,path[i],.86f-.16f*i);
                else stamps[i+2]?.Hide();
            }
            float pulse=pet.SparkAge/.32f;
            for(int i=0;i<5;i++)
            {
                if(pulse>=1){stamps[6+i]?.Hide();continue;}
                float a=(i+.25f)*PI*.4f;
                Vector2 pos=pet.SparkPoint+new Vector2(Cos(a),Sin(a))*(size*(.32f+pulse*.98f));
                Show(6+i,glint,size/2,pos,1-pulse*pulse);
            }
        }

        void Show(int index,Color32[] pixels,int width,Vector2 centre,float opacity=1)
        {
            if(stamps[index]==null)stamps[index]=new Stamp(desktop,root,100+index);
            stamps[index].Draw(pixels,width,centre,opacity);
        }

        public void Dispose()
        {
            for(int i=0;i<stamps.Length;i++)
            {
                stamps[i]?.Dispose();
                stamps[i]=null;
            }
            ball=board=glint=small=large=null;
            size=0;following=false;
        }

        sealed class Stamp
        {
            readonly WinPetWindow layer;
            readonly SpriteRenderer view;
            Texture2D texture;
            Color32[] previous;
            bool visible;

            internal Stamp(bool desktop,Transform root,int order)
            {
                if(desktop)layer=new WinPetWindow(true);
                else
                {
                    view=new GameObject("Star rally").AddComponent<SpriteRenderer>();
                    view.transform.SetParent(root,false);
                    view.sortingOrder=order;
                }
            }
            internal void Draw(Color32[] pixels,int w,Vector2 centre,float alpha)
            {
                visible=true;
                int h=pixels.Length/w;
                if(layer!=null)
                {
                    layer.Present(pixels,w,h,RoundToInt(centre.x-w*.5f),RoundToInt(centre.y-h*.5f),(byte)RoundToInt(alpha*255));
                    return;
                }
                if(previous!=pixels)
                {
                    if(!texture||texture.width!=w||texture.height!=h)
                    {
                        Free(view.sprite);Free(texture);
                        texture=new Texture2D(w,h,TextureFormat.RGBA32,false);
                        view.sprite=Sprite.Create(texture,new Rect(0,0,w,h),Vector2.one*.5f,1,0,SpriteMeshType.FullRect);
                    }
                    texture.SetPixels32(pixels);
                    texture.Apply(false);
                    previous=pixels;
                }
                view.transform.position=new Vector3(centre.x,-centre.y,0);
                view.color=new Color(1,1,1,alpha);
                view.enabled=true;
            }
            internal void Hide()
            {
                if(!visible)return;
                visible=false;
                if(layer!=null)layer.Hide();
                else view.enabled=false;
            }
            internal void Dispose()
            {
                layer?.Dispose();
                if(view){Free(view.sprite);Free(texture);Free(view.gameObject);}
            }
            static void Free(Object obj)
            {
                if(!obj)return;
                if(Application.isPlaying)Object.Destroy(obj);
                else Object.DestroyImmediate(obj);
            }
        }
    }
}
