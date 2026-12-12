using System.Collections.Generic;
using UnityEngine;

namespace Petble.Activities
{
    /// <summary>Small local feedback cues for the residency prototype.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(AudioSource))]
    public sealed class Trilha2FeedbackAudio : MonoBehaviour
    {
        public enum Cue
        {
            ActivitySuccess,
            Reward,
            Victory,
            SessionEnded,
            IconClick,
            BubbleAppear,
            RequestExpired,
            TargetConfirmed
        }

        private readonly Dictionary<Cue, AudioClip> clips=new Dictionary<Cue, AudioClip>();
        private AudioSource source;
        private AudioClip activitySuccessClip;
        private AudioClip victoryClip;

        private void Awake()
        {
            source=GetComponent<AudioSource>();
            if(source==null)source=gameObject.AddComponent<AudioSource>();
            if(source==null)return;
            source.playOnAwake=false;
            source.loop=false;
            source.spatialBlend=0f;
            source.volume=.9f;
            activitySuccessClip=Resources.Load<AudioClip>("Trilha2/ActivitySuccess");
            victoryClip=Resources.Load<AudioClip>("Trilha2/Victory");
        }

        public void Play(Cue cue)
        {
            if(!Application.isPlaying)return;
            // Trilha 2 uses restrained sounds only for meaningful milestones:
            // activity completion and level completion. Icon clicks, bubbles,
            // dwell updates, rewards and timeout notices stay silent.
            if(cue!=Cue.ActivitySuccess&&cue!=Cue.Victory)return;
            AudioClip clip=cue==Cue.ActivitySuccess?activitySuccessClip:cue==Cue.Victory?victoryClip:null;
            if(clip==null&&!clips.TryGetValue(cue,out clip))
            {
                clip=CreateClip(cue);
                clips.Add(cue,clip);
            }
            if(source==null)Awake();
            if(source==null)return;
            source.PlayOneShot(clip,.8f);
        }

        private static AudioClip CreateClip(Cue cue)
        {
            float duration=cue==Cue.Victory?.72f:cue==Cue.SessionEnded?.42f:
                cue==Cue.BubbleAppear?.18f:cue==Cue.IconClick?.12f:
                cue==Cue.RequestExpired?.32f:cue==Cue.TargetConfirmed?.18f:.24f;
            int sampleRate=44100,samples=Mathf.CeilToInt(duration*sampleRate);
            var clip=AudioClip.Create($"Trilha2_{cue}",samples,1,sampleRate,false);
            var data=new float[samples];
            float[] notes=cue==Cue.Victory?new[]{523.25f,659.25f,783.99f}:
                cue==Cue.SessionEnded?new[]{392f,293.66f}:
                cue==Cue.RequestExpired?new[]{293.66f,246.94f}:
                cue==Cue.BubbleAppear?new[]{659.25f}:
                cue==Cue.IconClick?new[]{783.99f}:
                cue==Cue.TargetConfirmed?new[]{587.33f,783.99f}:
                cue==Cue.Reward?new[]{659.25f,783.99f}:new[]{440f,554.37f};
            for(int i=0;i<samples;i++)
            {
                float t=(float)i/sampleRate,note=notes[Mathf.Min(notes.Length-1,Mathf.FloorToInt(t/duration*notes.Length))];
                float envelope=Mathf.Sin(Mathf.PI*Mathf.Clamp01(t/duration));
                data[i]=Mathf.Sin(2*Mathf.PI*note*t)*envelope*.35f;
            }
            clip.SetData(data,0);
            return clip;
        }
    }
}
