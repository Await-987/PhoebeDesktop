using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace Phoebe
{
    [DisallowMultipleComponent]
    public sealed class DesktopPet : MonoBehaviour
    {
        [SerializeField] Texture2D previewDesk;
        [SerializeField] Camera portrait;
        const string ScalePref = "Phoebe.Zoom";
        const string BondPref="Phoebe.Bond", VisitsPref="Phoebe.Visits";
        const string ReactionsPref="Phoebe.DesktopReactions";
        const string LifePref="Phoebe.Journal";
        const string BubblesPref="Phoebe.Bubbles",AutoPref="Phoebe.Automatic";
        bool showBubbles=true;
        PetCottage cottage;
        PetSounds sounds;
        float saveIn=30;
        PetJournal journal;
        int scale, size;
        float Zoom => size/320f;
        bool desktop;
        WinPetWindow window;
        RenderTexture frame;
        Texture2D readback;
        Color32[] buffer;
        PhoebeRig rig;
        PetEmotes particles;
        PetBubble bubble;
        PetMotor motor;
        PetVoice voice;
        StarView stars;
        TouchZone touched;
        int touchDirection;
        bool rubbing;
        Transform actor;
        int x0, y0;
        bool pressed, menuHeld, wasLeft, wasRight;
        float pressTime;
        int savedBond;
        Vector2 downAt, offset;

        [StructLayout(LayoutKind.Sequential)] struct NativePoint {internal int x,y;}
        [DllImport("user32.dll")] static extern bool GetPhysicalCursorPos(out NativePoint point);
        [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
        [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(NativePoint point);

        void Start()
        {
            try
            {
                desktop=Application.platform==RuntimePlatform.WindowsPlayer;
                Application.runInBackground=true;
                Application.targetFrameRate=45;
                QualitySettings.vSyncCount=0;
                actor=new GameObject("Phoebe").transform;
                actor.SetParent(transform,false);
                rig=new PhoebeRig(actor);
                particles=new PetEmotes(actor);
                bubble=new PetBubble(actor);
                portrait.orthographic=true;
                portrait.clearFlags=CameraClearFlags.SolidColor;
                portrait.allowHDR=false;
                portrait.allowMSAA=false;
                if(desktop)
                {
                    portrait.enabled=false;
                    portrait.transform.position=new Vector3(0,0,-20);
                    portrait.orthographicSize=160;
                    portrait.backgroundColor=Color.clear;
                    portrait.aspect=1;
                    ApplySize(PlayerPrefs.GetInt(ScalePref,100));
                    window=new WinPetWindow();
                }
                else
                {
                    scale=100;size=320;
                    CreatePreview();
                }
                savedBond=desktop?PlayerPrefs.GetInt(BondPref,0):0;
                voice=new PetVoice(gameObject,desktop);
                sounds=new PetSounds(gameObject,desktop);
                showBubbles=!desktop||PlayerPrefs.GetInt(BubblesPref,1)!=0;
                motor=new PetMotor(new DesktopSurfaces(desktop),Zoom,particles.Burst,
                    (text,time)=>{if(showBubbles)bubble.Say(text,time);},savedBond,
                    !desktop||PlayerPrefs.GetInt(VisitsPref,1)!=0);
                if(desktop)motor.Life.Restore(PlayerPrefs.GetString(LifePref,""));
                if(desktop&&PlayerPrefs.GetInt(ReactionsPref,1)==0)motor.Command(PetMotor.ReactionsCommand);
                if(desktop&&PlayerPrefs.GetInt(AutoPref,1)==0)motor.Command(1);
                cottage=new PetCottage(desktop,transform,window);
                stars=new StarView(desktop,transform);
                UpdateOrigin();
            }
            catch(Exception ex){Fail(ex);}
        }

        void Fail(Exception ex)
        {
            Debug.LogException(ex);
            enabled=false;
            if(desktop)
            {
                journal?.Dispose();journal=null;
                cottage?.Dispose();cottage=null;
                stars?.Dispose();
                window?.Dispose();window=null;
                Application.Quit(1);
            }
        }
        void CreatePreview()
        {
            portrait.enabled=true;
            portrait.backgroundColor=new Color(.22f,.23f,.41f);
            if(!previewDesk)return;
            var sr=new GameObject("Editor • practice windows").AddComponent<SpriteRenderer>();
            sr.transform.SetParent(transform,false);
            sr.sprite=Sprite.Create(previewDesk,new Rect(0,0,previewDesk.width,previewDesk.height),new Vector2(.5f,.5f),
                previewDesk.width/1080f,0,SpriteMeshType.FullRect);
            sr.sortingOrder=-20;
            sr.transform.position=new Vector3(540,-337.5f,0);
        }
        void ApplySize(int percent)
        {
            scale=percent==75||percent==125?percent:100;
            size=320*scale/100;
            FreeTextures();
            frame=new RenderTexture(size,size,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear);
            frame.name="Phoebe • alpha";
            frame.Create();
            portrait.targetTexture=frame;
            readback=new Texture2D(size,size,TextureFormat.RGBA32,false,true);
            buffer=new Color32[size*size];
            if(motor!=null)
            {
                PlayerPrefs.SetInt(ScalePref,scale);
                PlayerPrefs.Save();
                motor.Resize(Zoom);
            }
        }
        void FreeTextures()
        {
            if(frame!=null)
            {
                if(portrait)portrait.targetTexture=null;
                frame.Release();Destroy(frame);
            }
            if(readback!=null)Destroy(readback);
        }
        void UpdateOrigin()
        {
            x0=Mathf.RoundToInt(motor.Feet.x-size*.5f);
            y0=Mathf.RoundToInt(motor.Feet.y-274*Zoom);
        }

        void Update()
        {
            if(motor==null)return;
            try { RunFrame(); } catch(Exception ex) { Fail(ex); }
        }
        void RunFrame()
        {
            Vector2 mouse;bool left,right,over;
            IntPtr underMouse=IntPtr.Zero;
            if(desktop)
            {
                if(!GetPhysicalCursorPos(out var p))return;
                mouse=new Vector2(p.x,p.y);
                underMouse=WindowFromPoint(p);
                over=underMouse==window.Handle;
                // Track button transitions so dragging a different window past the pet
                // never picks her up. Only a press on an opaque pixel starts a gesture.
                left=(GetAsyncKeyState(1)&0x8000)!=0;
                right=(GetAsyncKeyState(2)&0x8000)!=0;
            }
            else
            {
                portrait.transform.position=new Vector3(540,-337.5f,-20);
                portrait.orthographicSize=Mathf.Max(337.5f,540/portrait.aspect);
                var world=portrait.ScreenToWorldPoint(Input.mousePosition);
                mouse=new Vector2(world.x,-world.y);
                left=Input.GetMouseButton(0);right=Input.GetMouseButton(1);
                over=(mouse-(motor.Feet-Vector2.up*(105*Zoom))).sqrMagnitude<10000*Zoom*Zoom;
                if(Input.GetKeyDown(KeyCode.L)&&!pressed)ToggleJournal();
                if(Input.GetKeyDown(KeyCode.B)&&!pressed)motor.Command(PetMotor.StarCommand);
                if(Input.GetKeyDown(KeyCode.G)&&!pressed)motor.Command(PetMotor.ReactionsCommand);
                if(Input.GetKeyDown(KeyCode.C))motor.Command(3);
                if(Input.GetKeyDown(KeyCode.Space))motor.Command(2);
                if(Input.GetKeyDown(KeyCode.S))motor.Command(4);
                if(Input.GetKeyDown(KeyCode.P))motor.Command(1);
                if(Input.GetKeyDown(KeyCode.W))motor.Command(5);
                if(Input.GetKeyDown(KeyCode.F))motor.Command(11);
                if(Input.GetKeyDown(KeyCode.Q))motor.Command(12);
                if(Input.GetKeyDown(KeyCode.LeftArrow))motor.Command(28);
                if(Input.GetKeyDown(KeyCode.RightArrow))motor.Command(29);
                for(int i=0;i<8;i++)if(Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1+i)))motor.Command(20+i);
            }
            bool onPage=journal!=null&&journal.Over(mouse,underMouse);
            if(onPage)over=false;
            if(!pressed&&!menuHeld)journal?.Pointer(mouse,onPage,!wasLeft&&left,wasLeft&&!left);
            motor.Observe(mouse,over,left||right||onPage);
            if(!wasLeft&&left&&over&&!menuHeld)
            {
                pressed=true;downAt=mouse;offset=motor.Feet-mouse;pressTime=Time.unscaledTime;
                touched=rig.Hit(-offset/Zoom,out touchDirection);
                rubbing=false;
            }
            if(pressed&&left)
            {
                var drag=(mouse-downAt)/Zoom;
                if(!rubbing&&!motor.Held&&(touched==TouchZone.Head||touched==TouchZone.Hat)
                    &&Time.unscaledTime-pressTime>=.38f && drag.sqrMagnitude<=64 && motor.CanRub)
                {
                    rubbing=true;
                    motor.Pat(true,TouchZone.Head,touchDirection);
                }
                if(motor.Held||(rubbing?Mathf.Abs(drag.x)>40||Mathf.Abs(drag.y)>25:drag.sqrMagnitude>64))
                {
                    rubbing=false;
                    motor.Drag(mouse+offset,Time.unscaledDeltaTime);
                }
            }
            if(pressed&&!left)
            {
                pressed=false;
                if(motor.Held)motor.Drop();
                else
                {
                    if(!rubbing)motor.Pat(Time.unscaledTime-pressTime>=.65f,touched,touchDirection);
                }
                rubbing=false;
            }
            if(right&&!wasRight&&over&&!pressed)menuHeld=true;
            if(menuHeld&&!right)
            {
                menuHeld=false;
                int cmd=desktop?window.Popup((int)mouse.x,(int)mouse.y,motor.Paused,scale,
                    motor.Mind.Status,motor.Mind.AllowsVisits,voice,motor.Playing,motor.ReactionsEnabled,motor):3;
                if(cmd==7){Application.Quit();return;}
                if(cmd==PetJournal.ToggleCommand)ToggleJournal();
                else if(cmd==PetJournal.MarketCommand)ToggleJournal(1);
                else if(cmd==PetJournal.SettingsCommand)ToggleJournal(4);
                else if(cmd>=8&&cmd<=10)SetSetting(0,cmd-8);
                else if(cmd>=60)voice.Menu(cmd);
                else if(cmd==1)SetSetting(3,1-GetSetting(3));
                else if(cmd==12)SetSetting(4,1-GetSetting(4));
                else if(cmd==PetMotor.ReactionsCommand)SetSetting(5,1-GetSetting(5));
                else if(cmd>0)motor.Command(cmd);
                journal?.Invalidate();
            }
            wasLeft=left;wasRight=right;
            float dt=Mathf.Min(.06f,Time.unscaledDeltaTime);
            // Economy follows elapsed player time even during drags or a slow render.
            if(!pressed&&!menuHeld)motor.Tick(dt,Time.unscaledDeltaTime);
            else motor.TickLife(Time.unscaledDeltaTime);
            if(desktop&&(motor.Life.Dirty||motor.Mind.Bond!=savedBond||(saveIn-=dt)<=0))SaveLife();
            if(rubbing)motor.ContinueRub(dt);
            voice.Tick(motor.Action,motor.Age,motor.Quiet);
            sounds.Tick(motor);
            UpdateOrigin();
            var gaze=((motor.StarVisible?motor.Star:mouse)-motor.Feet+Vector2.up*(121*Zoom))/(120*Zoom);
            gaze.x=Mathf.Clamp(gaze.x,-1,1);gaze.y=Mathf.Clamp(gaze.y,-1,1);
            rig.Headwear=motor.Life.Hat;
            rig.Clip=motor.Life.Clip;
            rig.SnackPose=motor.SnackPose;
            rig.Draw(motor.Action,motor.Age,motor.Progress,motor.Facing,motor.SpeedY,gaze,dt,motor.Expression,motor.StepCycle);
            rig.Speak(voice.Opening);
            particles.Tick(dt);
            bubble.Tick(dt,(motor.Feet.y-motor.Bounds.yMin)/Zoom,
                (motor.Feet.x-motor.Bounds.xMin)/Zoom,(motor.Bounds.xMax-motor.Feet.x)/Zoom);
            if(desktop)
            {
                var old=RenderTexture.active;
                try
                {
                    portrait.Render();
                    RenderTexture.active=frame;
                    readback.ReadPixels(new Rect(0,0,size,size),0,0,false);
                    readback.GetRawTextureData<Color32>().CopyTo(buffer);
                }
                finally {RenderTexture.active=old;}
                window.PassClicks(motor.Chasing);
                window.Present(buffer,size,size,x0,y0);
            }
            else actor.position=new Vector3(motor.Feet.x,-motor.Feet.y+114*Zoom,0);
            stars.Draw(motor,dt);
            cottage.Draw(motor);
            journal?.Draw();
        }
        void ToggleJournal(int tab=-1)
        {
            if(journal==null)journal=new PetJournal(transform,motor,rig,desktop,this,sounds);
            if(tab<0)journal.Toggle();else journal.Open(tab);
        }
        internal int GetSetting(int row)
        {
            switch(row)
            {
                case 0:return (scale-75)/25;
                case 1:return voice.Level;
                case 2:return sounds.Level;
                case 3:return motor.Paused?0:1;
                case 4:return motor.Mind.AllowsVisits?1:0;
                case 5:return motor.ReactionsEnabled?1:0;
                case 6:return showBubbles?1:0;
                case 7:return motor.Life.AutoSnack?1:0;
                default:throw new ArgumentOutOfRangeException(nameof(row));
            }
        }
        internal void SetSetting(int row,int value)
        {
            if(GetSetting(row)==value)return;
            string pref=null;
            switch(row)
            {
                case 0:
                    if(desktop)ApplySize(75+25*value);
                    else
                    {
                        scale=75+25*value;size=320*scale/100;
                        motor.Resize(Zoom);
                        actor.localScale=Vector3.one*Zoom;
                    }
                    break;
                case 1:voice.Menu(60+value);break;
                case 2:sounds.Set(value);break;
                case 3:motor.Command(1);pref=AutoPref;break;
                case 4:motor.Command(12);pref=VisitsPref;break;
                case 5:motor.Command(PetMotor.ReactionsCommand);pref=ReactionsPref;break;
                case 6:showBubbles=value==1;if(!showBubbles)bubble.Hide();pref=BubblesPref;break;
                case 7:motor.Life.AutoSnack=value==1;break;
            }
            if(desktop&&pref!=null){PlayerPrefs.SetInt(pref,GetSetting(row));PlayerPrefs.Save();}
            journal?.Invalidate();
        }
        void SaveLife()
        {
            saveIn=30;
            savedBond=motor.Mind.Bond;
            PlayerPrefs.SetInt(BondPref,savedBond);
            PlayerPrefs.SetString(LifePref,motor.Life.Serialize());
            PlayerPrefs.Save();
            motor.Life.Saved();
        }
        void OnDestroy()
        {
            if(desktop&&motor!=null)SaveLife();
            journal?.Dispose();
            cottage?.Dispose();
            stars?.Dispose();
            window?.Dispose();window=null;
            bubble?.Dispose();particles?.Dispose();rig?.Dispose();
            FreeTextures();
        }
    }
}
