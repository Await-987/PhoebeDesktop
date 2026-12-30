#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Phoebe
{
    // Render the live sprites and exercise the same hit areas as the desktop.
    public static class JournalPreview
    {
        [MenuItem("Phoebe/Preview Journal")]
        public static void Capture()
        {
            var directory=Path.GetFullPath("Build/Market");
            Directory.CreateDirectory(directory);
            var scene=EditorSceneManager.NewPreviewScene();
            var root=new GameObject("Journal preview");
            SceneManager.MoveGameObjectToScene(root,scene);
            var actor=new GameObject("Outfit").transform;
            actor.SetParent(root.transform,false);
            var rig=new PhoebeRig(actor);
            var camera=new GameObject("Preview camera").AddComponent<Camera>();
            SceneManager.MoveGameObjectToScene(camera.gameObject,scene);
            camera.enabled=false;camera.scene=scene;
            camera.orthographic=true;
            camera.clearFlags=CameraClearFlags.SolidColor;
            camera.allowHDR=camera.allowMSAA=false;
            camera.backgroundColor=new Color32(213,226,245,255);
            var random=Random.state;
            var previous=RenderTexture.active;
            Random.InitState(713);
            var pet=new PetMotor(new DesktopSurfaces(false),1,_=>{});
            pet.Command(1);
            var page=new PetJournal(root.transform,pet,rig,false);
            var frame=new RenderTexture(1440,1200,24,RenderTextureFormat.ARGB32);
            var pixels=new Texture2D(frame.width,frame.height,TextureFormat.RGBA32,false);
            void snap(string name)
            {
                camera.Render();camera.Render();
                RenderTexture.active=frame;
                pixels.ReadPixels(new Rect(0,0,frame.width,frame.height),0,0,false);
                File.WriteAllBytes(Path.Combine(directory,name+".png"),pixels.EncodeToPNG());
            }
            void require(bool condition)
            {
                if(!condition)throw new System.Exception("Journal interaction failed: "+pet.Life.Serialize());
            }
            var start=new Vector2(Mathf.Round(pet.Feet.x-126-PetJournal.Width),pet.Feet.y-PetJournal.Height);
            void click(int x,int y)
            {
                page.Draw();
                var mouse=start+new Vector2(x,y);
                require(page.Over(mouse,System.IntPtr.Zero));
                page.Pointer(mouse,true,true,false);
                page.Pointer(mouse,true,false,true);
                page.Pointer(Vector2.zero,false,false,false);
            }
            void show(string name,int steps)
            {
                for(int i=0;i<steps;i++)pet.Tick(.02f);
                rig.Headwear=pet.Life.Hat;rig.Clip=pet.Life.Clip;rig.SnackPose=pet.SnackPose;
                rig.Draw(pet.Action,pet.Age,pet.Progress,pet.Facing,0,Vector2.zero,.02f);
                page.Draw();snap(name);
            }
            try
            {
                camera.targetTexture=frame;
                camera.orthographicSize=300;camera.aspect=1.2f;
                camera.transform.position=new Vector3(start.x+340,-start.y-284,-20);
                actor.position=new Vector3(pet.Feet.x+14,-pet.Feet.y+114,0);
                page.Toggle();
                show("First",5);
                var life=pet.Life;
                require(life.Clip==1&&life.Coins==60);
                click(188,120);click(56,452);require(life.Clip==0);
                click(122,452);require(life.Clip==1&&life.Hat==0);
                click(52,120);click(76,290);show("Prayer",78);
                require(pet.Action==Act.Pray);
                pet.TickLife(600);click(76,290);
                require(!life.Working&&life.Coins==80);
                click(188,290);
                pet.TickLife(1230);
                show("Fishing",360);
                require(pet.Action==Act.Fish&&life.Earned==60&&life.Fish==2&&life.Level==2);
                click(188,290);click(120,120);show("Market",215);
                click(238,165);require(life.Fish==1&&life.Coins==146);
                click(76,221);click(280,474);require(life.Stock(0)==1);
                click(188,221);click(280,474);require(life.Stock(1)==1);
                click(300,221);click(280,474);require(life.Owned(2)&&life.Coins==81);
                click(280,474);click(188,346);click(188,452);
                require(life.Hat==1&&life.Clip==2);
                show("Outfit",235);
                click(52,120);click(100,475);show("Cake",37);
                require(life.Stock(0)==0&&pet.SnackPose==0);
                show("Bite",79);
                click(273,475);show("Milk",32);
                require(life.Stock(1)==0&&pet.SnackPose==1);
                click(270,415);require(life.Fish==1); // Full, keep the fish.
                click(300,290);pet.TickLife(600);click(300,290);
                click(270,415);show("Soup",86);
                require(life.Fish==0);
                click(300,290);show("Books",260);
                require(life.Working);
                for(int i=0;i<2;i++)
                {
                    pet.TickLife(6000);require(i==1||life.Working);
                    click(100,415);click(100,415);click(100,415);click(100,415);
                }
                click(300,290);require(!life.Working);
                click(256,120);show("Empty",220);
                page.Pointer(start+new Vector2(230,375),true,false,false);
                show("PreviewBear",1);
                require(life.Decor==0&&!life.Owned(7));
                click(64,375);click(280,474);
                require(life.Decor==1&&life.HomeSide==1);
                for(int i=6;i<9;i++)
                {
                    click(76+(i%3)*112,392);click(280,474);require(life.Owned(i));
                }
                click(256,120);click(300,473);
                require(life.Decor==15&&life.HomeSide==2);
                show("Home",208);
                click(147,375);require(life.Decor==13);
                click(147,375);click(76,473);require(life.Decor==15&&life.HomeSide==0);
                click(324,120);show("Settings",224);
                click(188,120);page.Pointer(start+new Vector2(320,452),true,false,false);
                show("TryOn",1);
                require(life.Clip==2&&!life.Owned(4));
                click(342,33);require(!pet.JournalOpen);
                rig.SnackPose=-1;
                camera.transform.position=new Vector3(0,-10,-20);
                camera.orthographicSize=135;
                actor.position=Vector3.zero;
                for(int i=0;i<3;i++)
                {
                    rig.Headwear=i;
                    rig.TomatoClip=true;
                    void pose(string label,Act act,float age,float p,int side=-1)
                    {
                        rig.Draw(act,age,p,side,0,Vector2.zero,.02f);
                        snap(label+i);
                    }
                    pose("Front",Act.Idle,1,.4f);
                    pose("Side",Act.Walk,.3f,.25f);
                    pose("Right",Act.Walk,.8f,.71f,1);
                    pose("Back",Act.Look,1,.2f);
                    pose("Pray",Act.Pray,1.55f,.05f);
                    pose("Catch",Act.Fish,2.82f,.047f,1);
                    pose("Net",Act.Fish,3.68f,.06f,1);
                }
                rig.Draw(Act.Idle,0,0,-1,0,Vector2.zero,.02f);
                rig.VerifyRest();
                rig.CheckArms();
                rig.CheckTurn();
                WorkReel(directory,camera,actor,rig);
                Debug.Log("PET JOURNAL INPUT AND OUTFITS PASSED");
            }
            finally
            {
                Random.state=random;RenderTexture.active=previous;
                page.Dispose();
                camera.targetTexture=null;
                EditorSceneManager.ClosePreviewScene(scene);
                rig.ReleaseReelSprites();
                Object.DestroyImmediate(pixels);frame.Release();Object.DestroyImmediate(frame);
            }
        }
        static void WorkReel(string directory,Camera camera,Transform actor,PhoebeRig prayer)
        {
            var fishing=new GameObject("Sailor").transform;
            var books=new GameObject("Library").transform;
            fishing.SetParent(actor.parent,false);books.SetParent(actor.parent,false);
            var sailor=new PhoebeRig(fishing){Headwear=1,TomatoClip=true};
            var bishop=new PhoebeRig(books){Headwear=2,TomatoClip=true};
            prayer.Headwear=0;prayer.TomatoClip=true;
            var frame=new RenderTexture(1536,512,24,RenderTextureFormat.ARGB32);
            var pixels=new Texture2D(frame.width,frame.height,TextureFormat.RGBA32,false);
            var bg=Sprite.Create(Texture2D.whiteTexture,new Rect(0,0,1,1),Vector2.one*.5f,1);
            var previous=RenderTexture.active;
            try
            {
                camera.targetTexture=frame;camera.orthographicSize=128;camera.aspect=3;
                var colors=new[]{new Color32(255,242,212,255),new Color32(217,240,255,255),new Color32(235,229,255,255)};
                for(int i=0;i<3;i++)
                {
                    var tile=new GameObject("Paper").AddComponent<SpriteRenderer>();
                    tile.transform.SetParent(actor.parent,false);
                    tile.sprite=bg;tile.color=colors[i];tile.sortingOrder=-5;
                    tile.transform.localPosition=new Vector3((i-1)*256,-10);
                    tile.transform.localScale=Vector3.one*256;
                }
                actor.localPosition=Vector3.left*256;fishing.localPosition=Vector3.left*29;books.localPosition=Vector3.right*256;
                const int fps=15;
                for(int i=0;i<6*fps;i++)
                {
                    float t=i/(float)fps;
                    prayer.Draw(Act.Pray,t+6,(t+6)/30,1,0,Vector2.zero,1f/fps);
                    sailor.Draw(Act.Fish,t+6,(t+6)/60,1,0,Vector2.zero,1f/fps);
                    bishop.Draw(Act.Read,t*1.25f,t/6,1,0,Vector2.zero,1f/fps);
                    camera.Render();RenderTexture.active=frame;
                    pixels.ReadPixels(new Rect(0,0,frame.width,frame.height),0,0,false);
                    File.WriteAllBytes(Path.Combine(directory,$"Work{i:D3}.png"),pixels.EncodeToPNG());
                }
            }
            finally
            {
                RenderTexture.active=previous;camera.targetTexture=null;
                sailor.ReleaseReelSprites();bishop.ReleaseReelSprites();
                Object.DestroyImmediate(bg);Object.DestroyImmediate(pixels);frame.Release();Object.DestroyImmediate(frame);
            }
        }
    }
}
#endif
