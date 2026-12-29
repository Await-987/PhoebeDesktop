#if UNITY_EDITOR
using System.IO;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Phoebe
{
    // -batchmode -executeMethod Phoebe.PetReel.Capture -quit (requires graphics)
    public static class PetReel
    {
        const int Width = 960, Height = 744, CellW = Width / 4, CellH = Height / 3;
        const int Fps = 12, Frames = 66, Baseline = 215;
        const float Scale = .89f;

        static readonly (Act act, float seconds)[] Clips =
        {
            (Act.GuardHat, 1.9f), (Act.Cheek, 1.6f), (Act.Rub, 2.1f), (Act.HighFive, 1.6f),
            (Act.Tumble, 3.2f), (Act.Catch, 1.85f), (Act.Yawn, 2.35f), (Act.Hide, 4.2f),
            (Act.Tea, 4.5f), (Act.Cookie, 4f), (Act.Butterfly, 5f), (Act.Hug, 4f)
        };

        static GameObject InScene(Scene scene, string name)
        {
            var go = new GameObject(name);
            SceneManager.MoveGameObjectToScene(go, scene);
            return go;
        }

        // A single opaque backing sprite avoids additional materials or camera passes.
        static Texture2D Backdrop()
        {
            var paper = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
            var pixels = new Color32[Width * Height];
            Color warm = new Color32(255, 243, 242, 255), cool = new Color32(233, 236, 255, 255);
            Color shade = new Color32(135, 112, 164, 255);
            for (int y = 0; y < Height; y++)
            {
                float dy = (y % CellH - Baseline) / 5.8f;
                for (int x = 0; x < Width; x++)
                {
                    float dx = (x % CellW - CellW * .5f) / 45;
                    Color bg = Color.Lerp(warm, cool, .75f * y / Height + .25f * x / Width);
                    float shadow = Mathf.Clamp01(1 - dx * dx - dy * dy);
                    pixels[(Height - 1 - y) * Width + x] = Color.Lerp(bg, shade, .21f * shadow);
                }
            }
            paper.SetPixels32(pixels);
            paper.Apply(false, true);
            return paper;
        }

        // Inspect the full pickup and release as well as the steady reading pose.
        public static void CaptureReading()=>CaptureSolo(false);
        public static void CaptureLanding()=>CaptureSolo(true);
        static void CaptureSolo(bool landing)
        {
            int width=landing?576:448,height=landing?984:544,fps=landing?30:24;
            bool right=landing&&System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-rightLanding")>=0;
            var folder=landing?(right?"LandingRight":"Landing"):System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-readBaseline")>=0?
                "ReadBefore":"ReadAfter";
            var path=Path.GetFullPath(Path.Combine(Application.dataPath,"../Build",folder));
            Directory.CreateDirectory(path);
            var scene=EditorSceneManager.NewPreviewScene();
            var prev=RenderTexture.active;
            var state=Random.state;
            var frame=new RenderTexture(width,height,24,RenderTextureFormat.ARGB32);
            var pixels=new Texture2D(width,height,TextureFormat.RGBA32,false);
            var root=InScene(scene,folder).transform;
            var rig=new PhoebeRig(root);
            var fx=landing?new PetEmotes(root):null;
            var camera=InScene(scene,"Solo camera").AddComponent<Camera>();
            try
            {
                Random.InitState(535);
                camera.enabled=false;camera.scene=scene;
                camera.targetTexture=frame;camera.orthographic=true;
                camera.orthographicSize=landing?284:119;camera.aspect=(float)width/height;
                camera.transform.position=new Vector3(0,landing?138:-13,-20);
                camera.clearFlags=CameraClearFlags.SolidColor;camera.allowHDR=camera.allowMSAA=false;
                camera.backgroundColor=new Color32(245,241,255,255);
                var motor=landing?new PetMotor(new DesktopSurfaces(false),1,fx.Burst):null;
                motor?.Command(1);
                fx?.Tick(2); // Finish the initial wave before picking her up.
                if(right)motor.Command(29);
                for(int i=0;i<(landing?116:180);i++)
                {
                    float t=i/(float)fps;
                    if(landing)
                    {
                        const float dt=1f/30;
                        if(i<36)motor.Drag(new Vector2(950,360),dt);
                        else
                        {
                            if(i==36)motor.Drop();
                            motor.Tick(dt);
                        }
                        root.position=Vector3.up*(motor.Bounds.yMax-motor.Feet.y);
                        rig.Draw(motor.Action,motor.Age,motor.Progress,motor.Facing,motor.SpeedY,Vector2.zero,dt);
                        fx.Tick(dt);
                    }
                    else rig.Draw(Act.Read,t,t/7.5f,-1,0,Vector2.zero,1f/fps);
                    camera.Render();RenderTexture.active=frame;
                    pixels.ReadPixels(new Rect(0,0,width,height),0,0,false);
                    File.WriteAllBytes(Path.Combine(path,i.ToString("D3")+".png"),pixels.EncodeToPNG());
                }
                rig.Draw(Act.Idle,0,0,-1,0,Vector2.zero,1f/fps);
                rig.VerifyRest();
                rig.CheckArms();
                if(landing)rig.CheckLanding();
                PetProof.CheckMotion();
            }
            finally
            {
                Random.state=state;
                RenderTexture.active=prev;camera.targetTexture=null;
                EditorSceneManager.ClosePreviewScene(scene);rig.ReleaseReelSprites();
                fx?.ReleaseReelSprites();
                Object.DestroyImmediate(pixels);frame.Release();Object.DestroyImmediate(frame);
            }
        }

        public static void CaptureVoices()
        {
            const int side=560,fps=24;
            var path=Path.GetFullPath(Path.Combine(Application.dataPath,"../Build/VoiceFrames041"));
            Directory.CreateDirectory(path);
            var scene=EditorSceneManager.NewPreviewScene();
            var prev=RenderTexture.active;
            var frame=new RenderTexture(side,side,24,RenderTextureFormat.ARGB32);
            var pixels=new Texture2D(side,side,TextureFormat.RGBA32,false);
            var root=InScene(scene,"Voice reel").transform;
            var rig=new PhoebeRig(root);
            var camera=InScene(scene,"Voice camera").AddComponent<Camera>();
            var states=new[]{Act.Wave,Act.Peek,Act.Shy,Act.Yawn,Act.Proud,Act.Pout,Act.GuardHat,Act.Nuzzle};
            var durations=new[]{1.85f,2.1f,2.75f,2.35f,2.1f,1.3f,1.9f,2.25f};
            var data=new float[960];
            try
            {
                camera.enabled=false;camera.scene=scene;
                camera.targetTexture=frame;camera.orthographic=true;
                camera.orthographicSize=156;camera.aspect=1;
                camera.transform.position=new Vector3(0,-23,-20);
                camera.clearFlags=CameraClearFlags.SolidColor;camera.allowHDR=camera.allowMSAA=false;
                int n=0;
                float start=0;
                for(int i=0;i<states.Length;i++)
                {
                    var clip=Resources.Load<AudioClip>("Voices/"+PetVoice.Names[i]);
                    if(!clip)continue;
                    if(!clip.LoadAudioData())throw new System.Exception("Cannot load voice "+PetVoice.Names[i]);
                    float end=start+clip.length+17000f/44100;
                    float peak=0;
                    for(;n/(float)fps<end;n++)
                    {
                        float t=n/(float)fps-start;
                        float p= .045f+.93f*t/(end-start);
                        rig.Draw(states[i],p*durations[i],p,1,0,Vector2.zero,1f/fps);
                        float open=PetVoice.Envelope(clip,Mathf.RoundToInt(t*clip.frequency),data);
                        peak=Mathf.Max(open,peak);
                        if(t<clip.length)rig.Speak(open);
                        camera.backgroundColor=i<4?new Color32(255,243,237,255):new Color32(239,238,255,255);
                        camera.Render();RenderTexture.active=frame;
                        pixels.ReadPixels(new Rect(0,0,side,side),0,0,false);
                        File.WriteAllBytes(Path.Combine(path,n.ToString("D3")+".png"),pixels.EncodeToPNG());
                    }
                    if(peak<.3f)throw new System.Exception("No lip movement for "+clip.name);
                    start=end;
                }
                Debug.Log("PET VOICE ENVELOPES PASSED");
            }
            finally
            {
                RenderTexture.active=prev;camera.targetTexture=null;
                EditorSceneManager.ClosePreviewScene(scene);rig.ReleaseReelSprites();
                Object.DestroyImmediate(pixels);frame.Release();Object.DestroyImmediate(frame);
            }
        }

        public static void Capture()
        {
            PetProof.CheckMotion();
            foreach(string name in PetVoice.Names)
            {
                var clip=Resources.Load<AudioClip>("Voices/"+name);
                if(clip)Debug.Log($"Voice clip {name}: {clip.length:0.000}s");
            }
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
                throw new System.InvalidOperationException("PetReel needs a graphics device. Omit -nographics.");

            var directory = Path.GetFullPath(Path.Combine(Application.dataPath, "../Build/Reel"));
            Directory.CreateDirectory(directory);
            var rigs = new PhoebeRig[Clips.Length];
            var previous = RenderTexture.active;
            var random = Random.state;
            var scene = EditorSceneManager.NewPreviewScene();
            RenderTexture frame = null;
            Texture2D pixels = null, paper = null;
            Sprite background = null;
            Camera camera = null;
            try
            {
                Random.InitState(20261229);
                frame = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32);
                if (!frame.Create()) throw new System.InvalidOperationException("Cannot create preview render target.");
                pixels = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
                camera = InScene(scene, "Reel camera").AddComponent<Camera>();
                camera.enabled = false;
                camera.scene = scene;
                camera.targetTexture = frame;
                camera.orthographic = true;
                camera.orthographicSize = Height * .5f;
                camera.aspect = (float)Width / Height;
                camera.transform.position = new Vector3(Width * .5f, -Height * .5f, -20);
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color32(248, 241, 249, 255);
                camera.allowHDR = camera.allowMSAA = false;
                paper = Backdrop();
                background = Sprite.Create(paper, new Rect(0, 0, Width, Height), Vector2.one * .5f,
                    1, 0, SpriteMeshType.FullRect);
                var board = InScene(scene, "Paper").AddComponent<SpriteRenderer>();
                board.sprite = background;
                board.sortingOrder = -1000;
                board.transform.position = new Vector3(Width * .5f, -Height * .5f, 1);
                for (int i = 0; i < Clips.Length; ++i)
                {
                    var root = InScene(scene, Clips[i].act.ToString()).transform;
                    // The pose origin sits 114 units above the soles. Allow extra
                    // clearance for the butterfly's arc and the falling pose.
                    float scale = Clips[i].act == Act.Butterfly ? .84f : Scale;
                    root.localScale = Vector3.one * scale;
                    root.position = new Vector3((i % 4 + .5f) * CellW, -(i / 4) * CellH - Baseline + 114 * scale, 0);
                    rigs[i] = new PhoebeRig(root);
                }
                for (int n = 0; n < Frames; n++)
                {
                    for (int i = 0; i < Clips.Length; i++)
                    {
                        var clip = Clips[i];
                        float age = Mathf.Repeat(n / (float)Fps, clip.seconds + .38f);
                        bool rest = age >= clip.seconds;
                        rigs[i].Draw(rest ? Act.Idle : clip.act, rest ? age - clip.seconds : age,
                            rest ? 0 : age / clip.seconds, i % 4 < 2 ? 1 : -1, 0, Vector2.zero, 1f / Fps);
                    }
                    camera.Render();
                    RenderTexture.active = frame;
                    pixels.ReadPixels(new Rect(0, 0, Width, Height), 0, 0, false);
                    File.WriteAllBytes(Path.Combine(directory, n.ToString("D3") + ".png"), pixels.EncodeToPNG());
                }
                Debug.Log($"PetReel exported {Frames} frames at {Fps} fps to {directory}");
                var closeups = new[]{ Act.Doubt,Act.Tears,Act.Proud,Act.Giggle,
                    Act.Gift,Act.Blanket,Act.Pounce,Act.Lift,Act.Shy,Act.Cheek,Act.HighFive,Act.GuardHat };
                for(int i=0;i<closeups.Length;i++)
                    rigs[i].Draw(closeups[i],i==6?.82f:1.05f,.47f,i==9?-1:1,0,Vector2.zero,1f/Fps);
                camera.Render(); RenderTexture.active=frame;
                pixels.ReadPixels(new Rect(0,0,Width,Height),0,0,false);
                File.WriteAllBytes(Path.Combine(directory,"Expressions.png"),pixels.EncodeToPNG());
                // Interrupt every pose and verify that the original face and hands come back.
                foreach(var rig in rigs)
                {
                    rig.Draw(Act.Idle,0,0,1,0,Vector2.zero,1f/Fps);
                    rig.VerifyRest();
                }
                var poses = new[]{ Act.GuardHat,Act.HighFive,Act.Shy,Act.Kiss,Act.Giggle,Act.Yawn,
                    Act.Catch,Act.Pounce,Act.Tumble,Act.Hug,Act.Tea,Act.Butterfly };
                var lengths = new[]{1.9f,1.6f,2.75f,2.2f,2.1f,2.35f,1.85f,1.65f,3.2f,4f,4.5f,5f};
                var markers=new[]{.74f,.48f,1.28f,.69f,.97f,1.1f,.72f,.61f,.89f,1.09f,1.78f,2.18f};
                for(int i=0;i<poses.Length;i++)rigs[i].Draw(poses[i],markers[i],markers[i]/lengths[i],1,0,Vector2.zero,.02f);
                camera.Render();RenderTexture.active=frame;
                pixels.ReadPixels(new Rect(0,0,Width,Height),0,0,false);
                File.WriteAllBytes(Path.Combine(directory,"Hands.png"),pixels.EncodeToPNG());
                rigs[0].CheckArms();
            }
            finally
            {
                Random.state = random;
                RenderTexture.active = previous;
                if (camera) camera.targetTexture = null;
                if (scene.IsValid()) EditorSceneManager.ClosePreviewScene(scene);
                foreach (var rig in rigs) rig?.ReleaseReelSprites();
                if (background) Object.DestroyImmediate(background);
                if (paper) Object.DestroyImmediate(paper);
                if (pixels) Object.DestroyImmediate(pixels);
                if (frame) { frame.Release(); Object.DestroyImmediate(frame); }
            }
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-voiceReel")>=0)CaptureVoices();
        }
    }

    internal sealed partial class PetEmotes
    {
        internal void ReleaseReelSprites()
        {
            foreach(var sprite in art)Object.DestroyImmediate(sprite);
            Object.DestroyImmediate(atlas);
        }
    }
    internal sealed partial class PhoebeRig
    {
        internal void CheckLanding()
        {
            const float dt=1f/60;
            int checks=0;
            foreach(int direction in new[]{-1,1})
            {
                float sign=-direction;
                var arm=direction<0?leftArm:rightArm;
                for(int frame=-27;frame<110;frame++)
                {
                    bool flying=frame<0;
                    float t=frame*dt;
                    Draw(flying?Act.HeroDive:Act.HeroLand,flying?t+.45f:t,
                        flying?1+t/.45f:t/1.82f,direction,flying?1000:0,Vector2.zero,dt);
                    if(leftArm.Active==handL.t.gameObject.activeSelf||rightArm.Active==handR.t.gameObject.activeSelf||
                       knee.t.gameObject.activeInHierarchy==l.t.gameObject.activeInHierarchy||
                       strideBoot.t.gameObject.activeInHierarchy==r.t.gameObject.activeInHierarchy)
                        throw new System.Exception($"Duplicated or missing limb at {t}");
                    if(!flying&&t<=.98f)
                    {
                        var fist=front.t.InverseTransformPoint(coat.t.TransformPoint(arm.Position.x-435,850-arm.Position.y,0));
                        if(!arm.Active||Mathf.Abs(fist.x+31*sign)>1||Mathf.Abs(fist.y-50)>1||
                           Mathf.Abs(front.t.InverseTransformPoint(knee.t.position).y)>1||
                           Mathf.Abs(front.t.InverseTransformPoint(strideBoot.t.position).y)>1)
                            throw new System.Exception($"Lost three-point contact at {t}, fist {fist}");
                    }
                    if(!flying&&knee.t.gameObject.activeInHierarchy)
                    {
                        var toe=front.t.InverseTransformPoint(knee.t.TransformPoint(-164,10,0));
                        if(toe.y< -1)throw new System.Exception($"Rear toe below ground at {t}");
                    }
                    checks++;
                }
                foreach(var action in new[]{Act.HeroDive,Act.HeroLand})
                {
                    Draw(action,.28f,.83f,direction,0,Vector2.zero,dt);
                    Draw(Act.Idle,0,0,direction,0,Vector2.zero,dt);
                    VerifyRest();
                }
            }
            Debug.Log($"PET THREE-POINT STANCE AND RECOVERY PASSED: {checks} frames");
        }
        internal void CheckArms()
        {
            var clips=new (Act action,float duration)[]{
                (Act.GuardHat,1.9f),(Act.Lift,2.4f),(Act.HighFive,1.6f),(Act.Gift,5),
                (Act.Shy,2.75f),(Act.Kiss,2.2f),(Act.Giggle,2.1f),(Act.Yawn,2.35f),
                (Act.Tumble,3.2f),(Act.Catch,1.85f),(Act.Pounce,1.65f),(Act.Read,7.5f),
                (Act.Tea,4.5f),(Act.Butterfly,5),(Act.Hug,4),(Act.Cookie,4)};
            const float step=1f/60;
            int frames=0,bookFrames=0;
            foreach(var pair in clips)
            foreach(int side in new[]{-1,1})
            {
                float travel=0;
                for(float age=0;age<pair.duration;age+=step)
                {
                    var l=leftArm.Position;var r=rightArm.Position;
                    bool lActive=leftArm.Active,rActive=rightArm.Active;
                    Draw(pair.action,age,age/pair.duration,side,0,Vector2.zero,step);
                    if(pair.action==Act.Read&&props.book.t.gameObject.activeInHierarchy)
                    {
                        leftArm.VerifyBookGrip(props.book);
                        rightArm.VerifyBookGrip(props.book);
                        bookFrames++;
                    }
                    if(leftArm.Active==handL.t.gameObject.activeSelf||rightArm.Active==handR.t.gameObject.activeSelf)
                        throw new System.Exception("Double or missing hand in "+pair.action);
                    if(lActive&&leftArm.Active)travel=Mathf.Max(travel,(leftArm.Position-l).magnitude);
                    if(rActive&&rightArm.Active)travel=Mathf.Max(travel,(rightArm.Position-r).magnitude);
                    frames++;
                }
                if(travel>72)throw new System.Exception($"Arm path {pair.action} moves {travel:0.0} design units in one frame");
                Draw(pair.action,.51f,.45f,side,0,Vector2.zero,step);
                Draw(Act.Idle,0,0,side,0,Vector2.zero,step);
                VerifyRest();
            }
            Debug.Log($"PET ARM CONTACT AND INTERRUPTION PASSED: {frames} frames");
            if(bookFrames<760)throw new System.Exception("Book was not visible for both readings.");
            Debug.Log($"PET BOOK GRIPS PASSED: {bookFrames} frames");
        }
        internal void VerifyRest()
        {
            if(!front.t.gameObject.activeSelf||!handL.t.gameObject.activeInHierarchy||
                !handR.t.gameObject.activeInHierarchy||!brows.t.gameObject.activeInHierarchy||
                ledgeMask&&ledgeMask.enabled||pastime!=null&&pastime.root.t.gameObject.activeSelf||
                props.book.t.gameObject.activeSelf||landing!=null&&landing.t.gameObject.activeSelf||
                !l.t.gameObject.activeSelf||!r.t.gameObject.activeSelf)
                throw new System.Exception("A hand, face or the window mask was not reset.");
            foreach(var ink in front.t.GetComponentsInChildren<SpriteRenderer>())
            {
                string n=ink.sprite.name;
                if(n=="grasp"||n=="openMitt"||n=="armBand"||n=="armEnd"||n=="mitt"||n=="quilt"||n=="teardrop"||n=="focus")
                    throw new System.Exception("Extra layer after interruption: "+n);
            }
        }
        // Closing the preview scene destroys its hierarchy. Sprite.Create objects
        // are independent, and runtime Dispose queues Destroy, unavailable in edit mode.
        internal void ReleaseReelSprites()
        {
            if (cutout) Object.DestroyImmediate(cutout);
            foreach (var entry in sheet.Values) Object.DestroyImmediate(entry.sprite);
        }
    }
}
#endif
