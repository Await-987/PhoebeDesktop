using UnityEngine;

namespace Phoebe
{
    // Keep movement accents sparse. Paydays and background work stay silent.
    internal sealed class PetSounds
    {
        const string Pref="Phoebe.Effects";
        readonly AudioSource player;
        readonly bool save;
        readonly AudioClip hop,pat,coin,pop;
        internal int Level {get;private set;}
        Act previous;
        float nextJump,nextPat;

        internal PetSounds(GameObject root,bool desktop)
        {
            save=desktop;
            player=root.AddComponent<AudioSource>();
            player.playOnAwake=false;
            player.spatialBlend=0;
            hop=Resources.Load<AudioClip>("FX/Hop");
            pat=Resources.Load<AudioClip>("FX/Pat");
            coin=Resources.Load<AudioClip>("FX/Coin");
            pop=Resources.Load<AudioClip>("FX/Pop");
            Level=save?Mathf.Clamp(PlayerPrefs.GetInt(Pref,1),0,2):1;
        }
        internal void Set(int level)
        {
            Level=Mathf.Clamp(level,0,2);
            if(Level==0)player.Stop();
            if(save){PlayerPrefs.SetInt(Pref,Level);PlayerPrefs.Save();}
        }
        void Play(AudioClip clip,float gain)
        {
            if(Level!=0&&clip)player.PlayOneShot(clip,gain*(Level==1?.23f:.5f));
        }
        internal void Coin()=>Play(coin,1);
        internal void Pop()=>Play(pop,.74f);
        internal void Tick(PetMotor motor)
        {
            if(previous==motor.Action)return;
            previous=motor.Action;
            if(motor.Away||Level==0)return;
            float now=Time.unscaledTime;
            if((previous==Act.Jump||previous==Act.Vault||previous==Act.Snag)&&now>=nextJump)
            {
                Play(hop,.7f);nextJump=now+8;
            }
            if((previous==Act.Landing||previous==Act.HeroLand)&&now>=nextPat)
            {
                Play(pat,previous==Act.HeroLand?1:.55f);nextPat=now+5;
            }
        }
    }
}
