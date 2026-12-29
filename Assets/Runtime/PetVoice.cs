using UnityEngine;

namespace Phoebe
{
    // The local voice pack is optional. No mic, network or external player.
    internal sealed class PetVoice
    {
        const string Pref="Phoebe.VoiceLevel";
        internal static readonly string[] Names={"hello","curious","shy","sleepy","proud","pout","oops","cuddle"};
        internal static readonly string[] Labels={"开心","好奇","害羞","犯困","得意","闹别扭","惊讶","撒娇"};
        readonly AudioClip[] clips=new AudioClip[Names.Length];
        readonly AudioSource player;
        readonly float[] samples=new float[960];
        readonly bool save;
        internal int Level { get; private set; }
        internal bool Available(int index)=>clips[index]!=null;
        internal float Opening=>player.isPlaying?Envelope(player.clip,player.timeSamples,samples):-1;

        // Read only the pet's own audio at its current playback position. A short
        // RMS window distinguishes the syllables from the quiet gaps between them.
        internal static float Envelope(AudioClip clip,int offset,float[] data)
        {
            if(!clip||offset+data.Length>clip.samples||clip.loadState!=AudioDataLoadState.Loaded)return 0;
            if(!clip.GetData(data,offset))return 0;
            float sum=0;
            foreach(float value in data)sum+=value*value;
            return Mathf.SmoothStep(0,1,(Mathf.Sqrt(sum/data.Length)-.008f)/.125f);
        }
        Act previous;
        float lastAge, next, quietUntil;
        bool pending;

        internal PetVoice(GameObject root,bool desktop)
        {
            save=desktop;
            Level=desktop?Mathf.Clamp(PlayerPrefs.GetInt(Pref,1),0,2):1;
            for(int i=0;i<Names.Length;i++)
            {
                clips[i]=Resources.Load<AudioClip>("Voices/"+Names[i]);
                if(clips[i])clips[i].LoadAudioData();
            }
            if(!Object.FindObjectOfType<AudioListener>())root.AddComponent<AudioListener>();
            player=root.AddComponent<AudioSource>();
            player.playOnAwake=false;
            player.spatialBlend=0;
            player.bypassEffects=true;
            player.loop=false;
        }
        internal void Menu(int command)
        {
            if(command>=60&&command<=62)
            {
                Level=command-60;
                if(Level==0)player.Stop();
                if(save){PlayerPrefs.SetInt(Pref,Level);PlayerPrefs.Save();}
            }
            // Explicit auditions work at low volume even with autonomous speech muted.
            else if(command>=70&&command<70+clips.Length)Play(command-70);
        }
        void Play(int index)
        {
            pending=false;
            if(!Available(index))return;
            player.Stop();
            player.volume=(Level==2?.55f:.24f)*(index==2||index==3?.82f:1);
            player.clip=clips[index];
            player.Play();
            quietUntil=Time.unscaledTime+4;
            next=Time.unscaledTime+32;
        }

        internal void Tick(Act act,float age,bool quiet)
        {
            bool start=act!=previous||age<lastAge;
            previous=act;lastAge=age;
            if(start)pending=true;
            if(!pending||Level==0)return;
            int cue;float delay=.06f;
            bool direct=false;
            switch(act)
            {
                case Act.Wave:case Act.HighFive:cue=0;break;
                case Act.Invite:case Act.Hide:case Act.Doubt:cue=1;break;
                case Act.Shy:case Act.Gift:cue=2;delay=.25f;break;
                case Act.Yawn:cue=3;break;
                case Act.Proud:case Act.Catch:case Act.Spin:cue=4;delay=.33f;break;
                case Act.Pout:case Act.Tears:cue=5;direct=true;break;
                case Act.Cheek:case Act.Lift:case Act.GuardHat:cue=6;direct=true;delay=0;break;
                case Act.Tumble:case Act.Pounce:cue=6;delay=.30f;break;
                case Act.Nuzzle:case Act.Rub:case Act.Love:cue=7;direct=true;break;
                case Act.Hug:cue=7;delay=.61f;break;
                default:pending=false;return;
            }
            if(age<delay)return;
            pending=false;
            if(player.isPlaying||Time.unscaledTime<quietUntil)return;
            if(!direct&&(quiet||Time.unscaledTime<next))return;
            Play(cue);
        }
    }
}
